using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Server.Configurations;

/// <summary>Where a service's accounts are.</summary>
public class ConfigLoginServer
{
    public const string SectionName = "Accounts";

    /// <summary>The service's app on the login server, ending in /apps/{key}.</summary>
    [Required, Url]
    public string Address { get; set; } = string.Empty;

    [Required, MinLength(32)]
    public string Secret { get; set; } = string.Empty;

    /// <summary>What the apps are told, when they reach the login server by another address than the service does.</summary>
    [Url]
    public string? PublicAddress { get; set; }
}
