using System.Text;
using Windows.Storage;
using Windows.Storage.Pickers;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using WinRT.Interop;
using Window = Microsoft.UI.Xaml.Window;

namespace Noxy.NET.PoE2ItemFilter.WindowsApp.Services;

// The dialogs of Windows. The pickers must run on the thread of the window.
public class FileDialogs : IFileDialogs
{
    public Task<string?> OpenText(string title, string extension)
    {
        return MainThread.InvokeOnMainThreadAsync(async () =>
        {
            PickOptions options = new()
            {
                PickerTitle = title,
                FileTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>> { [DevicePlatform.WinUI] = [$".{extension}"] })
            };

            FileResult? result = await FilePicker.Default.PickAsync(options);

            return result is null ? null : await File.ReadAllTextAsync(result.FullPath, Encoding.UTF8);
        });
    }

    public Task<bool> SaveText(string suggestedName, string extension, string content)
    {
        return MainThread.InvokeOnMainThreadAsync(async () =>
        {
            // With the extension in the name: a dot inside it ("v1.2") is not taken for the start of the extension.
            FileSavePicker picker = new() { SuggestedFileName = $"{suggestedName}.{extension}" };
            picker.FileTypeChoices.Add($"{extension} file", [$".{extension}"]);

            if (Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is not Window window)
            {
                throw new InvalidOperationException("There is no window to show the save dialog in.");
            }

            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window));

            StorageFile? file = await picker.PickSaveFileAsync();
            if (file is null) return false;

            await using Stream target = await file.OpenStreamForWriteAsync();
            target.SetLength(0);
            await target.WriteAsync(new UTF8Encoding(false).GetBytes(content));

            return true;
        });
    }
}
