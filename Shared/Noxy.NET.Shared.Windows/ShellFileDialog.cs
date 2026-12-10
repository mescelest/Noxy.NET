using System.Runtime.InteropServices;
using WinRT.Interop;
using Window = Microsoft.UI.Xaml.Window;

namespace Noxy.NET.Shared.Windows;

// The file dialogs of Windows through their COM interface: unlike the pickers of WinRT, they can be told which folder to open in.
// Each method answers with the chosen path, or null when the user cancelled. Extensions are given without a dot.
public static class ShellFileDialog
{
    private const uint OptionOverwritePrompt = 0x2;
    private const uint OptionPickFolders = 0x20;
    private const uint OptionForceFileSystem = 0x40;
    private const uint OptionPickSeveral = 0x200;
    private const uint OptionPathMustExist = 0x800;
    private const uint OptionFileMustExist = 0x1000;
    private const uint DisplayNameFileSystemPath = 0x80058000;
    private const int ResultCancelled = unchecked((int)0x800704C7);

    public static Task<string?> PickFolder(string? startFolder, string? title = null)
    {
        return Show(() => new FileOpenDialog(), dialog => Prepare(dialog, startFolder, title, OptionPickFolders | OptionPathMustExist), ReadPath);
    }

    public static Task<string?> PickFile(string? startFolder, string? extension = null, string? title = null)
    {
        return Show(() => new FileOpenDialog(), dialog =>
        {
            Prepare(dialog, startFolder, title, OptionFileMustExist);
            if (extension is not null) SetExtension(dialog, extension);
        }, ReadPath);
    }

    // Empty when the user cancelled.
    public static async Task<List<string>> PickFiles(string? startFolder, string? extension = null, string? title = null)
    {
        return await Show(() => new FileOpenDialog(), dialog =>
        {
            Prepare(dialog, startFolder, title, OptionFileMustExist | OptionPickSeveral);
            if (extension is not null) SetExtension(dialog, extension);
        }, ReadPathList) ?? [];
    }

    public static Task<string?> PickSaveFile(string fileName, string extension, string? startFolder)
    {
        return Show(() => new FileSaveDialog(), dialog =>
        {
            Prepare(dialog, startFolder, null, OptionOverwritePrompt | OptionPathMustExist);
            SetExtension(dialog, extension);

            // With the extension in the name: a dot inside it ("v1.2") is not taken for the start of the extension.
            dialog.SetFileName($"{fileName}.{extension}");
        }, ReadPath);
    }

    private static void Prepare(IFileDialog dialog, string? startFolder, string? title, uint options)
    {
        dialog.GetOptions(out uint current);
        dialog.SetOptions(current | options | OptionForceFileSystem);

        if (title is not null) dialog.SetTitle(title);
        if (!Directory.Exists(startFolder)) return;

        Guid id = typeof(IShellItem).GUID;
        SHCreateItemFromParsingName(Path.GetFullPath(startFolder), IntPtr.Zero, ref id, out IShellItem folder);
        dialog.SetFolder(folder);
    }

    private static void SetExtension(IFileDialog dialog, string extension)
    {
        FilterSpec[] filterList = [new() { Name = $"{extension} file", Pattern = $"*.{extension}" }];
        dialog.SetFileTypes((uint)filterList.Length, filterList);
        dialog.SetDefaultExtension(extension);
    }

    // The dialog runs on a thread of its own, owned by the window of the app: its message loop then never runs inside one of the app's own events.
    private static async Task<T?> Show<T>(Func<object> create, Action<IFileDialog> prepare, Func<IFileDialog, T> read) where T : class
    {
        IntPtr owner = await MainThread.InvokeOnMainThreadAsync(GetWindowHandle);
        TaskCompletionSource<T?> completion = new();

        Thread thread = new(() =>
        {
            try
            {
                IFileDialog dialog = (IFileDialog)create();
                prepare(dialog);

                int result = dialog.Show(owner);
                if (result == ResultCancelled)
                {
                    completion.SetResult(null);
                    return;
                }

                Marshal.ThrowExceptionForHR(result);
                completion.SetResult(read(dialog));
            }
            catch (Exception e)
            {
                completion.SetException(e);
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        return await completion.Task;
    }

    private static string ReadPath(IFileDialog dialog)
    {
        dialog.GetResult(out IShellItem item);

        return PathOf(item);
    }

    private static List<string> ReadPathList(IFileDialog dialog)
    {
        ((IFileOpenDialog)dialog).GetResults(out IShellItemArray array);
        array.GetCount(out uint count);
        List<string> list = [];

        for (uint index = 0; index < count; index++)
        {
            array.GetItemAt(index, out IShellItem item);
            list.Add(PathOf(item));
        }

        return list;
    }

    private static string PathOf(IShellItem item)
    {
        item.GetDisplayName(DisplayNameFileSystemPath, out string path);

        return path;
    }

    private static IntPtr GetWindowHandle()
    {
        if (Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is not Window window)
        {
            throw new InvalidOperationException("There is no window to show the dialog in.");
        }

        return WindowNative.GetWindowHandle(window);
    }

    #region -- COM --

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid id, out IShellItem item);

    [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
    private class FileOpenDialog;

    [ComImport, Guid("C0B4E2F3-BA21-4773-8DBA-335EC946EB8B")]
    private class FileSaveDialog;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FilterSpec
    {
        [MarshalAs(UnmanagedType.LPWStr)]
        public string Name;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string Pattern;
    }

    // The methods are in the order Windows declares them: the order is what binds them, not the names. Those that are not used only hold their place.
    [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileDialog
    {
        [PreserveSig]
        int Show(IntPtr owner);

        void SetFileTypes(uint count, [MarshalAs(UnmanagedType.LPArray)] FilterSpec[] filterList);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr events, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem folder);
        void SetFolder(IShellItem folder);
        void GetFolder(out IShellItem folder);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void GetResult(out IShellItem item);
        void AddPlace(IShellItem item, int place);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
    }

    // The open dialog has all of the above and then its own. COM interop does not carry methods over from a base interface, so they are declared again.
    [ComImport, Guid("d57c7288-d4ad-4768-be02-9d969532d960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig]
        int Show(IntPtr owner);

        void SetFileTypes(uint count, [MarshalAs(UnmanagedType.LPArray)] FilterSpec[] filterList);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr events, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem folder);
        void SetFolder(IShellItem folder);
        void GetFolder(out IShellItem folder);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void GetResult(out IShellItem item);
        void AddPlace(IShellItem item, int place);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
        void Close(int result);
        void SetClientGuid(ref Guid id);
        void ClearClientData();
        void SetFilter(IntPtr filter);
        void GetResults(out IShellItemArray items);
    }

    [ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemArray
    {
        void BindToHandler(IntPtr context, ref Guid handler, ref Guid id, out IntPtr result);
        void GetPropertyStore(int flags, ref Guid id, out IntPtr result);
        void GetPropertyDescriptionList(IntPtr key, ref Guid id, out IntPtr result);
        void GetAttributes(int flags, uint mask, out uint attributes);
        void GetCount(out uint count);
        void GetItemAt(uint index, out IShellItem item);
    }

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr context, ref Guid handler, ref Guid id, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
    }

    #endregion -- COM --
}
