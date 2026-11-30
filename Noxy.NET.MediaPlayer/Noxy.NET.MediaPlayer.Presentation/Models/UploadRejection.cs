namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The files that were dropped or picked and are not taken because their type does not fit. Says so in one message: the name of a single file, up to three names when there are a few, and how many more after that.
public sealed record UploadRejection(IReadOnlyList<string> NameList)
{
    private const int NamesShown = 3;

    public string Message => NameList.Count switch
    {
        0 => string.Empty,
        1 => string.Format(PresentationTexts.UploadRejectedOne, NameList[0]),
        <= NamesShown => string.Format(PresentationTexts.UploadRejectedFew, string.Join(", ", NameList)),
        _ => string.Format(PresentationTexts.UploadRejectedMany, string.Join(", ", NameList.Take(NamesShown)), NameList.Count - NamesShown)
    };
}
