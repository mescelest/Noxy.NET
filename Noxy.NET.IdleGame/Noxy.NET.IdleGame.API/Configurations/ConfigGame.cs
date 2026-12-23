using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.IdleGame.API.Configurations;

public class ConfigGame
{
    public const string SectionName = "Game";

    [Range(0.1, 86400)]
    public double BuildingCycleSeconds { get; set; } = 10;

    [Range(1L, long.MaxValue)]
    public long BuildingCycleGold { get; set; } = 1;

    [Range(0.1, 86400)]
    public double WorkerCycleSeconds { get; set; } = 10;

    [Range(1L, long.MaxValue)]
    public long WorkerCycleGold { get; set; } = 1;
}
