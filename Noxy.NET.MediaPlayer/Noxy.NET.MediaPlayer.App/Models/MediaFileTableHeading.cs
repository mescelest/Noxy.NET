namespace Noxy.NET.MediaPlayer.App.Models;

// A heading that a table draws on a row of its own, in front of the row with the key BeforeKey (the disc of an album, say).
public sealed record MediaFileTableHeading(Guid BeforeKey, string Text);
