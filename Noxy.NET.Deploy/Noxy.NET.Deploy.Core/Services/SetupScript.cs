using System.Text;
using System.Text.RegularExpressions;
using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Services;

// The bash script that sets a server up, in the parts the user ticked. Safe to run again: an existing secrets file is kept, so a secret never changes once something depends on it.
public static partial class SetupScript
{
    public const string PartPackages = "packages";
    public const string PartSwap = "swap";
    public const string PartService = "service";
    public const string PartHttps = "https";

    private const string Packages = """
                                    echo "== Packages"
                                    sudo apt-get update
                                    __PACKAGELINE__

                                    """;

    private const string CaddyInstall = """
                                        echo "== Caddy"
                                        if ! sudo apt-get install -y caddy; then
                                            sudo apt-get install -y debian-keyring debian-archive-keyring apt-transport-https curl gpg
                                            curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' | sudo gpg --dearmor --yes -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
                                            curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' | sudo tee /etc/apt/sources.list.d/caddy-stable.list >/dev/null
                                            sudo apt-get update
                                            sudo apt-get install -y caddy
                                        fi

                                        """;

    private const string Swap = """
                                echo "== Swap"
                                if [ -f /etc/dphys-swapfile ]; then
                                    sudo dphys-swapfile swapoff || true
                                    sudo sed -i 's/^CONF_SWAPSIZE=.*/CONF_SWAPSIZE=1024/' /etc/dphys-swapfile
                                    sudo dphys-swapfile setup
                                    sudo dphys-swapfile swapon
                                else
                                    echo "No dphys-swapfile on this system, skipped."
                                fi

                                """;

    private const string Service = """
                                   echo "== Folders"
                                   sudo mkdir -p __DIRS__
                                   sudo chown -R __USER__: __APP__ __DATA__

                                   echo "== Secrets file"
                                   if [ -f __ENV__ ]; then
                                       echo "__ENV__ exists, kept as it is."
                                   __MISSINGCHECK__
                                   else
                                       sudo tee __ENV__ >/dev/null <<'ENVEOF'
                                   ASPNETCORE_ENVIRONMENT=Production
                                   ASPNETCORE_URLS=http://__LISTEN__:__PORT__
                                   ConnectionStrings__Database=Data Source=__DB__
                                   __STORAGELINE__
                                   __ACCOUNTLINES__
                                   __PROXY__
                                   ENVEOF
                                       sudo chmod 600 __ENV__
                                       __CREATEDNOTE__
                                   fi

                                   echo "== Service"
                                   sudo tee /etc/systemd/system/__SERVICE__.service >/dev/null <<'UNITEOF'
                                   [Unit]
                                   Description=Noxy __NAME__ API
                                   After=network.target

                                   [Service]
                                   WorkingDirectory=__APP__
                                   ExecStart=__APP__/__BINARY__
                                   EnvironmentFile=__ENV__
                                   User=__USER__
                                   Restart=always

                                   [Install]
                                   WantedBy=multi-user.target
                                   UNITEOF
                                   sudo systemctl daemon-reload
                                   sudo systemctl enable __SERVICE__

                                   """;

    private const string Https = """
                                 echo "== HTTPS (Caddy)"
                                 command -v caddy >/dev/null || { echo "Caddy is not installed: tick 'Install packages' as well."; exit 1; }
                                 sudo mkdir -p /etc/caddy/conf.d
                                 sudo tee /etc/caddy/Caddyfile >/dev/null <<'CADDYEOF'
                                 import /etc/caddy/conf.d/*.caddy
                                 CADDYEOF
                                 sudo tee /etc/caddy/conf.d/__SERVICE__.caddy >/dev/null <<'CADDYEOF'
                                 __DOMAIN__ {
                                     request_body {
                                         max_size 200MB
                                     }
                                     reverse_proxy 127.0.0.1:__PORT__
                                 }
                                 CADDYEOF
                                 sudo systemctl reload caddy || sudo systemctl restart caddy

                                 """;

    // The login server holds the accounts itself: what signs its tokens, and who owns it.
    private const string LoginServerLines = """
                                            Authentication__Secret=__SECRET__
                                            __EMAILLINE__
                                            Registration__SetupKey=__SETUPKEY__
                                            """;

    // Every other service only has to know where the login server is, and what the two prove themselves to each other with.
    private const string ServiceLines = """
                                        Accounts__Address=__ACCOUNTSADDRESS__
                                        Accounts__Secret=__SECRET__
                                        """;

    private const string MissingCheck = """
                                            sudo grep -q '^Accounts__Secret=' __ENV__ || echo "It has no Accounts__ lines: add Accounts__Address and Accounts__Secret by hand, or the service does not start."
                                        """;

