using Noxy.NET.MediaPlayer.Maui.Resources;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Maui.Services;

public class AudioPicker : IAudioPicker
{
    private const string AndroidAudioType = "audio/*";

    private static readonly FilePickerFileType AudioType = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        [DevicePlatform.WinUI] = PresentationConstants.UploadExtensionList,
        [DevicePlatform.Android] = (string[])[AndroidAudioType]
    });

    public async Task<List<UploadFile>> Pick()
    {
        IEnumerable<FileResult>? fileList = await FilePicker.Default.PickMultipleAsync(new() { PickerTitle = MauiTexts.UploadPickerTitle, FileTypes = AudioType });

        // The file is opened from its path when it is sent, as many times as it takes: the dialog hands over no stream that has to be kept.
        return [.. (fileList ?? []).Select(file => new UploadFile(file.FileName, file.ContentType, () => File.OpenRead(file.FullPath)))];
    }
}
