using System.Text;

namespace Noxy.NET.Shared.Server.Models;

/// <summary>The mail that brings an invite code to the person invited.</summary>
public sealed record InviteMail(string Subject, string Body)
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 24 * MinutesPerHour;

    public static InviteMail Compose(string productName, string code, int expiryMinutes, string serverAddress)
    {
        StringBuilder body = new();
        body.AppendLine($"You're invited to {productName}.");
        body.AppendLine();
        body.AppendLine($"Your invite code: {code}");
        body.AppendLine();
        body.AppendLine("Enter it when you sign up with this email address.");
        // A length of time, not a date: the server does not know the reader's time zone.
        body.AppendLine($"The code works for {DurationOf(expiryMinutes)}.");
        if (!string.IsNullOrWhiteSpace(serverAddress)) body.AppendLine($"Server address: {serverAddress.Trim()}");
        body.AppendLine();
        body.AppendLine("If you weren't expecting this, ignore this email.");

        return new($"You're invited to {productName}", body.ToString());
    }

    // The largest whole unit: 90 minutes, 2 hours, 7 days.
    private static string DurationOf(int minutes)
    {
        if (minutes % MinutesPerDay == 0) return Count(minutes / MinutesPerDay, "day");
        if (minutes % MinutesPerHour == 0) return Count(minutes / MinutesPerHour, "hour");

        return Count(minutes, "minute");
    }

    private static string Count(int number, string unit)
    {
        return number == 1 ? $"1 {unit}" : $"{number} {unit}s";
    }
}
