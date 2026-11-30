using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeLoudnessMeasurementService : ILoudnessMeasurementService
{
    public List<string> MeasureList { get; } = [];

    // What every measurement returns.
    public double? Result { get; set; }

    public Exception? Failure { get; set; }

    public Task<double?> Measure(string path, CancellationToken cancellationToken)
    {
        MeasureList.Add(path);

        if (Failure is not null) throw Failure;

        return Task.FromResult(Result);
    }
}
