namespace Noxy.NET.IdleGame.Domain;

public class GameWorker
{
    public Guid ID { get; set; }
    public Guid GameID { get; set; }
    public Guid? BuildingID { get; set; }

    // Null while the worker is idle.
    public DateTime? CycleStarted { get; set; }
}
