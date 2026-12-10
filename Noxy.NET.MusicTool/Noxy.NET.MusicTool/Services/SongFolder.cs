namespace Noxy.NET.MusicTool.Services;

public static class SongFolder
{
    // Never overwrites: a name that is taken gets " (2)", " (3)" and so on.
    public static string Move(string pathFile, string folder, string fileName)
    {
        string target = Path.Combine(folder, fileName);
        for (int number = 2; Path.Exists(target); number++)
        {
            target = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(fileName)} ({number}){Path.GetExtension(fileName)}");
        }

        File.Move(pathFile, target);

        return target;
    }
}
