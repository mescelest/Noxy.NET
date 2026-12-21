using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class SshKeyPlanTest : IDisposable
{
    private const string PublicKey = "ssh-ed25519 AAAAC3Nza me@pc";

    private readonly List<string> _journal = [];
    private readonly FakeRemoteSession _remote;
    private readonly FakeLocalProcess _local;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));

    public SshKeyPlanTest()
    {
        _remote = new(_journal);
        _local = new(_journal);
    }

    private string KeyFile => Path.Combine(_folder, ".ssh", "id_ed25519");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private async Task<RunReport> Run()
    {
        DeployContext context = new(_remote, _local, DeploySettings.Default.WithServer(DeployApp.MediaPlayer, ServerSettings.DefaultFor(DeployApp.MediaPlayer) with { User = "pi", KeyFile = KeyFile }), _folder, _ => { });
        return await new DeployRun(new()).Run(SshKeyPlan.Build(), context, _ => { }, CancellationToken.None);
    }

    private void WriteKey()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(KeyFile)!);
        File.WriteAllText(KeyFile, "private");
        File.WriteAllText(KeyFile + ".pub", PublicKey + "\n");
    }

    [Fact]
    public async Task NoKeyFileChosen_Fails_WithoutMakingOne()
    {
        DeployContext context = new(_remote, _local, DeploySettings.Default, _folder, _ => { });

        RunReport report = await new DeployRun(new()).Run(SshKeyPlan.Build(), context, _ => { }, CancellationToken.None);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Empty(_journal);
    }

    [Fact]
    public async Task KeyExists_DoesNotRegenerate()
    {
        WriteKey();

        RunReport report = await Run();

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.Contains("ssh-keygen", StringComparison.Ordinal));
    }

    [Fact]
    public async Task KeyMissing_Generates_ThenInstalls()
    {
        _local.OnRun = (_, _) => WriteKey();

        RunReport report = await Run();

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        int generate = _journal.FindIndex(entry => entry.StartsWith("local: ssh-keygen", StringComparison.Ordinal));
        int install = _journal.FindIndex(entry => entry.StartsWith("run: ", StringComparison.Ordinal));
        Assert.True(generate >= 0 && install > generate, string.Join("\n", _journal));
        Assert.Contains(_local.ArgumentLists, a => a.Contains("-f") && a.Contains(KeyFile) && a.Contains("ed25519"));
    }

    [Fact]
    public async Task Install_AppendsOnlyWhenTheKeyIsNotThereYet_AndQuotesIt()
    {
        WriteKey();

        await Run();

        string command = _journal.Single(entry => entry.StartsWith("run: ", StringComparison.Ordinal));
        Assert.Contains("grep -qxF '" + PublicKey + "' ~/.ssh/authorized_keys", command);
        Assert.True(command.IndexOf("grep -qxF", StringComparison.Ordinal) < command.IndexOf(">> ~/.ssh/authorized_keys", StringComparison.Ordinal));
        Assert.Contains("chmod 600 ~/.ssh/authorized_keys", command);
    }

    [Fact]
    public async Task KeygenFails_StopsBeforeTheServerIsTouched()
    {
        _local.ExitCodeByPrefix["ssh-keygen"] = 1;

        RunReport report = await Run();

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("run: ", StringComparison.Ordinal));
    }
}
