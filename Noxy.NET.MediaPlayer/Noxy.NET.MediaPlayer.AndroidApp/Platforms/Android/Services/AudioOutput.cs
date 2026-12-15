using Android.Content;
using Android.Media;
using Android.Provider;
using Noxy.NET.MediaPlayer.AndroidApp.Resources;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// Where this phone's sound goes. Android decides that; the app reads it, and opens Android's own switcher to change it.
public class AudioOutput
{
    private const string PanelAction = "com.android.settings.panel.action.MEDIA_OUTPUT";
    private const string PanelPackageExtra = "com.android.settings.panel.extra.PACKAGE_NAME";

    private readonly AudioManager? _manager = Android.App.Application.Context.GetSystemService(Context.AudioService) as AudioManager;

    public AudioOutputInfo Read()
    {
        AudioDeviceInfo? device = Current();

        return device?.Type switch
        {
            { } type when IsBluetooth(type) => new(device.ProductName ?? AndroidTexts.OutputBluetooth, "bluetooth"),
            AudioDeviceType.WiredHeadphones or AudioDeviceType.WiredHeadset or AudioDeviceType.UsbHeadset => new(AndroidTexts.OutputHeadphones, "headphones"),
            AudioDeviceType.UsbDevice or AudioDeviceType.Hdmi or AudioDeviceType.Dock => new(device.ProductName ?? AndroidTexts.OutputExternal, "speaker"),
            _ => new(AndroidTexts.OutputSpeaker, "volume_up")
        };
    }

    // The newer kinds of Bluetooth device only exist on the Android versions that added them.
    private static bool IsBluetooth(AudioDeviceType type) =>
        type == AudioDeviceType.BluetoothA2dp
        || (OperatingSystem.IsAndroidVersionAtLeast(31) && type is AudioDeviceType.BleHeadset or AudioDeviceType.BleSpeaker)
        || (OperatingSystem.IsAndroidVersionAtLeast(28) && type == AudioDeviceType.HearingAid);

    public void OpenSwitcher()
    {
        Context context = Android.App.Application.Context;
        if (OperatingSystem.IsAndroidVersionAtLeast(34) && MediaRouter2.GetInstance(context).ShowSystemOutputSwitcher()) return;

        // Before Android 14 there is only the settings panel, and before that the sound settings.
        using Intent panel = new(PanelAction);
        panel.PutExtra(PanelPackageExtra, context.PackageName);
        panel.AddFlags(ActivityFlags.NewTask);
        try
        {
            context.StartActivity(panel);
        }
        catch (ActivityNotFoundException)
        {
            using Intent settings = new(Settings.ActionSoundSettings);
            settings.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(settings);
        }
    }

    // Android 13 says where media goes. Before that it is worked out as Android would pick: Bluetooth, then wires, then the speaker.
    private AudioDeviceInfo? Current()
    {
        if (_manager is null) return null;

        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            using AudioAttributes attributes = new AudioAttributes.Builder().SetUsage(AudioUsageKind.Media)!.Build()!;
            return _manager.GetAudioDevicesForAttributes(attributes).FirstOrDefault();
        }

        AudioDeviceInfo[] list = _manager.GetDevices(GetDevicesTargets.Outputs) ?? [];

        return list.FirstOrDefault(x => x.Type == AudioDeviceType.BluetoothA2dp)
               ?? list.FirstOrDefault(x => x.Type is AudioDeviceType.WiredHeadphones or AudioDeviceType.WiredHeadset or AudioDeviceType.UsbHeadset);
    }
}
