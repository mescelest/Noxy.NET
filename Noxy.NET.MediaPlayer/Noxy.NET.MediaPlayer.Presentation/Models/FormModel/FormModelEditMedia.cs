using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Attributes;

namespace Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

// The plain fields of a song. The limits are the server's (RequestUpdateMedia), so a value the form takes is a value the server takes. Artists, album and genres are not typed: they are chosen from the library.
public class FormModelEditMedia
{
    [Required]
    [MaxLength(255)]
    [DisplayText(nameof(PresentationTexts.FieldTitle))]
    public string Title { get; set; } = string.Empty;

    [MaxLength(256)]
    [DisplayText(nameof(PresentationTexts.FieldSubtitle))]
    public string? Subtitle { get; set; }

    [Range(0, 9999)]
    [DisplayText(nameof(PresentationTexts.FieldYear))]
    public int? Year { get; set; }

    [Range(0, 9999)]
    [DisplayText(nameof(PresentationTexts.FieldTrack))]
    public int? TrackNumber { get; set; }

    [Range(0, 9999)]
    [DisplayText(nameof(PresentationTexts.FieldDisc))]
    public int? DiscNumber { get; set; }

    [MaxLength(2048)]
    [DisplayText(nameof(PresentationTexts.FieldComment))]
    public string? Comment { get; set; }

    public static FormModelEditMedia From(ResponseMediaFile media)
    {
        return new()
        {
            Title = media.Title,
            Subtitle = media.Subtitle,
            Year = media.Year,
            TrackNumber = media.TrackNumber,
            DiscNumber = media.DiscNumber,
            Comment = media.Comment
        };
    }

    // Whether the fields are what the song has: spaces around a text do not count, and no text at all is the same as none.
    public bool IsSameAs(ResponseMediaFile media)
    {
        return !Differs(media.Title, Title)
               && !Differs(media.Subtitle, Subtitle)
               && !Differs(media.Comment, Comment)
               && media.Year == Year
               && media.TrackNumber == TrackNumber
               && media.DiscNumber == DiscNumber;
    }

    // Spaces around a text do not count, and no text at all is the same as none: it clears the tag.
    internal static string? Normalize(string? text)
    {
        string? trimmed = text?.Trim();

        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    internal static bool Differs(string? before, string? after)
    {
        return Normalize(before) != Normalize(after);
    }
}
