using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the song page edits: the plain fields and, for each of artists, album and genres, the choice made with the picker that is not saved yet. Nothing is sent from here; the page is dirty while anything differs from the song.
public class SongEdit
{
    private static readonly (SongSavePartEnum Part, MetadataKindEnum Kind)[] RelationList =
    [
        (SongSavePartEnum.Artist, MetadataKindEnum.Artist),
        (SongSavePartEnum.Album, MetadataKindEnum.Album),
        (SongSavePartEnum.Genre, MetadataKindEnum.Genre)
    ];

    private readonly Dictionary<MetadataKindEnum, MetadataSetModel> _modelMap;

    public SongEdit(ResponseMediaFile song)
    {
        Song = song;
        Form = FormModelEditMedia.From(song);
        _modelMap = new()
        {
            [MetadataKindEnum.Artist] = new(MetadataKindEnum.Artist, [song]),
            [MetadataKindEnum.Album] = new(MetadataKindEnum.Album, [song]),
            [MetadataKindEnum.Genre] = new(MetadataKindEnum.Genre, [song])
        };
    }

    public ResponseMediaFile Song { get; }

    public FormModelEditMedia Form { get; }

    public bool IsDirty => ChangedPartList.Count > 0;

    // The parts that differ from the song, in the order they are saved: the fields, then the artists, the album and the genres.
    public List<SongSavePartEnum> ChangedPartList
    {
        get
        {
            List<SongSavePartEnum> list = [];
            if (!Form.IsSameAs(Song)) list.Add(SongSavePartEnum.Fields);

            foreach ((SongSavePartEnum part, MetadataKindEnum kind) in RelationList)
            {
                if (IsPending(kind)) list.Add(part);
            }

            return list;
        }
    }

    // The choice for the kind, as the song stands with the changes made so far.
    public MetadataSetModel Model(MetadataKindEnum kind)
    {
        return _modelMap.TryGetValue(kind, out MetadataSetModel? model) ? model : throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(MetadataKindEnum));
    }

    public void SetModel(MetadataKindEnum kind, MetadataSetModel model)
    {
        _ = Model(kind);
        _modelMap[kind] = model;
    }

    // Whether a choice of the kind waits for the save.
    public bool IsPending(MetadataKindEnum kind) => Model(kind).HasChange;

    // The edit that goes with the song as the library has it now: the same edit while the song is the same version, a new one for another song or when nothing was edited, and the edit on top of the new version when something was.
    public static SongEdit Follow(SongEdit? current, ResponseMediaFile song)
    {
        if (current is null || current.Song.ID != song.ID) return new(song);
        if (ReferenceEquals(current.Song, song)) return current;

        return current.IsDirty ? current.Rebased(song, []) : new(song);
    }

    // The edit on top of a newer version of the song (after a save, or a change from another device): the parts that were changed and are not among the saved ones stay as they are, the rest is taken from the new song.
    public SongEdit Rebased(ResponseMediaFile song, List<SongSavePartEnum> savedList)
    {
        SongEdit next = new(song);
        List<SongSavePartEnum> keepList = [.. ChangedPartList.Except(savedList)];

        if (keepList.Contains(SongSavePartEnum.Fields)) CopyFormTo(next.Form);

        foreach ((SongSavePartEnum part, MetadataKindEnum kind) in RelationList)
        {
            // A choice the new song already has (it was saved, and the page heard of it only now) is not an edit any more.
            if (keepList.Contains(part) && !Model(kind).ChosenIDList().ToHashSet().SetEquals(next.Model(kind).ChosenIDList())) next.SetModel(kind, Model(kind));
        }

        return next;
    }

    // Only the fields the user changed: an untouched field is whatever the new song has.
    private void CopyFormTo(FormModelEditMedia target)
    {
        if (FormModelEditMedia.Differs(Song.Title, Form.Title)) target.Title = Form.Title;
        if (FormModelEditMedia.Differs(Song.Subtitle, Form.Subtitle)) target.Subtitle = Form.Subtitle;
        if (FormModelEditMedia.Differs(Song.Comment, Form.Comment)) target.Comment = Form.Comment;
        if (Song.Year != Form.Year) target.Year = Form.Year;
        if (Song.TrackNumber != Form.TrackNumber) target.TrackNumber = Form.TrackNumber;
        if (Song.DiscNumber != Form.DiscNumber) target.DiscNumber = Form.DiscNumber;
    }
}
