using System.Net;
using System.Net.Sockets;
using MailKit.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.Shared.Mail;

public class SmtpMailSenderTest
{
    private const string Recipient = "a@example.com";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SmtpMailSender Sender(ConfigMail config, int timeoutMilliseconds = 5000)
    {
        return new(new FakeOptionsMonitor<ConfigMail>(config), NullLogger<SmtpMailSender>.Instance) { Timeout = TimeSpan.FromMilliseconds(timeoutMilliseconds) };
    }

    private static ConfigMail Settings(int port)
    {
        return new() { Host = "127.0.0.1", Port = port, From = "noreply@example.com", Username = "the-user", Password = "the-password" };
    }

    private static TcpListener Listen()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();

        return listener;
    }

    private static int PortOf(TcpListener listener)
    {
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    [Fact]
    public async Task NotConfigured_WithoutSettings()
    {
        Assert.Equal(MailOutcomeEnum.NotConfigured, await Sender(new()).Send(Recipient, "subject", "body"));
    }

    [Fact]
    public async Task Failed_WhenNothingListens()
    {
        TcpListener listener = Listen();
        int port = PortOf(listener);
        listener.Stop();

        Assert.Equal(MailOutcomeEnum.Failed, await Sender(Settings(port)).Send(Recipient, "subject", "body"));
    }

    [Fact]
    public async Task Failed_WhenTheServerStaysSilent()
    {
        using TcpListener listener = Listen();

        Assert.Equal(MailOutcomeEnum.Failed, await Sender(Settings(PortOf(listener)), 200).Send(Recipient, "subject", "body"));
    }

    [Fact]
    public async Task Failed_WithoutStartTls_AndNothingSecretIsSent()
    {
        using TcpListener listener = Listen();
        Task<List<string>> server = ServeWithoutStartTls(listener);

        MailOutcomeEnum outcome = await Sender(Settings(PortOf(listener))).Send(Recipient, "subject", "the-secret-code");
        List<string> lineList = await server;

        Assert.Equal(MailOutcomeEnum.Failed, outcome);
        Assert.Contains(lineList, x => x.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(lineList, x => x.StartsWith("AUTH", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(lineList, x => x.StartsWith("MAIL", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(lineList, x => x.Contains("the-secret-code"));
    }

    [Fact]
    public async Task Failed_ForAnAddressThatCannotBeParsed()
    {
        Assert.Equal(MailOutcomeEnum.Failed, await Sender(Settings(587)).Send("a b@c", "subject", "body"));
    }

    [Theory]
    [InlineData(465, SecureSocketOptions.SslOnConnect)]
    [InlineData(587, SecureSocketOptions.StartTls)]
    [InlineData(25, SecureSocketOptions.StartTls)]
    public void Security_FollowsThePort(int port, SecureSocketOptions expected)
    {
        Assert.Equal(expected, SmtpMailSender.SecurityOf(port));
    }

    // A mail server that offers no encryption; returns every line the client sent.
    private static async Task<List<string>> ServeWithoutStartTls(TcpListener listener)
    {
        List<string> lineList = [];
        using TcpClient client = await listener.AcceptTcpClientAsync(Token);
        await using NetworkStream stream = client.GetStream();
        using StreamReader reader = new(stream);
        await using StreamWriter writer = new(stream) { NewLine = "\r\n", AutoFlush = true };

        await writer.WriteLineAsync("220 fake ready");
        try
        {
            while (await reader.ReadLineAsync(Token) is { } line)
            {
                lineList.Add(line);
                await writer.WriteLineAsync(line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase) ? "221 bye" : "250 fake");
            }
        }
        catch (IOException)
        {
            // The client hangs up as soon as it sees there is no encryption.
        }

        return lineList;
    }
}
