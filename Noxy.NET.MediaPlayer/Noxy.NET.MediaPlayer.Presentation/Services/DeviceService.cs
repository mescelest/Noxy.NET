using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class DeviceService(IDeviceStore storeDevice, Func<string>? machineName = null) : IDeviceService
{
    private const int DefaultSuffixLength = 4;

    private readonly SemaphoreSlim _idLock = new(1, 1);

    public async Task<Guid> GetDeviceID()
    {
        await _idLock.WaitAsync();
        try
        {
            Guid? id = await storeDevice.GetDeviceID();
            if (id is not null) return id.Value;

            Guid created = Guid.NewGuid();
            await storeDevice.SetDeviceID(created);
            return created;
        }
        finally
        {
            _idLock.Release();
        }
    }

    public async Task<string> GetName()
    {
        return await storeDevice.GetDeviceName() ?? DefaultName(await GetDeviceID());
    }

    // The machine's name with the start of the device ID after it, so two devices never share a default name and the name stays the same from one start to the next. A machine with no name, or the "localhost" some systems report, is "This device". The machine's part is cut so the whole fits the length a name may have and the server accepts it.
    private string DefaultName(Guid id)
    {
        string suffix = $" {id.ToString("N")[..DefaultSuffixLength]}";
        string name = (machineName?.Invoke() ?? Environment.MachineName).Trim();
        if (name.Length == 0 || name.Equals("localhost", StringComparison.OrdinalIgnoreCase)) name = PresentationTexts.DefaultDeviceName;

        int maxLength = PresentationConstants.DeviceNameMaxLength - suffix.Length;
        if (name.Length > maxLength) name = name[..maxLength].TrimEnd();

        return name + suffix;
    }

    public async Task SetName(string name)
    {
        string trimmed = name.Trim();
        switch (trimmed.Length)
        {
            case 0:
                throw new ArgumentException("The device name cannot be empty.", nameof(name));
            case > PresentationConstants.DeviceNameMaxLength:
                throw new ArgumentException($"The device name cannot be longer than {PresentationConstants.DeviceNameMaxLength} characters.", nameof(name));
            default:
                await storeDevice.SetDeviceName(trimmed);
                break;
        }
    }
}
