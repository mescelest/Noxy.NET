using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class QueueServiceExtension
{
    extension(IQueueService serviceQueue)
    {
        // The song of a queue item, or null when this device's copy of the queue does not hold the item. The item that plays is answered without copying the queue; any other is looked up in a copy.
        public Guid? MediaFileIDOfItem(Guid itemID)
        {
            if (serviceQueue.Queue.Current is { } current && current.ItemID == itemID) return current.MediaFileID;

            ResponseQueue queue = serviceQueue.GetSnapshot();
            return queue.HistoryList.Concat(queue.UserQueueList).Concat(queue.SourceList).FirstOrDefault(x => x.ItemID == itemID)?.MediaFileID;
        }
    }
}
