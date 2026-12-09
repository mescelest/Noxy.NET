namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What a playlist form does to the picture: keeps what there is, sets the picked one, or removes it.
public sealed record PlaylistPictureChoice
{
    private PlaylistPictureChoice(PickedPicture? picked, bool isRemoved)
    {
        Picked = picked;
        IsRemoved = isRemoved;
    }

    public static PlaylistPictureChoice Keep { get; } = new(null, false);
    public static PlaylistPictureChoice Removed { get; } = new(null, true);

    public static PlaylistPictureChoice Of(PickedPicture picture) => new(picture, false);

    public PickedPicture? Picked { get; }
    public bool IsRemoved { get; }

    public string? PreviewUri => Picked is null ? null : $"data:{Picked.ContentType};base64,{Convert.ToBase64String(Picked.Bytes)}";

    public bool IsChange(bool hasPicture) => Picked is not null || (IsRemoved && hasPicture);

    public bool ShowsPicture(bool hasPicture) => Picked is not null || (!IsRemoved && hasPicture);
}
