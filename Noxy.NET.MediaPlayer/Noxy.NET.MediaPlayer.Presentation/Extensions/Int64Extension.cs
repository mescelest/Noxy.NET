using System.Globalization;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class Int64Extension
{
    private static readonly string[] UnitList = ["B", "KB", "MB", "GB", "TB"];

    extension(long bytes)
    {
        // The size in the largest unit that keeps the number under 1024 (TB is the last), with at most one decimal: 1.5 KB, 5 MB.
        public string ToSizeText()
        {
            double value = bytes;
            int unit = 0;
            while (value >= 1024 && unit < UnitList.Length - 1)
            {
                value /= 1024;
                unit++;
            }

            return string.Create(CultureInfo.CurrentCulture, $"{value:0.#} {UnitList[unit]}");
        }
    }
}
