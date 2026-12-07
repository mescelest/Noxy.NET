namespace Noxy.NET.MediaPlayer.Domain.Models;

public record QueueItem(Guid ItemID, Guid MediaFileID, bool IsAdded = false);
