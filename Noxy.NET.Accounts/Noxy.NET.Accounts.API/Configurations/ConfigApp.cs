namespace Noxy.NET.Accounts.API.Configurations;

/// <summary>A service that asks this server about its users.</summary>
public class ConfigApp
{
    /// <summary>Names the app in the routes: /apps/{key}/.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>What mails call the app.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Proves to each side who is asking.</summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>Where the service is reached: written in mails, and called to delete a person's data. Optional.</summary>
    public string Address { get; set; } = string.Empty;
}
