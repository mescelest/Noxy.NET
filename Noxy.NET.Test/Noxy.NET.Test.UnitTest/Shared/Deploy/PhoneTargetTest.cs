using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Deploy.Targets;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class PhoneTargetTest : IDisposable
{
    private const string _keyFolder = @"C:\keys";

    [Fact]
    public void OnlyTheInstall_AsksForTheSigningKey()
    {
        IReadOnlyList<DeployAction> actionList = new PhoneTarget(_keyFolder).Actions;

        Assert.Equal([PhoneTarget.ActionInstall], actionList.Where(x => x.AsksSigningKey).Select(x => x.Name));
    }

    private readonly FakeLocalProcess _local = new();
    private readonly string _adb = Path.Combine(Path.GetTempPath(), "noxydeploy-adb-" + Guid.NewGuid().ToString("N") + ".exe");

    public PhoneTargetTest() => File.WriteAllText(_adb, "");

    public void Dispose() => File.Delete(_adb);

    private DeployContext Context() => new(new FakeRemoteSession(), _local, DeploySettings.Default with { AdbPath = _adb }, Path.GetTempPath(), _ => { });

    [Fact]
    public async Task Status_OnePhone_ListsIt()
    {
        _local.OutputByPrefix[$"{_adb} devices"] = ["List of devices attached", "R5CT\tdevice"];

        TargetStatus status = await new PhoneTarget(_keyFolder).ReadStatus(Context(), CancellationToken.None);

        Assert.True(status.IsGood);
        Assert.Equal(PhoneTarget.StatusConnected, status.Headline);
        Assert.Equal("R5CT", status.Detail);
    }

    [Fact]
    public async Task Status_NoPhone_SaysSo()
    {
        _local.OutputByPrefix[$"{_adb} devices"] = ["List of devices attached"];

        TargetStatus status = await new PhoneTarget(_keyFolder).ReadStatus(Context(), CancellationToken.None);

        Assert.False(status.IsGood);
        Assert.Equal(PhoneTarget.StatusNoPhone, status.Headline);
    }

    [Fact]
    public async Task Status_NoAdb_SaysSo()
    {
        File.Delete(_adb);

        TargetStatus status = await new PhoneTarget(_keyFolder).ReadStatus(Context(), CancellationToken.None);

        Assert.Equal(PhoneTarget.StatusNoAdb, status.Headline);
        Assert.DoesNotContain(_local.Calls, c => c.Contains("devices", StringComparison.Ordinal));
    }
}
