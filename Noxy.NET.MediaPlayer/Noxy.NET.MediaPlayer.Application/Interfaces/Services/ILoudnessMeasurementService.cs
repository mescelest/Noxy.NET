namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface ILoudnessMeasurementService
{
    // The integrated loudness of the file in LUFS, or null when it cannot be measured (the program is missing, the file is not audio, it is silent, or it takes too long). Only a cancellation throws.
    Task<double?> Measure(string path, CancellationToken cancellationToken);
}
