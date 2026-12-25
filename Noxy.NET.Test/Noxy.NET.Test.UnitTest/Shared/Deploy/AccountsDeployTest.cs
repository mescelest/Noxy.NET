using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

// The login server: a server only, with no app to install.
public class AccountsDeployTest
{
    [Fact]
    public void App_HasItsServerNames_AndNoPcApp()
    {
        RepoPaths paths = new(@"D:\repo", DeployApp.Accounts);

        Assert.Equal(DeployApp.Accounts, DeployApp.Find("accounts"));
        Assert.Equal(Path.Combine(@"D:\repo", "Noxy.NET.Accounts", "Noxy.NET.Accounts.API"), paths.Api);
        Assert.Equal(Path.Combine(@"D:\repo", "Noxy.NET.Accounts", "Noxy.NET.Accounts.ServerPersistence"), paths.Persistence);
        Assert.False(DeployApp.Accounts.HasPc);
        Assert.False(DeployApp.Accounts.HasPhone);
        Assert.Throws<InvalidOperationException>(() => paths.WindowsAppProject);
        Assert.Equal(5003, DeploySettings.Default.ServerFor(DeployApp.Accounts).Port);
    }

    [Fact]
    public void SetupScript_UsesTheServersNames()
    {
        ServerSettings server = DeploySettings.Default.WithServer(DeployApp.Accounts, new("10.0.0.2", "pi", "linux-arm64", 900, "accounts.example", "accounts", 5003)).ServerFor(DeployApp.Accounts);

        string script = SetupScript.Build(server, new HashSet<string> { SetupScript.PartService }, "me@example.com", "secret", "setupkey");

        Assert.Contains("ExecStart=/opt/accounts/Noxy.NET.Accounts.API", script);
        Assert.Contains("ConnectionStrings__Database=Data Source=/var/lib/accounts/Noxy.NET.Accounts.sqlite", script);
        Assert.Contains("ASPNETCORE_URLS=http://127.0.0.1:5003", script);
        Assert.Contains("Registration__AdministratorEmailList__0=me@example.com", script);
        Assert.Contains("Authentication__Secret=secret", script);
        Assert.DoesNotContain("Accounts__", script);
    }
}
