using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.PoE2ItemFilter.API.Configurations;

public class ConfigLibrary
{
    public const string SectionName = "Library";

    [Range(1, 100_000)]
    public int MaxItemsPerPush { get; set; } = 5000;

    [Range(1, 10_000_000)]
    public int MaxItemBytes { get; set; } = 262144;

    [Range(1, 10_000_000)]
    public int MaxPackageBytes { get; set; } = 4194304;
}
