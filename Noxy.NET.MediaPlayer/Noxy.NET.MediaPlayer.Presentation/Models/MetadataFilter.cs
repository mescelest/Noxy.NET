namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the Organise page filters one kind (artist, album or genre) by: nothing, one item, or no item at all (the media files that lack the kind).
public readonly record struct MetadataFilter
{
    public static MetadataFilter Unset => default;
    public static MetadataFilter None => new() { IsNone = true };
    public static MetadataFilter Item(Guid itemID) => new() { ItemID = itemID };

    public Guid? ItemID { get; init; }
    public bool IsNone { get; init; }
    public bool IsSet => IsNone || ItemID is not null;

    // Picking what is already picked clears it; anything else replaces it.
    public MetadataFilter Toggled(MetadataFilter picked) => this == picked ? Unset : picked;
}
