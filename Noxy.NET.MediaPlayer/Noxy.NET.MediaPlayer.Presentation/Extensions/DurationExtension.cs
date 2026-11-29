namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class DurationExtension
{
    extension(TimeSpan? duration)
    {
        // m:ss under one hour, h:mm:ss from one hour (hours are not wrapped at a day), and empty text when the song has no duration.
        public string ToDurationText()
        {
            if (duration is not { } value) return string.Empty;

            int hours = (int)value.TotalHours;

            return hours > 0 ? $"{hours}:{value.Minutes:00}:{value.Seconds:00}" : $"{value.Minutes}:{value.Seconds:00}";
        }
    }
}
