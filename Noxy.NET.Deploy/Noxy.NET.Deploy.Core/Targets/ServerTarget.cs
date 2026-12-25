using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Targets;

// The MediaPlayer API on the Linux server.
public class ServerTarget : IDeployTarget
{
    public const string ActionUpdate = "Upgrade the server";
    public const string ActionRestart = "Restart the service";
    public const string ActionLogs = "Show the live log";
    public const string ActionSetup = "Install the server";
    public const string ActionReset = "Start the database over";

    public const string ResetWarning = "Everything in the {0} database on the server is deleted: accounts and all they hold. A copy is left on the server.";

    public const string OptionPublish = "publish";
    public const string OptionMigrate = "migrate";

    public const string StatusRunning = "Running on {0}";
    public const string StatusStopped = "Not running on {0}";
    public const string StatusNotSetUp = "The service does not exist yet on {0}";
    public const string StatusNoServer = "No server in Settings yet";

    public string Name => "Server";

    public IReadOnlyList<DeployAction> Actions { get; }

    public ServerTarget(ServerSettings server) => Actions = BuildActions(server);

    private static List<DeployAction> BuildActions(ServerSettings server) =>
    [
        SetupAction(server),
        new(ActionUpdate, "cloud_upload",
            [
                new(OptionPublish, "Publish and upload the app", true, "Builds the API for the server and copies it over, replacing the running version."),
                new(OptionMigrate, "Migrate the database (backs up the old one first)", true, "Copies the database aside as a backup, migrates it here and sends it back. The backup is named in the log.")
            ],
            true, input => Named(server.App, ServerUpdatePlan.Build(input.Ticked.Contains(OptionPublish), input.Ticked.Contains(OptionMigrate))))
        {
            Check = chosen => chosen.Count == 0 ? "Tick at least one step." : null,
            Description = "Stops the service, brings the app and the database up to date, and starts the service again, also when a step fails."
        },
        new(ActionReset, "delete_forever",
            [new(OptionPublish, "Publish and upload the app", true, "Sends the app that matches the new database. Leave it ticked unless the server already runs this version.")],
            true, input => Named(server.App, ServerResetPlan.Build(input.Ticked.Contains(OptionPublish))))
        {
            Description = "Replaces the server's database with an empty one made from the current migrations. The old one is kept as a backup on the server.",
            Warning = string.Format(ResetWarning, server.App.Name)
        },
        new(ActionRestart, "restart_alt", [], false, _ => Named(server.App, ServerRestartPlan.Build()))
        {
            Description = "Restarts the service and says whether it came up.",
            IsGeneral = true
        },
        new(ActionLogs, "terminal", [], false, _ => Named(server.App, new("Live log", [new StreamServerLogStep()], []) { Kind = RunKindEnum.Stream }))
        {
            Description = "Follows the service's log on the server in a tab until you stop it.",
            IsGeneral = true
        }
    ];

    // The plans of two applications must be told apart in the tabs of the Runs page.
    public static DeployPlan Named(DeployApp app, DeployPlan plan) => plan with { Name = $"{plan.Name} ({app.Name})" };

    // What the packages part installs: the app's own packages, and Caddy when there is a domain to serve.
    private static List<string> PackageNames(ServerSettings server)
    {
        List<string> nameList = [.. server.App.PackageList];
        if (server.HasDomain) nameList.Add("Caddy");
        return nameList;
    }

    private static DeployAction SetupAction(ServerSettings server)
    {
        List<ActionOption> optionList = [];
        List<string> packageNameList = PackageNames(server);
        if (packageNameList.Count > 0)
            optionList.Add(new(SetupScript.PartPackages, $"Install packages ({string.Join(" and ", packageNameList)})", true,
                "Installs what the server needs to run the app: ffmpeg for the audio where the app plays it, and Caddy for HTTPS when a domain is set."));
        optionList.AddRange(
        [
            new(SetupScript.PartSwap, "Make a 1 GB swap file", server.HasLowMemory, "Gives a small server room to build and run in. Ticked for you when the server has under 2000 MB."),
            new(SetupScript.PartService, "Create the secrets file and the service", true, "Makes the folders, the secrets file (kept if it exists, so its secrets do not change) and the systemd service with the port below.")
        ]);
        if (server.HasDomain) optionList.Add(new(SetupScript.PartHttps, "Set up HTTPS (Caddy)", true, "Points Caddy at the service so the domain is served over HTTPS. The router must forward ports 80 and 443, and the DNS must point at the server."));
        optionList.Add(new(ServerSetupPlan.PartDeploy, "Publish the app and start the service", true, "Publishes and uploads the app, creates the database and starts the service."));

        return new(ActionSetup, "dns", optionList, true, input => Named(server.App, ServerSetupPlan.Build(server, input.Ticked, input.AdminEmail)))
        {
            Check = chosen => chosen.Count == 0 ? "Tick at least one step." : null,
            // Only the login server has an owner to name.
            AsksAdminEmail = server.App == DeployApp.Accounts,
            AsksPort = true,
            Description = "Makes a new server ready: packages, the service and its secrets, HTTPS and the first publish. Safe to run again."
        };
    }

    // Only a server without its secrets file needs the administrator email: with the file in place the setup keeps it.
    public static async Task<bool> NeedsAdminEmail(DeployContext context, CancellationToken token) =>
        !await context.TestRemote($"test -f {ShellQuote.Of(context.Server.EnvFile)}", token);

    public bool CanReadStatusQuietly(DeployContext context)
    {
        ServerSettings server = context.Server;
        return server.Address.Length > 0 && server.User.Length > 0 && server.HostKeySha256 is not null && File.Exists(server.KeyFile);
    }

    public async Task<TargetStatus> ReadStatus(DeployContext context, CancellationToken token)
    {
        ServerSettings server = context.Server;
        if (server.Address.Length == 0 || server.User.Length == 0) return new(StatusNoServer, false);

        string where = server.HasDomain ? $"{server.Address} · {server.Domain}" : server.Address;
        if (!await context.TestRemote($"systemctl cat {server.Service} >/dev/null 2>&1", token)) return new(string.Format(StatusNotSetUp, where), false);

        List<string> lineList = [];
        int code = await context.Remote.Run($"systemctl is-active {server.Service}", line => lineList.Add(line.Text), token);
        return code == 0 && lineList.Contains("active") ? new(string.Format(StatusRunning, where), true) : new(string.Format(StatusStopped, where), false);
    }
}
