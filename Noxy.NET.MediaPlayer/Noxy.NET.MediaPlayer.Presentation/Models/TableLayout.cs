using System.ComponentModel;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The columns a table shows and the widths of its resizable columns, in pixels. A width that is not set is the default of its column. It never changes: a change gives a new layout.
// Select and Title are always shown; Select, State and Title have no width to set (Title takes what is left).
public sealed record TableLayout(IReadOnlySet<MediaFileTableColumnEnum> ShownSet, IReadOnlyDictionary<MediaFileTableColumnEnum, int> WidthMap)
{
    // The last track of a table whose rows have the three dots: as wide as the button and a little more (4 px).
    public const string TrackMenu = "calc(var(--size-control-xs) + var(--size-gap-xxxs))";

    public const string TrackSelect = "var(--table-track-select)";
    public const string TrackState = "var(--table-track-state)";
    public const string TrackTitle = "minmax(12rem, 1fr)";

    // The header and the rows are subgrids with padding at their ends, which a subgrid takes out of its first and last track.
    private const string EdgePadding = "var(--size-gap-md)";

    public static TableLayout Default { get; } = new(
        new HashSet<MediaFileTableColumnEnum>
        {
            MediaFileTableColumnEnum.Select,
            MediaFileTableColumnEnum.State,
            MediaFileTableColumnEnum.Title,
            MediaFileTableColumnEnum.Artist,
            MediaFileTableColumnEnum.Album,
            MediaFileTableColumnEnum.Genre,
            MediaFileTableColumnEnum.Duration
        },
        new Dictionary<MediaFileTableColumnEnum, int>());

    // The queue has no genre, year or date, and its columns cannot be hidden (the queue has no menu for it).
    public static TableLayout QueueDefault { get; } = new(
        new HashSet<MediaFileTableColumnEnum>
        {
            MediaFileTableColumnEnum.Select,
            MediaFileTableColumnEnum.State,
            MediaFileTableColumnEnum.Title,
            MediaFileTableColumnEnum.Artist,
            MediaFileTableColumnEnum.Album,
            MediaFileTableColumnEnum.Duration
        },
        new Dictionary<MediaFileTableColumnEnum, int>());

    // Organize shows these columns and no others (its columns cannot be hidden); only the widths are stored.
    public static TableLayout OrganiseDefault { get; } = new(
        new HashSet<MediaFileTableColumnEnum>
        {
            MediaFileTableColumnEnum.Select,
            MediaFileTableColumnEnum.Title,
            MediaFileTableColumnEnum.Artist,
            MediaFileTableColumnEnum.Album,
            MediaFileTableColumnEnum.Genre
        },
        new Dictionary<MediaFileTableColumnEnum, int>());

    // The lyrics list shows these columns and no others, and only the widths are stored (State is the column of the icon that says whether the lyrics are timed). Its songs column and the three dots are not part of the layout.
    public static TableLayout LyricsDefault { get; } = new(
        new HashSet<MediaFileTableColumnEnum>
        {
            MediaFileTableColumnEnum.Select,
            MediaFileTableColumnEnum.State,
            MediaFileTableColumnEnum.Title,
            MediaFileTableColumnEnum.Artist,
            MediaFileTableColumnEnum.Album
        },
        new Dictionary<MediaFileTableColumnEnum, int>());

    // The users of the admin page: the email (what is left), the role, the state and who invited them. Its select, state and menu are not part of the layout.
    public static TableLayout AdminUsersDefault { get; } = new(
        new HashSet<MediaFileTableColumnEnum>
        {
            MediaFileTableColumnEnum.Title,
            MediaFileTableColumnEnum.Role,
            MediaFileTableColumnEnum.InvitedBy
        },
        new Dictionary<MediaFileTableColumnEnum, int>());

    // The roles of the admin page: the name (what is left) and the rights.
    public static TableLayout AdminRolesDefault { get; } = new(
        new HashSet<MediaFileTableColumnEnum>
        {
            MediaFileTableColumnEnum.Title,
            MediaFileTableColumnEnum.Rights
        },
        new Dictionary<MediaFileTableColumnEnum, int>());

