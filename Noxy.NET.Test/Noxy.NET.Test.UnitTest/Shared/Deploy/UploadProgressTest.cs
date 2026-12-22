using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class UploadProgressTest
{
    private const long Megabyte = 1024 * 1024;

    private readonly List<string> _lineList = [];

    [Fact]
    public void SaysEachTenPercentOnce()
    {
        UploadProgress progress = new(20 * Megabyte, _lineList.Add);

        progress.Report(Megabyte);
        progress.Report(2 * Megabyte);
        progress.Report(3 * Megabyte);
        progress.Report(4 * Megabyte);

        Assert.Equal(["Uploaded 10% (2 of 20 MB)", "Uploaded 20% (4 of 20 MB)"], _lineList);
    }

    // The SFTP callbacks come from the thread pool, so an older one can arrive after a newer one.
    [Fact]
    public void AnOlderReport_IsIgnored()
    {
        UploadProgress progress = new(20 * Megabyte, _lineList.Add);

        progress.Report(10 * Megabyte);
        progress.Report(4 * Megabyte);

        Assert.Equal(["Uploaded 50% (10 of 20 MB)"], _lineList);
    }

    [Fact]
    public void ASmallUpload_SaysNothing()
    {
        UploadProgress progress = new(1000, _lineList.Add);

        progress.Report(1000);

        Assert.Empty(_lineList);
    }
}
