using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Deploy.Targets;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class PcTargetTest
{
    private readonly FakeLocalProcess _local = new();

    private DeployContext Context() => new(new FakeRemoteSession(), _local, DeploySettings.Default, Path.GetTempPath(), _ => { });

    [Fact]
    public async Task Status_IsccAndSdkThere_IsReady()
    {
        TargetStatus status = await new PcTarget(DeployApp.MediaPlayer, new FakeIsccFinder(() => @"C:\Inno\ISCC.exe")).ReadStatus(Context(), CancellationToken.None);

        Assert.True(status.IsGood);
        Assert.Equal(PcTarget.StatusReady, status.Headline);
        Assert.Equal(@"C:\Inno\ISCC.exe", status.Detail);
    }

    [Fact]
    public async Task Status_NoIscc_SaysSo()
    {
        TargetStatus status = await new PcTarget(DeployApp.MediaPlayer, new FakeIsccFinder(() => null)).ReadStatus(Context(), CancellationToken.None);

        Assert.False(status.IsGood);
        Assert.Equal(PcTarget.StatusNoIscc, status.Headline);
    }

    [Fact]
    public async Task Status_NoDotnet_SaysSo()
    {
        _local.ExitCodeByPrefix["dotnet --version"] = -1;

        TargetStatus status = await new PcTarget(DeployApp.MediaPlayer, new FakeIsccFinder(() => @"C:\Inno\ISCC.exe")).ReadStatus(Context(), CancellationToken.None);

        Assert.False(status.IsGood);
        Assert.Equal(PcTarget.StatusNoSdk, status.Headline);
    }

    [Fact]
    public void Actions_InstallAndBuildOnly()
    {
        PcTarget target = new(DeployApp.MediaPlayer, new FakeIsccFinder(() => null));

        Assert.Equal([PcTarget.ActionInstall, PcTarget.ActionBuildOnly], target.Actions.Select(a => a.Name));
        Assert.Equal("Build and install the PC app (MediaPlayer)", target.Actions[0].Build(new(new HashSet<string>())).Name);
        Assert.Equal("Build the PC installer (MediaPlayer)", target.Actions[1].Build(new(new HashSet<string>())).Name);
    }
}
