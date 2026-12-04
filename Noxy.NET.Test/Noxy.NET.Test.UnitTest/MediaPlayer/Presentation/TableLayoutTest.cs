using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class TableLayoutTest
{
    private static TableLayout Layout(IEnumerable<MediaFileTableColumnEnum> shown, Dictionary<MediaFileTableColumnEnum, int>? widthMap = null)
    {
        return new(new HashSet<MediaFileTableColumnEnum>(shown), widthMap ?? []);
    }

    [Fact]
    public void Default_ShowsSelectStateTitleArtistAlbumGenreDuration()
    {
        Assert.Equal(
            [MediaFileTableColumnEnum.Select, MediaFileTableColumnEnum.State, MediaFileTableColumnEnum.Title, MediaFileTableColumnEnum.Artist, MediaFileTableColumnEnum.Album, MediaFileTableColumnEnum.Genre, MediaFileTableColumnEnum.Duration],
            TableLayout.Default.ColumnList());
    }

    [Fact]
    public void QueueDefault_ShowsSelectStateTitleArtistAlbumDuration_InThatOrder()
    {
        Assert.Equal(
            [MediaFileTableColumnEnum.Select, MediaFileTableColumnEnum.State, MediaFileTableColumnEnum.Title, MediaFileTableColumnEnum.Artist, MediaFileTableColumnEnum.Album, MediaFileTableColumnEnum.Duration],
            TableLayout.QueueDefault.ColumnList());
    }

    [Fact]
    public void DefaultOf_GivesEachKindItsOwnDefault()
    {
        Assert.Same(TableLayout.Default, TableLayout.DefaultOf(TableKindEnum.MediaFiles));
        Assert.Same(TableLayout.QueueDefault, TableLayout.DefaultOf(TableKindEnum.Queue));
        Assert.Same(TableLayout.LyricsDefault, TableLayout.DefaultOf(TableKindEnum.Lyrics));
    }

    [Fact]
    public void ColumnList_AlwaysHasSelectAndTitle_EvenWhenTheShownSetLacksThem()
    {
        List<MediaFileTableColumnEnum> list = Layout([MediaFileTableColumnEnum.Artist]).ColumnList();

        Assert.Equal([MediaFileTableColumnEnum.Select, MediaFileTableColumnEnum.Title, MediaFileTableColumnEnum.Artist], list);
    }

    [Fact]
    public void WithShown_HidesAndShowsAHideableColumn()
    {
        TableLayout hidden = TableLayout.Default.WithShown(MediaFileTableColumnEnum.Genre, false);
        Assert.DoesNotContain(MediaFileTableColumnEnum.Genre, hidden.ColumnList());

        TableLayout shown = hidden.WithShown(MediaFileTableColumnEnum.Year, true);
        Assert.Contains(MediaFileTableColumnEnum.Year, shown.ColumnList());
    }

    [Theory]
    [InlineData(MediaFileTableColumnEnum.Select)]
    [InlineData(MediaFileTableColumnEnum.Title)]
    public void WithShown_IgnoresAColumnThatCannotBeHidden(MediaFileTableColumnEnum column)
    {
        Assert.Contains(column, TableLayout.Default.WithShown(column, false).ColumnList());
    }

    [Theory]
    [InlineData(0, 96)]
    [InlineData(-5, 96)]
    [InlineData(99999, 800)]
    [InlineData(300, 300)]
    public void WithWidth_ClampsToMinAndMax(int requested, int expected)
    {
        Assert.Equal(expected, TableLayout.Default.WithWidth(MediaFileTableColumnEnum.Artist, requested).WidthOf(MediaFileTableColumnEnum.Artist));
    }

    // A duration, a year and a date are always about as wide: there is nothing to gain from a wider column, and a narrower one cuts them.
    [Theory]
    [InlineData(MediaFileTableColumnEnum.Duration)]
    [InlineData(MediaFileTableColumnEnum.Year)]
    [InlineData(MediaFileTableColumnEnum.Added)]
    public void TheColumnsOfAFixedValue_HaveAFixedWidth_AndAreNotResizable(MediaFileTableColumnEnum column)
    {
        Assert.False(TableLayout.IsResizable(column));
        Assert.Empty(TableLayout.Default.WithWidth(column, 300).WidthMap);
    }

    [Theory]
    [InlineData(MediaFileTableColumnEnum.Title)]
    [InlineData(MediaFileTableColumnEnum.State)]
    [InlineData(MediaFileTableColumnEnum.Select)]
    public void WithWidth_IgnoresAColumnThatIsNotResizable(MediaFileTableColumnEnum column)
    {
        TableLayout layout = TableLayout.Default.WithWidth(column, 300);

        Assert.Empty(layout.WidthMap);
    }

    [Fact]
    public void WidthOf_ClampsAStoredValueOutsideTheRange()
    {
        TableLayout layout = Layout([MediaFileTableColumnEnum.Artist], new() { [MediaFileTableColumnEnum.Artist] = 5 });

        Assert.Equal(96, layout.WidthOf(MediaFileTableColumnEnum.Artist));
    }

    [Fact]
    public void WidthOf_WithNothingStored_IsTheDefault()
    {
        Assert.Equal(200, TableLayout.Default.WidthOf(MediaFileTableColumnEnum.Artist));
        Assert.Equal(160, TableLayout.Default.WidthOf(MediaFileTableColumnEnum.Genre));
    }

    [Fact]
    public void ToGridTemplate_Default_IsExact()
    {
        Assert.Equal(
            "var(--table-track-select) var(--table-track-state) minmax(12rem, 1fr) var(--column-width-Artist, 200px) var(--column-width-Album, 200px) var(--column-width-Genre, 160px) calc(80px + var(--size-gap-md))",
            TableLayout.Default.ToGridTemplate());
    }

    [Fact]
    public void ToGridTemplateWithMenu_AddsOneTrackAfterTheColumns()
    {
        Assert.Equal($"{TableLayout.Default.ToGridTemplate()} calc(var(--size-control-xs) + var(--size-gap-xxxs))", TableLayout.Default.ToGridTemplateWithMenu());
    }

    [Fact]
    public void ToGridTemplate_TheLastColumn_GetsTheEdgePaddingOfTheSubgrid_WhicheverColumnIsLast()
    {
        string withoutDuration = TableLayout.Default.WithShown(MediaFileTableColumnEnum.Duration, false).ToGridTemplate();
        Assert.EndsWith("var(--column-width-Album, 200px) calc(var(--column-width-Genre, 160px) + var(--size-gap-md))", withoutDuration);

        string withAdded = TableLayout.Default.WithShown(MediaFileTableColumnEnum.Added, true).ToGridTemplate();
        Assert.EndsWith("var(--column-width-Genre, 160px) 80px calc(120px + var(--size-gap-md))", withAdded);
    }

    [Fact]
    public void ToGridTemplate_AColumnOfAFixedValue_IsItsFixedWidth_NotACustomProperty()
    {
        string template = TableLayout.Default.WithShown(MediaFileTableColumnEnum.Year, true).WithShown(MediaFileTableColumnEnum.Added, true).ToGridTemplate();

        Assert.Contains("72px", template);
        Assert.DoesNotContain("--column-width-Year", template);
        Assert.DoesNotContain("--column-width-Duration", template);
    }

    [Fact]
    public void ToGridTemplate_WithEveryHideableColumnHidden_IsSelectAndTitleOnly()
    {
        TableLayout layout = Layout([]);

        Assert.Equal("var(--table-track-select) minmax(12rem, 1fr)", layout.ToGridTemplate());
    }

    [Fact]
    public void ToGridTemplate_UsesTheStoredWidth()
    {
        TableLayout layout = TableLayout.Default.WithWidth(MediaFileTableColumnEnum.Artist, 300);

        Assert.Contains("var(--column-width-Artist, 300px)", layout.ToGridTemplate());
    }

    [Fact]
    public void Serializer_RoundTrips()
    {
        TableLayout layout = TableLayout.Default
            .WithShown(MediaFileTableColumnEnum.Genre, false)
            .WithShown(MediaFileTableColumnEnum.Year, true)
            .WithWidth(MediaFileTableColumnEnum.Artist, 300);

        TableLayout? parsed = TableLayoutSerializer.TryParse(TableLayoutSerializer.ToText(layout));

        Assert.NotNull(parsed);
        Assert.Equal(layout.ColumnList(), parsed.ColumnList());
        Assert.Equal(300, parsed.WidthOf(MediaFileTableColumnEnum.Artist));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"shown\":5}")]
    [InlineData("{\"shown\":[\"Artist\"],\"width\":\"wide\"}")]
    public void Serializer_TryParse_ReturnsNull_ForUnreadableText(string? text)
    {
        Assert.Null(TableLayoutSerializer.TryParse(text));
    }

    [Fact]
    public void Serializer_TryParse_IgnoresUnknownColumnNames()
    {
        TableLayout? parsed = TableLayoutSerializer.TryParse("{\"shown\":[\"Artist\",\"Nope\"],\"width\":{\"Nope\":10,\"Artist\":120}}");

        Assert.NotNull(parsed);
        Assert.Equal([MediaFileTableColumnEnum.Select, MediaFileTableColumnEnum.Title, MediaFileTableColumnEnum.Artist], parsed.ColumnList());
        Assert.Equal(120, parsed.WidthOf(MediaFileTableColumnEnum.Artist));
    }

    #region -- The admin tables --

    [Fact]
    public void DefaultOf_GivesTheAdminTablesTheirOwnDefault()
    {
        Assert.Same(TableLayout.AdminUsersDefault, TableLayout.DefaultOf(TableKindEnum.AdminUsers));
        Assert.Same(TableLayout.AdminRolesDefault, TableLayout.DefaultOf(TableKindEnum.AdminRoles));
    }

    [Theory]
    [InlineData(MediaFileTableColumnEnum.Role, 200)]
    [InlineData(MediaFileTableColumnEnum.InvitedBy, 220)]
    [InlineData(MediaFileTableColumnEnum.Rights, 520)]
    public void TheAdminColumns_AreResizable_WithTheirDefaultWidth(MediaFileTableColumnEnum column, int width)
    {
        Assert.True(TableLayout.IsResizable(column));
        Assert.Equal(width, TableLayout.AdminUsersDefault.WidthOf(column));
        Assert.Equal(width, TableLayout.AdminUsersDefault.WithWidth(column, 99999).WithWidth(column, width).WidthOf(column));
    }

    [Theory]
    [InlineData(MediaFileTableColumnEnum.Role)]
    [InlineData(MediaFileTableColumnEnum.InvitedBy)]
    [InlineData(MediaFileTableColumnEnum.Rights)]
    public void TheAdminColumns_AreNeverOfferedForTheLibrary(MediaFileTableColumnEnum column)
    {
        Assert.False(TableLayout.IsHideable(column));
        Assert.DoesNotContain(column, TableLayout.Default.ColumnList());
        Assert.DoesNotContain(column, TableLayout.QueueDefault.ColumnList());
        Assert.DoesNotContain(column, TableLayout.OrganiseDefault.ColumnList());
        Assert.DoesNotContain(column, TableLayout.LyricsDefault.ColumnList());
    }

    [Fact]
    public void TheAdminTables_ShowTheirOwnColumns()
    {
        Assert.Contains(MediaFileTableColumnEnum.Role, TableLayout.AdminUsersDefault.ColumnList());
        Assert.Contains(MediaFileTableColumnEnum.InvitedBy, TableLayout.AdminUsersDefault.ColumnList());
        Assert.Contains(MediaFileTableColumnEnum.Rights, TableLayout.AdminRolesDefault.ColumnList());
        Assert.DoesNotContain(MediaFileTableColumnEnum.Rights, TableLayout.AdminUsersDefault.ColumnList());
    }

    #endregion -- The admin tables --
}
