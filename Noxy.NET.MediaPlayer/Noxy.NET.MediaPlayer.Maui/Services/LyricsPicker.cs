using Noxy.NET.MediaPlayer.Maui.Resources;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Maui.Services;

public class LyricsPicker : ILyricsPicker
{
    // Android has no type for .lrc, so it is offered every file and the server decides.
    private const string AndroidAnyType = "*/*";

    private static readonly FilePickerFileType LyricsType = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.WinUI] = (string[])[".lrc", ".txt"],
        [DevicePlatform.Android] = (string[])[AndroidAnyType]
    });

    public async Task<List<(string FileName, byte[] Content)>> Pick()
    {
        IEnumerable<FileResult>? fileList = await FilePicker.Default.PickMultipleAsync(new() { PickerTitle = MauiTexts.LyricsPickerTitle, FileTypes = LyricsType });

        List<(string FileName, byte[] Content)> pickedList = [];
        foreach (FileResult file in fileList ?? [])
        {
            await using Stream stream = await file.OpenReadAsync();
            using MemoryStream copy = new();
            await stream.CopyToAsync(copy);
            pickedList.Add((file.FileName, copy.ToArray()));
        }

        return pickedList;
    }
}
