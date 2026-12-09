using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.Shared.Windows;

namespace Noxy.NET.MediaPlayer.WindowsApp.Services;

// Keeps the place of the window in the preferences of this device, under the key the device reset also clears.
public class DevicePreferenceWindowPlacementStorage(IDevicePreferenceStorage storageDevicePreference) : IWindowPlacementStorage
{
    public Task<string?> Get() => storageDevicePreference.Get(PresentationConstants.WindowPlacementKey);

    public Task Set(string text) => storageDevicePreference.Set(PresentationConstants.WindowPlacementKey, text);
}
