using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class MediaFileNameExtension
{
    extension(IReadOnlyList<Guid> idList)
    {
        // The items of the IDs, in the order of the IDs. An ID that is not in the map (the list is not loaded yet) is left out.
        public List<MetadataItem> ToItemList(IReadOnlyDictionary<Guid, MetadataItem> itemMap)
        {
            List<MetadataItem> itemList = [];
            foreach (Guid id in idList)
            {
                if (itemMap.TryGetValue(id, out MetadataItem? item)) itemList.Add(item);
            }

            return itemList;
        }
    }
}
