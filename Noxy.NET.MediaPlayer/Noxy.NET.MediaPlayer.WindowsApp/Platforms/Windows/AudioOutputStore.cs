using Windows.Devices.Enumeration;
using Windows.Media.Devices;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.WindowsApp.Services;

// The speakers and headsets of this PC, and which one the app plays on. The choice belongs to this machine, so it is kept here and not with the user's settings.
public class AudioOutputStore
{
    private const string Key = "audio-output";

    // The choice changed, or the chosen device was read again.
    public event Action? Changed;

    // Empty follows Windows' own default.
    public string SelectedID => Preferences.Default.Get(Key, string.Empty);

    // The chosen device, or null for the default: also when the chosen one is not plugged in.
    public DeviceInformation? Selected { get; private set; }

    public async Task<List<DeviceInformation>> GetList()
    {
        List<DeviceInformation> list = [.. await DeviceInformation.FindAllAsync(MediaDevice.GetAudioRenderSelector())];
        Selected = list.Find(x => x.Id == SelectedID);

        return list;
    }

    public async Task Select(string id)
    {
        Preferences.Default.Set(Key, id);
        await GetList();
        Changed?.Invoke();
    }
}
