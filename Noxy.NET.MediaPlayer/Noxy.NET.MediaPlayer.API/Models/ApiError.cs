namespace Noxy.NET.MediaPlayer.API.Models;

/// <param name="Code">A short machine-readable name the app can act on without reading the title; null when the title is all there is.</param>
public record ApiError(int Status, string Title, string? Code = null);
