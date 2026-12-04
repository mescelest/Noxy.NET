namespace Noxy.NET.MediaPlayer.Application.Extensions;

public static class StringExtension
{
    extension(string value)
    {
        public string CutAt(int maxLength)
        {
            if (value.Length <= maxLength) return value;

            string cut = value[..maxLength];
            if (char.IsHighSurrogate(cut[^1])) cut = cut[..^1];

            return cut.TrimEnd();
        }
    }
}
