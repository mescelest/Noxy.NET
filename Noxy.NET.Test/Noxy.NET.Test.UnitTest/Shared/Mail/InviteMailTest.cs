namespace Noxy.NET.Test.Shared.Mail;

public class InviteMailTest
{
    [Fact]
    public void Compose_NamesTheAppAndTheCode()
    {
        InviteMail mail = InviteMail.Compose("Magpie", "ABC-123", 1440, "");

        Assert.Equal("You're invited to Magpie", mail.Subject);
        Assert.Contains("ABC-123", mail.Body);
        Assert.Contains("1 day", mail.Body);
        Assert.Contains("If you weren't expecting this, ignore this email.", mail.Body);
        Assert.DoesNotContain("Server address", mail.Body);
    }

    [Theory]
    [InlineData(1, "1 minute.")]
    [InlineData(90, "90 minutes.")]
    [InlineData(60, "1 hour.")]
    [InlineData(120, "2 hours.")]
    [InlineData(10080, "7 days.")]
    public void Compose_SaysHowLongInTheLargestWholeUnit(int minutes, string expected)
    {
        Assert.Contains(expected, InviteMail.Compose("Magpie", "ABC", minutes, "").Body);
    }

    [Fact]
    public void Compose_GivesTheServerAddressWhenSet()
    {
        Assert.Contains("Server address: https://music.example.com", InviteMail.Compose("Magpie", "ABC", 60, "https://music.example.com").Body);
    }
}
