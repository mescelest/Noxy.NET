namespace Noxy.NET.MediaPlayer.Presentation.Models;

// One search kept on the Search page.
public sealed record SearchTab(Guid ID, string Query)
{
    public bool IsBlank => string.IsNullOrWhiteSpace(Query);

    // The tab the page starts with, and the one a closed last tab leaves: nothing searched yet.
    public static SearchTab Blank()
    {
        return new(Guid.CreateVersion7(), string.Empty);
    }
}
