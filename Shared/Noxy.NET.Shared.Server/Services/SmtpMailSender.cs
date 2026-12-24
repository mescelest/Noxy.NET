using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Noxy.NET.Shared.Server.Services;

public class SmtpMailSender(IOptionsMonitor<ConfigMail> configMail, ILogger<SmtpMailSender> logger) : IMailSender
{
    private const int ImplicitTlsPort = 465;

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);

    public async Task<MailOutcomeEnum> Send(string to, string subject, string body)
    {
        ConfigMail config = configMail.CurrentValue;
        if (!config.IsConfigured) return MailOutcomeEnum.NotConfigured;

        try
        {
            using MimeMessage message = new();
            message.From.Add(MailboxAddress.Parse(config.From));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using CancellationTokenSource timeout = new(Timeout);
            using SmtpClient client = new();
            await client.ConnectAsync(config.Host, config.Port, SecurityOf(config.Port), timeout.Token);
            if (!string.IsNullOrWhiteSpace(config.Username)) await client.AuthenticateAsync(config.Username, config.Password, timeout.Token);
            await client.SendAsync(new SendRequest(message), timeout.Token);

            // The server has taken the mail by now: a goodbye that fails must not call it unsent.
            await Disconnect(client, timeout.Token);

            return MailOutcomeEnum.Sent;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not send a mail to {Recipient}.", to);

            return MailOutcomeEnum.Failed;
        }
    }

    // Never unencrypted: STARTTLS is required, not merely used when offered.
    public static SecureSocketOptions SecurityOf(int port)
    {
        return port == ImplicitTlsPort ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
    }

    private async Task Disconnect(SmtpClient client, CancellationToken cancellationToken)
    {
        try
        {
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogDebug(exception, "The mail server did not say goodbye.");
        }
    }
}
