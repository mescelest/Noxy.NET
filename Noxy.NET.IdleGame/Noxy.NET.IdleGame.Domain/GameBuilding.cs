namespace Noxy.NET.IdleGame.Domain;

public class GameBuilding
{
    public Guid ID { get; set; }
    public Guid GameID { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Level { get; set; }

    // Null while the building runs no cycle.
    public DateTime? CycleStarted { get; set; }
}
