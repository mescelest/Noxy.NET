using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.PoE2ItemFilter.API.Configurations;

public class ConfigCleanup
{
    public const string SectionName = "Cleanup";

    [Range(1, 720)]
    public int IntervalHours { get; set; } = 24;

    [Range(0, 365)]
    public int RetentionDays { get; set; } = 7;
}
