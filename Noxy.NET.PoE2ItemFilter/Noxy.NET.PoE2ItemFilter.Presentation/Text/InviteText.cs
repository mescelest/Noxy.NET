namespace Noxy.NET.PoE2ItemFilter.Presentation.Text;

public static class InviteText
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 60 * 24;

    // How long an invite works, in the largest unit that says it exactly.
    public static string Expiry(int minutes)
    {
        if (minutes % MinutesPerDay == 0) return CountText.Of(minutes / MinutesPerDay, "day");

        return minutes % MinutesPerHour == 0 ? CountText.Of(minutes / MinutesPerHour, "hour") : CountText.Of(minutes, "minute");
    }

    public static string Status(InviteStatusEnum status)
    {
        return status switch
        {
            InviteStatusEnum.Waiting => "Waiting",
            InviteStatusEnum.Used => "Used",
            InviteStatusEnum.Expired => "Expired",
            InviteStatusEnum.Revoked => "Revoked",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Not a status of an invite.")
        };
    }
}
