namespace Noxy.NET.Test.MusicTool.Fakes;

public sealed class TestFolder : IDisposable
{
    public TestFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MusicToolTest", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string CreateMp3(string name)
    {
        string path = System.IO.Path.Combine(Path, name);
        File.WriteAllBytes(path, Mp3Bytes());

        return path;
    }

    // Ten MPEG frames of silence: the smallest thing the tagger accepts as an MP3.
    public static byte[] Mp3Bytes()
    {
        byte[] frame = new byte[417];
        new byte[] { 0xFF, 0xFB, 0x90, 0x64 }.CopyTo(frame, 0);

        return [.. Enumerable.Repeat(frame, 10).SelectMany(bytes => bytes)];
    }

    public void Dispose() => Directory.Delete(Path, true);
}
