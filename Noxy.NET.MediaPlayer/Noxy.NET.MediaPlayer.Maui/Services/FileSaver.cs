using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
#if WINDOWS
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;
using Window = Microsoft.UI.Xaml.Window;
// ReSharper disable once RedundantUsingDirective
using Noxy.NET.MediaPlayer.Maui.Resources;
#endif

namespace Noxy.NET.MediaPlayer.Maui.Services;

public class FileSaver : IFileSaver
{
#if WINDOWS
    public async Task<bool> Save(string suggestedName, Stream content)
    {
        string extension = Path.GetExtension(suggestedName);
        FileSavePicker picker = new() { SuggestedFileName = Path.GetFileNameWithoutExtension(suggestedName) };
        picker.FileTypeChoices.Add(MauiTexts.FileSaverMediaFile, [string.IsNullOrEmpty(extension) ? "." : extension]);

        if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is not Window window)
        {
            throw new InvalidOperationException("There is no window to show the save dialog in.");
        }

        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window));

        StorageFile? file = await picker.PickSaveFileAsync();
        if (file is null) return false;

        await using Stream target = await file.OpenStreamForWriteAsync();
        target.SetLength(0);
        await content.CopyToAsync(target);

        return true;
    }
#else
    // No save dialog here: the file is written to the cache and handed to the share sheet.
    public async Task<bool> Save(string suggestedName, Stream content)
    {
        string path = Path.Combine(FileSystem.CacheDirectory, Path.GetFileName(suggestedName));
        await using (FileStream target = File.Create(path))
        {
            await content.CopyToAsync(target);
        }

        await Share.Default.RequestAsync(new ShareFileRequest { Title = suggestedName, File = new(path) });

        return true;
    }
#endif
}
