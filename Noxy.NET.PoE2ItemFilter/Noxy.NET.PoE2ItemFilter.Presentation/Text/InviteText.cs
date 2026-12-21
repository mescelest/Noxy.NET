using Noxy.NET.PoE2ItemFilter.Domain.Resources;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Text;

public static class InviteText
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 60 * 24;

    // How long an invite works, in the largest unit that says it exactly.
    public static string Expiry(int minutes)
    {
        if (minutes % MinutesPerDay == 0) return CountText.Of(minutes / MinutesPerDay, PresentationTexts.NounDay);

        return minutes % MinutesPerHour == 0 ? CountText.Of(minutes / MinutesPerHour, PresentationTexts.NounHour) : CountText.Of(minutes, PresentationTexts.NounMinute);
    }

    public static string Status(InviteStatusEnum status)
    {
        return status switch
        {
            InviteStatusEnum.Waiting => PresentationTexts.Waiting,
            InviteStatusEnum.Used => PresentationTexts.Used,
            InviteStatusEnum.Expired => PresentationTexts.Expired,
            InviteStatusEnum.Revoked => PresentationTexts.Revoked,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, DomainTexts.NotAStatusOfAnInvite)
        };
    }
}
