namespace Noxy.NET.IdleGame.Domain;

public class Game
{
    public Guid ID { get; set; }
    public Guid UserID { get; set; }
    public long Gold { get; set; }
    public int Version { get; set; }
    public List<GameBuilding> BuildingList { get; set; } = [];
    public List<GameWorker> WorkerList { get; set; } = [];
}
