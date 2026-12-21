using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class RepoFinderTest : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    [Fact]
    public void Find_WalksUpToTheFolderWithTheSolution()
    {
        string deep = Path.Combine(_root, "Noxy.NET.Deploy", "bin", "Debug");
        Directory.CreateDirectory(deep);
        File.WriteAllText(Path.Combine(_root, "Noxy.NET.sln"), "");

        Assert.Equal(_root, RepoFinder.Find(deep));
    }

    [Fact]
    public void Find_NoSolutionAbove_GivesNull()
    {
        Directory.CreateDirectory(_root);

        Assert.Null(RepoFinder.Find(_root));
    }
}
