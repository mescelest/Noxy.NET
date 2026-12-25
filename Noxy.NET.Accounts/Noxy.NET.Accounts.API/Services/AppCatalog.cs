namespace Noxy.NET.Accounts.API.Services;

/// <summary>The apps this server knows: those in the settings, and itself.</summary>
public class AppCatalog(IOptions<ConfigApps> configApps)
{
    private ConfigApp Accounts { get; } = new() { Key = ConfigApps.AccountsKey, Name = "Noxy Accounts" };

    public IEnumerable<ConfigApp> All => configApps.Value.List.Prepend(Accounts);

    public ConfigApp? Find(string key)
    {
        return All.FirstOrDefault(x => x.Key == key);
    }
}
