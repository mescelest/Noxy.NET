using System.Text.Json.Serialization;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Models;

// The server an API runs on, as one application sees it. The folders follow from the service name, as the deploy script made them.
public record ServerSettings(string Address, string User, string Runtime, int MemoryMb, string Domain, string Service, int Port)
{
    public static readonly ServerSettings Default = new("", "", "", 0, "", "mediaplayer", 5000);

    // The server as an application starts out: no machine yet, and the application's own service and port.
    public static ServerSettings DefaultFor(DeployApp app) => new("", "", "", 0, "", app.DefaultService, app.DefaultPort);

    // The private key on this PC that logs in as the user. Empty until one is chosen: then the password is asked.
    public string KeyFile { get; init; } = string.Empty;

    // The fingerprint of the host key the user trusted for this address; null until they have.
    public string? HostKeySha256 { get; init; }

    // The name ends up in commands and paths on the server.
    public string Service { get; init; } = ServiceName.Validate(Service);

    // The application the folders and the database belong to.
    [JsonIgnore]
    public DeployApp App { get; init; } = DeployApp.MediaPlayer;

    public string Target => $"{User}@{Address}";
    public string AppDir => $"/opt/{Service}";
    public string DataDir => $"/var/lib/{Service}";
    public string EnvFile => $"/etc/{Service}.env";
    public string RemoteDb => $"{DataDir}/{App.DatabaseFile}";
    public bool HasDomain => Domain.Length > 0;
    public bool HasLowMemory => MemoryMb > 0 && MemoryMb < ServerFacts.LowMemoryMb;
}
