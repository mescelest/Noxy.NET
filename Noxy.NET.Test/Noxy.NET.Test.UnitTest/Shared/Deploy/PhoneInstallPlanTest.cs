using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class PhoneInstallPlanTest : IDisposable
{
    private const string Fingerprint = "AA:BB:CC:DD";
    private readonly List<string> _journal = [];
    private readonly FakeLocalProcess _local;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));
    private readonly string _adb;
    private readonly string _keyFolder;
    private readonly DeploySettings _settings;
    private readonly PhoneToolFinders _finders = new(() => "keytool", _ => "apksigner.bat");
    private bool _makeApk = true;
    private string _signerSha1 = "aabbccdd";

    public PhoneInstallPlanTest()
    {
        Directory.CreateDirectory(_folder);
        _adb = Path.Combine(_folder, "adb.exe");
        File.WriteAllText(_adb, "");
        _keyFolder = Path.Combine(_folder, "keys");
        _settings = DeploySettings.Default with { RepoFolder = Path.Combine(_folder, "repo"), AdbPath = _adb, SdkPath = Path.Combine(_folder, "sdk") };
        _local = new(_journal);
        string project = new RepoPaths(_settings.RepoFolder, DeployApp.MediaPlayer).AndroidAppProject;
        _local.OutputByPrefix[$"dotnet msbuild {project} -getProperty:NoxyAndroidTfm"] = ["net11.0-android"];
        _local.OutputByPrefix["keytool -list"] = [$"Certificate fingerprints:", $"\t SHA1: {Fingerprint}"];
        _local.OutputByPrefix[$"{_adb} devices"] = ["List of devices attached", "R5CT123\tdevice"];
        _local.OutputByPrefix[$"{_adb} install"] = ["Performing Streamed Install", "Success"];
        _local.OnRun = (file, argumentList) =>
        {
            if (file == "keytool" && argumentList[0] == "-genkeypair") File.WriteAllText(Keystore, "");
            if (file == "dotnet" && argumentList[0] == "publish" && _makeApk)
            {
                Directory.CreateDirectory(Scratch);
                File.WriteAllText(ApkFile, "");
            }
        };
        _local.OutputByPrefix["apksigner.bat verify"] = ["Signer #1 certificate DN: CN=NoxyPlayer"];
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private string Scratch => Path.Combine(_folder, "scratch", PhoneBuild.PublishFolderName);
    private string ApkFile => Path.Combine(Scratch, PhoneBuild.ApkName);
    private string Keystore => Path.Combine(_keyFolder, "noxyplayer.keystore");
    private string PasswordFile => Path.Combine(_keyFolder, "noxyplayer.password");

    private string ApkFolder => Path.Combine(_folder, "apk-out");

    private Task<RunReport> Run(bool install, string? keyFolder = null, string? apkFolder = null)
    {
        _local.OutputByPrefix["apksigner.bat verify"] = [$"Signer #1 certificate SHA-1 digest: {_signerSha1}"];
        return new DeployRun(new()).Run(PhoneInstallPlan.Build(install, apkFolder ?? ApkFolder, keyFolder ?? _keyFolder, _finders),
            new(new FakeRemoteSession(), _local, _settings, Path.Combine(_folder, "scratch"), _ => { }), _ => { }, CancellationToken.None);
    }

    private void MakeKey()
    {
        Directory.CreateDirectory(_keyFolder);
        File.WriteAllText(Keystore, "");
        File.WriteAllText(PasswordFile, "x\nx\n");
    }

    [Fact]
    public async Task NoKeyFolderChosen_FailsAndMakesNoKey()
    {
        RunReport report = await Run(true, "");

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, x => x.StartsWith("keytool", StringComparison.Ordinal));
    }

    private int IndexOf(string start) => _journal.FindIndex(e => e.StartsWith(start, StringComparison.Ordinal));

    [Fact]
    public async Task Build_FirstRun_CreatesKeyBeforePublish_WithAPasswordFile()
    {
        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        int create = IndexOf("local: keytool -genkeypair");
        int publish = IndexOf("local: dotnet publish");
        Assert.True(create >= 0 && publish > create, string.Join("\n", _journal));
        string[] lines = File.ReadAllLines(PasswordFile);
        Assert.Equal(2, lines.Length);
        Assert.Equal(lines[0], lines[1]);
        Assert.Equal(48, lines[0].Length);
        Assert.DoesNotContain(_journal, e => e.Contains(lines[0], StringComparison.Ordinal));
    }

    [Fact]
    public async Task Build_KeyExists_DoesNotRecreate()
    {
        MakeKey();

        await Run(false);

        Assert.DoesNotContain(_journal, e => e.Contains("-genkeypair", StringComparison.Ordinal));
        Assert.Equal("x\nx\n", File.ReadAllText(PasswordFile).Replace("\r\n", "\n"));
    }

    [Fact]
    public async Task Build_HalfAKey_StopsAndNamesTheMissingFile()
    {
        Directory.CreateDirectory(_keyFolder);
        File.WriteAllText(Keystore, "");

        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains(PasswordFile, report.Message);
        Assert.DoesNotContain(_journal, e => e.StartsWith("local: dotnet", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Build_KeyCreationFails_LeavesNoHalfAKey()
    {
        _local.ExitCodeByPrefix["keytool -genkeypair"] = 1;
        _local.OnRun = null;

        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.False(File.Exists(PasswordFile));
    }

    [Fact]
    public async Task Build_KeyFolderTrailingBackslashIsTrimmed()
    {
        MakeKey();

        await Run(false, _keyFolder + "\\");

        string publish = _journal.Single(e => e.StartsWith("local: dotnet publish", StringComparison.Ordinal));
        Assert.Contains($"-p:NoxyKeyFolder={_keyFolder} ", publish + " ");
        Assert.DoesNotContain(@"keys\ ", publish + " ");
    }

    [Fact]
    public async Task Build_NoDevice_StopsBeforeTheBuild()
    {
        MakeKey();
        _local.OutputByPrefix[$"{_adb} devices"] = ["List of devices attached"];

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("No phone found", report.Message);
        Assert.DoesNotContain(_journal, e => e.StartsWith("local: dotnet publish", StringComparison.Ordinal));
        Assert.DoesNotContain(_journal, e => e.StartsWith($"local: {_adb} install", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("R5CT\tunauthorized", "Allow USB debugging")]
    [InlineData("R5CT\toffline", "not ready")]
    public async Task Build_PhoneNotUsable_SaysWhy(string deviceLine, string expected)
    {
        MakeKey();
        _local.OutputByPrefix[$"{_adb} devices"] = ["List of devices attached", deviceLine];

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains(expected, report.Message);
    }

    [Fact]
    public async Task Build_TwoDevices_Stops()
    {
        MakeKey();
        _local.OutputByPrefix[$"{_adb} devices"] = ["List of devices attached", "A\tdevice", "B\tdevice"];

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("More than one device", report.Message);
    }

    [Fact]
    public async Task Build_NoAdb_Stops()
    {
        MakeKey();
        File.Delete(_adb);

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("adb was not found", report.Message);
    }

    [Fact]
    public async Task Build_ApkSignedWithAnotherKey_StopsBeforeAdb()
    {
        MakeKey();
        _signerSha1 = "ffeeddcc";

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("not signed with your key", report.Message);
        Assert.DoesNotContain(_journal, e => e.StartsWith($"local: {_adb} install", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Build_NoApk_Fails()
    {
        MakeKey();
        _makeApk = false;

        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains(PhoneBuild.ApkName, report.Message);
    }

    [Fact]
    public async Task Build_AdbOutputWithoutSuccess_Fails()
    {
        MakeKey();
        _local.OutputByPrefix[$"{_adb} install"] = ["Performing Streamed Install"];

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
    }

    [Fact]
    public async Task Build_UpdateIncompatible_SaysToUninstall()
    {
        MakeKey();
        _local.OutputByPrefix[$"{_adb} install"] = ["Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE]"];
        _local.ExitCodeByPrefix[$"{_adb} install"] = 1;

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("signed with another key", report.Message);
    }

    [Fact]
    public async Task Install_RunsAdbInstallWithTheApk()
    {
        MakeKey();

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.Contains($"local: {_adb} install -r {ApkFile}", _journal);
    }

    [Fact]
    public async Task BuildOnly_NeverCallsAdb()
    {
        MakeKey();

        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.DoesNotContain(_journal, e => e.StartsWith($"local: {_adb}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BuildOnly_PutsTheSignedApkInTheFolder()
    {
        MakeKey();

        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.True(File.Exists(Path.Combine(ApkFolder, PhoneBuild.ApkName)));
    }

    [Fact]
    public async Task BuildOnly_WithoutAFolder_Fails_AndSaysSo()
    {
        MakeKey();

        RunReport report = await Run(false, apkFolder: "");

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("folder", report.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Install_NeedsNoFolder_AndCopiesNothing()
    {
        MakeKey();

        RunReport report = await Run(true, apkFolder: "");

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.False(Directory.Exists(ApkFolder));
    }
}
