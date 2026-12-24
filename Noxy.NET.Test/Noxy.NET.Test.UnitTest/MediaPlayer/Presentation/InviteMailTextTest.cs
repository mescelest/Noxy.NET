using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class InviteMailTextTest
{
    private static ResponseInviteCreated Created(MailOutcomeEnum mail)
    {
        return new() { ID = Guid.CreateVersion7(), Code = "the-code", TimeExpires = DateTime.UtcNow, Email = "a@example.com", Mail = mail };
    }

    [Theory]
    [InlineData(MailOutcomeEnum.NotConfigured, null, null)]
    [InlineData(MailOutcomeEnum.Sent, "Invite sent to a@example.com.", null)]
    [InlineData(MailOutcomeEnum.Failed, null, "The invite was made, but the email could not be sent. Copy the code and send it yourself.")]
    public void EachOutcome_HasItsText(MailOutcomeEnum mail, string? sent, string? failed)
    {
        ResponseInviteCreated created = Created(mail);

        Assert.Equal(sent, InviteListModel.MailSentTextOf(created));
        Assert.Equal(failed, InviteListModel.MailFailedTextOf(created));
    }
}
