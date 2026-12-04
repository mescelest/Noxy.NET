using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the invite dialog shows of the invites and of the expiry choices of the server. The list itself stays in the order the server sent it.
public static class InviteListModel
{
    private const string DetailSeparator = " · ";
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

    // Who made the invite and who used it, on one line; empty when neither is known (a removed account has no email).
    public static string DetailTextOf(ResponseInvite invite)
    {
        List<string> partList = [];
        if (!string.IsNullOrWhiteSpace(invite.CreatedByEmail)) partList.Add(string.Format(PresentationTexts.InviteDetailCreatedBy, invite.CreatedByEmail));
        if (!string.IsNullOrWhiteSpace(invite.UsedByEmail)) partList.Add(string.Format(PresentationTexts.InviteDetailUsedBy, invite.UsedByEmail));

        return string.Join(DetailSeparator, partList);
    }

    public static string ExpiryTextOf(int minutes)
    {
        if (minutes > 0 && minutes % MinutesPerDay == 0) return (minutes / MinutesPerDay).ToCountText(PresentationTexts.InviteExpiryDayOne, PresentationTexts.InviteExpiryDayMany);
        if (minutes > 0 && minutes % MinutesPerHour == 0) return (minutes / MinutesPerHour).ToCountText(PresentationTexts.InviteExpiryHourOne, PresentationTexts.InviteExpiryHourMany);

        return minutes.ToCountText(PresentationTexts.InviteExpiryMinuteOne, PresentationTexts.InviteExpiryMinuteMany);
    }
}
