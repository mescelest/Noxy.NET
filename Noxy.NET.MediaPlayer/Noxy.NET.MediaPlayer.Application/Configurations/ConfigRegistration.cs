using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.MediaPlayer.Application.Configurations;

public class ConfigRegistration : IValidatableObject
{
    public const string SectionName = "Registration";

    private const int MaxExpiryMinutes = 525600;

    /// <summary>The owners of the server. Most servers have one.</summary>
    public List<string> AdministratorEmailList { get; set; } = [];

    /// <summary>Proves ownership when an administrator signs up with a password.</summary>
    public string SetupKey { get; set; } = string.Empty;

    /// <summary>How long a soft removed account is kept before it is hard removed.</summary>
    [Range(1, 3650)]
    public int SoftRemoveGraceDays { get; set; } = 30;

    /// <summary>The expiries an inviter can pick from, in minutes.</summary>
    public List<int> InviteExpiryMinutesList { get; set; } = [10, 60, 1440, 10080];

    /// <summary>The expiry the invite dialog preselects. One of <see cref="InviteExpiryMinutesList" />.</summary>
    public int InviteExpiryDefaultMinutes { get; set; } = 1440;

    public bool HasAdministrator => AdministratorEmailList.Any(x => !string.IsNullOrWhiteSpace(x));

    public bool IsAdministratorEmail(string normalizedEmail)
    {
        if (string.IsNullOrWhiteSpace(normalizedEmail)) return false;

        string email = normalizedEmail.Trim();
        return AdministratorEmailList.Any(x => string.Equals(x.Trim(), email, StringComparison.OrdinalIgnoreCase));
    }

    public bool IsInviteExpiryAllowed(int minutes)
    {
        return InviteExpiryMinutesList.Contains(minutes);
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (InviteExpiryMinutesList.Count == 0)
        {
            yield return new($"{nameof(InviteExpiryMinutesList)} needs at least one choice.", [nameof(InviteExpiryMinutesList)]);
        }

        if (InviteExpiryMinutesList.Any(x => x is < 1 or > MaxExpiryMinutes))
        {
            yield return new($"Every choice in {nameof(InviteExpiryMinutesList)} must be between 1 and {MaxExpiryMinutes} minutes.", [nameof(InviteExpiryMinutesList)]);
        }

        if (!InviteExpiryMinutesList.Contains(InviteExpiryDefaultMinutes))
        {
            yield return new($"{nameof(InviteExpiryDefaultMinutes)} must be one of the choices in {nameof(InviteExpiryMinutesList)}.", [nameof(InviteExpiryDefaultMinutes)]);
        }
    }
}
