namespace Noxy.NET.MediaPlayer.Domain.Entities;

/// <summary>The settings of the server as a whole. There is one of these.</summary>
public class EntityServerSetting
{
    /// <summary>Whether users are offered genre suggestions from an online source.</summary>
    public bool GenreSuggestionsEnabled { get; set; }
}
