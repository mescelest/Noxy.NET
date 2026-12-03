using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FormModelEditMediaTest
{
    private static bool IsValid(FormModelEditMedia model)
    {
        return Validator.TryValidateObject(model, new(model), [], true);
    }

    private static ResponseMediaFile Media()
    {
        return new()
        {
            ID = Guid.CreateVersion7(), Title = "Title", ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow,
            Subtitle = "Sub", Comment = "Note", TrackNumber = 3, DiscNumber = 1, Year = 2021
        };
    }

    [Fact]
    public void Title_OfOnlySpaces_IsInvalid()
    {
        Assert.False(IsValid(new() { Title = "   " }));
    }

    [Fact]
    public void Title_Of255Characters_IsValid_And256IsNot()
    {
        Assert.True(IsValid(new() { Title = new('a', 255) }));
        Assert.False(IsValid(new() { Title = new('a', 256) }));
    }

    [Fact]
    public void Subtitle_IsLimitedTo256()
    {
        Assert.False(IsValid(new() { Title = "T", Subtitle = new('a', 257) }));
        Assert.True(IsValid(new() { Title = "T", Subtitle = new('a', 256) }));
    }

    [Fact]
    public void Comment_Of2048_IsValid_And2049IsNot()
    {
        Assert.True(IsValid(new() { Title = "T", Comment = new('a', 2048) }));
        Assert.False(IsValid(new() { Title = "T", Comment = new('a', 2049) }));
    }

    [Fact]
    public void Year_Track_Disc_AreBetween0And9999_OrEmpty()
    {
        Assert.True(IsValid(new() { Title = "T", Year = null, TrackNumber = 0, DiscNumber = 9999 }));
        Assert.False(IsValid(new() { Title = "T", Year = 10000 }));
        Assert.False(IsValid(new() { Title = "T", TrackNumber = -1 }));
        Assert.False(IsValid(new() { Title = "T", DiscNumber = 10000 }));
    }

    [Fact]
    public void From_CopiesThePlainFieldsOfTheMediaFile()
    {
        FormModelEditMedia model = FormModelEditMedia.From(Media());

        Assert.Equal(("Title", "Sub", "Note", 3, 1, 2021), (model.Title, model.Subtitle, model.Comment, model.TrackNumber, model.DiscNumber, model.Year));
    }

    [Fact]
    public void IsSameAs_IsTrueForAFreshCopy_AndFalseForAChangedField()
    {
        ResponseMediaFile media = Media();
        FormModelEditMedia model = FormModelEditMedia.From(media);
        Assert.True(model.IsSameAs(media));

        model.Year = 2022;
        Assert.False(model.IsSameAs(media));

        model.Year = 2021;
        Assert.True(model.IsSameAs(media));
    }

    [Fact]
    public void IsSameAs_IgnoresSpacesAroundATextAndTreatsBlankAsNone()
    {
        ResponseMediaFile media = Media();
        FormModelEditMedia model = FormModelEditMedia.From(media);

        model.Title = "  Title ";
        model.Subtitle = "Sub  ";
        Assert.True(model.IsSameAs(media));

        model.Comment = "   ";
        Assert.False(model.IsSameAs(media));
    }

    [Fact]
    public void IsSameAs_ABlankTextIsTheSameAsNone()
    {
        ResponseMediaFile media = new() { ID = Guid.CreateVersion7(), Title = "T", ContentType = "audio/mpeg", SizeBytes = 1, TimeCreated = DateTime.UtcNow, TimeModified = DateTime.UtcNow };
        FormModelEditMedia model = FormModelEditMedia.From(media);

        model.Comment = "   ";

        Assert.True(model.IsSameAs(media));
    }
}