    // The parts in the order the script runs them. Values go into commands and files on the server, so each is checked here.
    public static string Build(ServerSettings server, IReadOnlySet<string> partSet, string adminEmail, string secret, string setupKey, string loginServer = "")
    {
        bool hasService = partSet.Contains(PartService);
        if (hasService && !UserPattern().IsMatch(server.User)) throw new DeployStepException($"'{server.User}' is not a user name the setup can use.");
        if (hasService && adminEmail.Length > 0 && !EmailPattern().IsMatch(adminEmail)) throw new DeployStepException("The administrator email is not valid.");
        if (partSet.Contains(PartHttps) && !server.HasDomain) throw new DeployStepException("HTTPS needs a domain: set one in Settings.");
        if (server.HasDomain && !DomainPattern().IsMatch(server.Domain)) throw new DeployStepException($"'{server.Domain}' is not a domain the setup can use.");

        StringBuilder script = new("set -e\n");
        if (partSet.Contains(PartPackages))
        {
            script.Append(Packages);
            if (server.HasDomain) script.Append(CaddyInstall);
        }

        if (partSet.Contains(PartSwap)) script.Append(Swap);
        if (hasService) script.Append(Service);
        if (partSet.Contains(PartHttps)) script.Append(Https);

        string dirs = server.App.HasMedia ? $"{server.AppDir} {server.DataDir} {server.DataDir}/media" : $"{server.AppDir} {server.DataDir}";
        string packageLine = server.App.PackageList.Count > 0 ? $"sudo apt-get install -y {string.Join(' ', server.App.PackageList)}" : string.Empty;
        string storageLine = server.App.HasMedia ? $"Storage__RootPath={server.DataDir}/media" : string.Empty;

        string emailLine = adminEmail.Length > 0 ? $"Registration__AdministratorEmailList__0={adminEmail}" : string.Empty;
        string listen = server.HasDomain ? "127.0.0.1" : "0.0.0.0";
        string proxy = server.HasDomain ? "ForwardedHeaders__KnownProxyList__0=127.0.0.1" : string.Empty;

        bool isLoginServer = server.App == DeployApp.Accounts;
        string accountsAddress = loginServer.Length > 0 ? $"{loginServer}/apps/{server.App.Key}" : string.Empty;
        string accountLines = isLoginServer ? LoginServerLines : ServiceLines;
        string createdNote = isLoginServer
            ? "echo \"Created. Setup key: __SETUPKEY__\""
            : $"echo \"Created. On the login server, add the app {server.App.Key} with the Accounts__Secret of {server.EnvFile}.\"";
        if (!isLoginServer && accountsAddress.Length == 0) createdNote += $"\n    echo \"Then fill in Accounts__Address in {server.EnvFile}, ending in /apps/{server.App.Key}.\"";

        return script.ToString()
            .Replace("__ACCOUNTLINES__", accountLines).Replace("__ACCOUNTSADDRESS__", accountsAddress).Replace("__CREATEDNOTE__", createdNote)
            .Replace("__MISSINGCHECK__\n", isLoginServer ? string.Empty : MissingCheck + "\n").Replace("__MISSINGCHECK__\r\n", isLoginServer ? string.Empty : MissingCheck + "\r\n")
            .Replace("__APP__", server.AppDir).Replace("__DATA__", server.DataDir).Replace("__DB__", server.RemoteDb)
            .Replace("__ENV__", server.EnvFile).Replace("__SERVICE__", server.Service).Replace("__DOMAIN__", server.Domain)
            .Replace("__PORT__", server.Port.ToString()).Replace("__USER__", server.User).Replace("__LISTEN__", listen)
            .Replace("__DIRS__", dirs).Replace("__PACKAGELINE__", packageLine).Replace("__STORAGELINE__", storageLine).Replace("__NAME__", server.App.Name).Replace("__BINARY__", server.App.ApiBinary)
            .Replace("__PROXY__", proxy).Replace("__EMAILLINE__", emailLine).Replace("__SECRET__", secret).Replace("__SETUPKEY__", setupKey)
            .Replace("\r\n", "\n");
    }

    [GeneratedRegex("^[a-z_][a-z0-9_-]*$")]
    private static partial Regex UserPattern();

    [GeneratedRegex(@"^[^\s@']+@[^\s@']+$")]
    private static partial Regex EmailPattern();

    [GeneratedRegex("^[a-z0-9]([a-z0-9.-]*[a-z0-9])?$")]
    private static partial Regex DomainPattern();
}
