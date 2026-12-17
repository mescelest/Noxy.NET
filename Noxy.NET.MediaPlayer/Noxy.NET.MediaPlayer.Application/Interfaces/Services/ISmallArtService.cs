namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

// The small picture of an album or playlist, which lists and tables show: made from the stored thumbnail the first time it is asked for, and kept.
public interface ISmallArtService
{
    // Null when there is no stored picture, or it cannot be made smaller. Calls for the same ID at the same time share one resize.
    Task<byte[]?> GetSmall(Guid id, CancellationToken cancellationToken);
}