    // The layout of a table the user has not changed.
    public static TableLayout DefaultOf(TableKindEnum kind)
    {
        return kind switch
        {
            TableKindEnum.MediaFiles => Default,
            TableKindEnum.Queue => QueueDefault,
            TableKindEnum.Organise => OrganiseDefault,
            TableKindEnum.Lyrics => LyricsDefault,
            TableKindEnum.AdminUsers => AdminUsersDefault,
            TableKindEnum.AdminRoles => AdminRolesDefault,
            _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(TableKindEnum))
        };
    }

    #region -- What each column allows --

    // The admin columns are never offered: only the admin tables show them, and they cannot hide them.
    public static bool IsHideable(MediaFileTableColumnEnum column) => column is not (MediaFileTableColumnEnum.Select or MediaFileTableColumnEnum.Title or MediaFileTableColumnEnum.Role or MediaFileTableColumnEnum.InvitedBy or MediaFileTableColumnEnum.Rights);

    // Only the columns of text can be dragged. A duration, a year and a date are always about as wide, so there is nothing to gain from a wider column and a narrower one cuts them (see FixedWidth).
    public static bool IsResizable(MediaFileTableColumnEnum column) =>
        column is MediaFileTableColumnEnum.Artist or MediaFileTableColumnEnum.Album or MediaFileTableColumnEnum.Genre or MediaFileTableColumnEnum.Role or MediaFileTableColumnEnum.InvitedBy or MediaFileTableColumnEnum.Rights;

    private static int DefaultWidth(MediaFileTableColumnEnum column)
    {
        return column switch
        {
            MediaFileTableColumnEnum.Artist or MediaFileTableColumnEnum.Album => 200,
            MediaFileTableColumnEnum.Genre => 160,
            MediaFileTableColumnEnum.Role => 200,
            MediaFileTableColumnEnum.InvitedBy => 220,
            MediaFileTableColumnEnum.Rights => 520,
            _ => throw NotResizable(column)
        };
    }

    // The header of a column is never cut: the minimum is at least the width of its name (and of the arrow of a sort header).
    public static int MinWidth(MediaFileTableColumnEnum column)
    {
        return column switch
        {
            MediaFileTableColumnEnum.Artist or MediaFileTableColumnEnum.Album or MediaFileTableColumnEnum.Genre or MediaFileTableColumnEnum.Role or MediaFileTableColumnEnum.InvitedBy or MediaFileTableColumnEnum.Rights => 96,
            _ => throw NotResizable(column)
        };
    }

    public static int MaxWidth(MediaFileTableColumnEnum column)
    {
        return column switch
        {
            MediaFileTableColumnEnum.Artist or MediaFileTableColumnEnum.Album or MediaFileTableColumnEnum.Genre or MediaFileTableColumnEnum.Role or MediaFileTableColumnEnum.InvitedBy or MediaFileTableColumnEnum.Rights => 800,
            _ => throw NotResizable(column)
        };
    }

    // The width of a column of a value that is always about as wide: the room for its header and for the value.
    public static int FixedWidth(MediaFileTableColumnEnum column)
    {
        return column switch
        {
            MediaFileTableColumnEnum.Duration => 80,
            MediaFileTableColumnEnum.Year => 72,
            MediaFileTableColumnEnum.Added => 120,
            MediaFileTableColumnEnum.Select or MediaFileTableColumnEnum.State or MediaFileTableColumnEnum.Title => throw new InvalidOperationException($"The {column} column has a track of its own, not a fixed width."),
            MediaFileTableColumnEnum.Artist or MediaFileTableColumnEnum.Album or MediaFileTableColumnEnum.Genre or MediaFileTableColumnEnum.Role or MediaFileTableColumnEnum.InvitedBy or MediaFileTableColumnEnum.Rights => throw new InvalidOperationException(
                $"The {column} column is resizable, so it has no fixed width."),
            _ => throw new InvalidEnumArgumentException(nameof(column), (int)column, typeof(MediaFileTableColumnEnum))
        };
    }

    #endregion -- What each column allows --

    // The shown columns in the order of the enum. Select and Title are shown even when the set lacks them; every other column only when the set has it.
    public List<MediaFileTableColumnEnum> ColumnList()
    {
        return [.. Enum.GetValues<MediaFileTableColumnEnum>().Where(x => x is MediaFileTableColumnEnum.Select or MediaFileTableColumnEnum.Title || ShownSet.Contains(x))];
    }

    // The width of a resizable column in pixels: the stored one kept inside the limits of the column, or its default.
    public int WidthOf(MediaFileTableColumnEnum column)
    {
        int width = WidthMap.TryGetValue(column, out int stored) ? stored : DefaultWidth(column);

        return Math.Clamp(width, MinWidth(column), MaxWidth(column));
    }

    // A column that cannot be hidden stays as it is.
    public TableLayout WithShown(MediaFileTableColumnEnum column, bool shown)
    {
        if (!IsHideable(column)) return this;

        HashSet<MediaFileTableColumnEnum> shownSet = [.. ShownSet];
        if (shown) shownSet.Add(column);
        else shownSet.Remove(column);

        return this with { ShownSet = shownSet };
    }

    // The width is kept inside the limits of the column; a column without a width to set stays as it is.
    public TableLayout WithWidth(MediaFileTableColumnEnum column, int widthPixel)
    {
        if (!IsResizable(column)) return this;

        Dictionary<MediaFileTableColumnEnum, int> widthMap = new(WidthMap)
        {
            [column] = Math.Clamp(widthPixel, MinWidth(column), MaxWidth(column))
        };

        return this with { WidthMap = widthMap };
    }

    // One track per shown column. The custom property of a resizable column is set by the drag while it lasts; the width is the fallback.
    public string ToGridTemplate()
    {
        List<MediaFileTableColumnEnum> columnList = ColumnList();

        return string.Join(' ', columnList.Select(column => TrackOf(column, column == columnList[^1])));
    }

    // The tracks of the columns and, after them, the one of the three dots of a row.
    public string ToGridTemplateWithMenu() => $"{ToGridTemplate()} {TrackMenu}";

    // The track of a resizable column on its own, for a table that has columns after it: the custom property of the drag, with the width as the fallback.
    public string ToResizableTrack(MediaFileTableColumnEnum column) => $"var(--column-width-{column}, {WidthOf(column)}px)";

    // The last track gets the padding of the subgrid, so the width of a column is the width of its cell (the first track, Select, has it in its own).
    private string TrackOf(MediaFileTableColumnEnum column, bool isLast)
    {
        switch (column)
        {
            case MediaFileTableColumnEnum.Select:
                return TrackSelect;
            case MediaFileTableColumnEnum.State:
                return TrackState;
            case MediaFileTableColumnEnum.Title:
                return TrackTitle;
            case MediaFileTableColumnEnum.Artist:
            case MediaFileTableColumnEnum.Album:
            case MediaFileTableColumnEnum.Genre:
            case MediaFileTableColumnEnum.Duration:
            case MediaFileTableColumnEnum.Year:
            case MediaFileTableColumnEnum.Added:
            case MediaFileTableColumnEnum.Role:
            case MediaFileTableColumnEnum.InvitedBy:
            case MediaFileTableColumnEnum.Rights:
                string width = IsResizable(column) ? $"var(--column-width-{column}, {WidthOf(column)}px)" : $"{FixedWidth(column)}px";

                return isLast ? $"calc({width} + {EdgePadding})" : width;
            default:
                throw new InvalidEnumArgumentException(nameof(column), (int)column, typeof(MediaFileTableColumnEnum));
        }
    }

    private static InvalidEnumArgumentException NotResizable(MediaFileTableColumnEnum column) => new(nameof(column), (int)column, typeof(MediaFileTableColumnEnum));
}
