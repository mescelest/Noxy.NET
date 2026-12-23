namespace Noxy.NET.IdleGame.API.Configurations;

// In the same section as the shared ConfigRegistration: this server takes the mode from its settings, not from its database.
public class ConfigGameRegistration
{
    public const string SectionName = "Registration";

    public RegistrationModeEnum Mode { get; set; } = RegistrationModeEnum.Closed;
}
