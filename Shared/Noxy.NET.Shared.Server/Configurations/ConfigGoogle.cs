namespace Noxy.NET.Shared.Server.Configurations;

public class ConfigGoogle
{
    public const string SectionName = "Google";

    public List<string> ClientIdList { get; set; } = [];

    public List<string> ConfiguredClientIdList => [.. ClientIdList.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim())];
}
