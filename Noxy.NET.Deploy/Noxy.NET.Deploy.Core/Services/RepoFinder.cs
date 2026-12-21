namespace Noxy.NET.Deploy.Services;

public static class RepoFinder
{
    private const string SolutionFile = "Noxy.NET.sln";

    // The folder that holds the solution, looking from startFolder up. Null when there is none.
    public static string? Find(string startFolder)
    {
        DirectoryInfo? folder = new(startFolder);
        while (folder is not null)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFile))) return folder.FullName;
            folder = folder.Parent;
        }

        return null;
    }
}
