namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

// How several names, such as a song's artists, are shown: "a, b, c & d".
public static class NameListExtension
{
    extension(IReadOnlyList<string> nameList)
    {
        public string ToNameText()
        {
            return nameList.Count < 2 ? string.Concat(nameList) : $"{string.Join(", ", nameList.Take(nameList.Count - 1))} & {nameList[^1]}";
        }
    }

    extension(string? joinedNames)
    {
        // The names as they are stored, apart by semicolons.
        public string ToNameText()
        {
            string[] nameList = joinedNames?.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];

            return nameList.ToNameText();
        }
    }
}
