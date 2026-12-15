using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class DeviceServiceTest
{
    private readonly FakeDeviceStore _storeDevice = new();

    [Fact]
    public async Task GetDeviceID_IsCreatedOnce_AndStable_AcrossServiceInstances()
    {
        Guid first = await new DeviceService(_storeDevice).GetDeviceID();
        Guid second = await new DeviceService(_storeDevice).GetDeviceID();
        Guid third = await new DeviceService(_storeDevice).GetDeviceID();

        Assert.NotEqual(Guid.Empty, first);
        Assert.Equal(first, second);
        Assert.Equal(first, third);
    }

    [Fact]
    public async Task GetName_DefaultsToTheMachineName_AndTheStartOfTheDeviceID()
    {
        DeviceService service = new(_storeDevice, () => "  Desk  ");
        string id = (await service.GetDeviceID()).ToString("N");

        Assert.Equal($"Desk {id[..4]}", await service.GetName());
    }

    [Fact]
    public async Task GetName_Default_IsStable_AndDiffersBetweenDevices()
    {
        DeviceService service = new(_storeDevice, () => "Desk");

        Assert.Equal(await service.GetName(), await service.GetName());
        Assert.NotEqual(await service.GetName(), await new DeviceService(new FakeDeviceStore(), () => "Desk").GetName());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("localhost")]
    [InlineData(" LocalHost ")]
    public async Task GetName_ForNoUsableMachineName_IsNamedThisDevice(string machine)
    {
        Assert.StartsWith("This device ", await new DeviceService(_storeDevice, () => machine).GetName());
    }

    [Fact]
    public async Task GetName_ForAMachineNameOver50Characters_IsCutSoTheWholeNameFitsWhatTheServerAccepts()
    {
        string name = await new DeviceService(_storeDevice, () => new('m', 80)).GetName();

        Assert.Equal(50, name.Length);
    }

    [Fact]
    public async Task SetName_TrimsAndPersists()
    {
        await new DeviceService(_storeDevice).SetName("  Kitchen laptop  ");

        Assert.Equal("Kitchen laptop", await new DeviceService(_storeDevice).GetName());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SetName_Empty_Throws(string name)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => new DeviceService(_storeDevice).SetName(name));
    }

    [Fact]
    public async Task SetName_Over50Characters_Throws_AndFiftyIsAccepted()
    {
        DeviceService service = new(_storeDevice);

        await Assert.ThrowsAsync<ArgumentException>(() => service.SetName(new('a', 51)));
        await service.SetName(new('a', 50));

        Assert.Equal(new('a', 50), await service.GetName());
    }

    [Fact]
    public async Task SetName_Over50Characters_OnlyBecauseOfSurroundingSpaces_IsAccepted()
    {
        DeviceService service = new(_storeDevice);

        await service.SetName($" {new string('a', 50)} ");

        Assert.Equal(new('a', 50), await service.GetName());
    }
}
