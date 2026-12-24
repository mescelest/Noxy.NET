using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Server.Configurations;

/// <summary>The SMTP account a server sends mail with. All of it empty means the server sends no mail.</summary>
public class ConfigMail : IValidatableObject
{
    public const string SectionName = "Mail";

    public string Host { get; set; } = string.Empty;

    /// <summary>465 connects with TLS from the start; any other port requires STARTTLS.</summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>The sender address.</summary>
    public string From { get; set; } = string.Empty;

    /// <summary>Written in the mails, so the reader knows what to type in the app. Optional.</summary>
    public string ServerAddress { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (new[] { Host, Username, Password, From, ServerAddress }.All(string.IsNullOrWhiteSpace)) yield break;

        if (string.IsNullOrWhiteSpace(Host)) yield return Missing(nameof(Host));

        if (string.IsNullOrWhiteSpace(From)) yield return Missing(nameof(From));
        else if (!new EmailAddressAttribute().IsValid(From)) yield return new($"{SectionName}:{nameof(From)} is not an email address.", [nameof(From)]);

        if (string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password)) yield return Missing(nameof(Username));
        if (string.IsNullOrWhiteSpace(Password) && !string.IsNullOrWhiteSpace(Username)) yield return Missing(nameof(Password));
    }

    private static ValidationResult Missing(string name)
    {
        return new($"{SectionName}:{name} is missing; the other mail settings need it.", [name]);
    }
}
