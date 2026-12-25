using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Noxy.NET.Accounts.API.Configurations;

public partial class ConfigApps : IValidatableObject
{
    public const string SectionName = "Apps";

    /// <summary>The login server itself. Only the owner has access there.</summary>
    public const string AccountsKey = "accounts";

    private const int MinSecretLength = 32;

    public List<ConfigApp> List { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        HashSet<string> keys = [AccountsKey];
        for (int i = 0; i < List.Count; i++)
        {
            ConfigApp app = List[i];
            string at = $"{SectionName}:{i}";

            if (!KeyPattern().IsMatch(app.Key)) yield return new($"{at}:Key may hold only a-z, 0-9 and '-', at most 64 of them.");
            else if (!keys.Add(app.Key)) yield return new($"{at}:Key '{app.Key}' is taken.");

            if (string.IsNullOrWhiteSpace(app.Name)) yield return new($"{at}:Name is missing.");
            if (app.Secret.Length < MinSecretLength) yield return new($"{at}:Secret needs at least {MinSecretLength} characters.");

            if (app.Address.Length > 0 && !(Uri.TryCreate(app.Address, UriKind.Absolute, out Uri? address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)))
            {
                yield return new($"{at}:Address is not an http or https address.");
            }
        }
    }

    [GeneratedRegex(@"^[a-z0-9-]{1,64}\z")]
    private static partial Regex KeyPattern();
}
