using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class InviteMailEndpointTest
{
    private const string Friend = "friend@example.com";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<ResponseInviteCreated> Invite(HttpClient owner)
    {
        using HttpResponseMessage response = await owner.PostAsJsonAsync("/invites", new RequestInviteCreate { Email = Friend, ExpiryMinutes = 60 }, Token);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ResponseInviteCreated>(Token))!;
    }

    private static int UnusedPort()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }

    [Fact]
    public async Task Invite_WithoutMailSettings_SaysNotConfigured()
    {
        using FilterApiFactory factory = new();
        using HttpClient owner = await factory.SignUpOwner();

        ResponseInviteCreated invite = await Invite(owner);

        Assert.Equal((MailOutcomeEnum.NotConfigured, Friend), (invite.Mail, invite.Email));
    }

    [Fact]
    public async Task Invite_WhenTheMailServerIsDown_IsStillMade()
    {
        using FilterApiFactory factory = new(new()
        {
            ["Mail:Host"] = "127.0.0.1",
            ["Mail:Port"] = UnusedPort().ToString(),
            ["Mail:From"] = "noreply@example.com"
        });
        using HttpClient owner = await factory.SignUpOwner();

        ResponseInviteCreated invite = await Invite(owner);

        Assert.Equal(MailOutcomeEnum.Failed, invite.Mail);
        List<ResponseInvite> inviteList = (await owner.GetFromJsonAsync<List<ResponseInvite>>("/invites", Token))!;
        Assert.Equal(InviteStatusEnum.Waiting, Assert.Single(inviteList).Status);
    }

    [Fact]
    public void Start_WithHalfFilledMailSettings_Fails()
    {
        using FilterApiFactory factory = new(new() { ["Mail:From"] = "noreply@example.com" });

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("Mail:Host", exception.Message);
    }
}
