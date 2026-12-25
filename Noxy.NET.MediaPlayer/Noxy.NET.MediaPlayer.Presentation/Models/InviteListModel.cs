using System.ComponentModel;
using System.Globalization;
using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the invites page shows of the invites and of the expiry choices of the server. The list itself stays in the order the server sent it.
public static class InviteListModel
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    public static string StatusTextOf(ResponseInvite invite)
    {
        return invite.Status switch
        {
            InviteStatusEnum.Waiting => PresentationTexts.InviteStatusWaiting,
            InviteStatusEnum.Used => PresentationTexts.InviteStatusUsed,
            InviteStatusEnum.Expired => PresentationTexts.InviteStatusExpired,
            InviteStatusEnum.Revoked => PresentationTexts.InviteStatusRevoked,
            _ => throw new InvalidEnumArgumentException(nameof(invite), (int)invite.Status, typeof(InviteStatusEnum))
        };
    }

    // The choices as the server allows them, each with its text: the largest whole unit (10 minutes, 1 hour, 1 day, 7 days).
    public static List<(int Minutes, string Text)> ExpiryChoiceList(ResponseInviteOptions options)
    {
        return [.. options.ExpiryMinutesList.Select(x => (x, ExpiryTextOf(x)))];
    }

    // The choice that starts selected: the server's own default, or the first choice when the server's default is not among them.
    public static int DefaultMinutesOf(ResponseInviteOptions options)
    {
        return options.ExpiryMinutesList.Contains(options.DefaultMinutes) ? options.DefaultMinutes : options.ExpiryMinutesList.FirstOrDefault();
    }

    // When the invite was made, as the local time of the user.
    public static string InvitedTextOf(ResponseInvite invite)
    {
        return invite.TimeCreated.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
    }

    // When the invite stops working, as the local time of the user.
    public static string ExpiresTextOf(ResponseInvite invite)
    {
        return invite.TimeExpires.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
    }

    // What to say after an invite was made, when the server tried to mail its code. A server without mail set up says nothing.
    public static string? MailSentTextOf(ResponseInviteCreated created)
    {
        return created.Mail == MailOutcomeEnum.Sent ? string.Format(CultureInfo.CurrentCulture, PresentationTexts.InviteMailSent, created.Email) : null;
    }

    // An address that already had an account was let in at once: there is no code to pass on.
    public static string? GrantedTextOf(ResponseInviteCreated created)
    {
        return created.IsGranted ? string.Format(CultureInfo.CurrentCulture, PresentationTexts.InviteGranted, created.Email) : null;
    }

    public static string? MailFailedTextOf(ResponseInviteCreated created)
    {
        return created.Mail == MailOutcomeEnum.Failed ? PresentationTexts.InviteMailFailed : null;
    }

    public static string ExpiryTextOf(int minutes)
    {
        if (minutes > 0 && minutes % MinutesPerDay == 0) return (minutes / MinutesPerDay).ToCountText(PresentationTexts.InviteExpiryDayOne, PresentationTexts.InviteExpiryDayMany);
        if (minutes > 0 && minutes % MinutesPerHour == 0) return (minutes / MinutesPerHour).ToCountText(PresentationTexts.InviteExpiryHourOne, PresentationTexts.InviteExpiryHourMany);

        return minutes.ToCountText(PresentationTexts.InviteExpiryMinuteOne, PresentationTexts.InviteExpiryMinuteMany);
    }
}
