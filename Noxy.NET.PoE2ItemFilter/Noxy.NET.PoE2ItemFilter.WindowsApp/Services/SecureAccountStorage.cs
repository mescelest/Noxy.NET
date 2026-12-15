using System.Text.Json;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.WindowsApp.Services;

// In the system's secure store: it holds the refresh token.
public class SecureAccountStorage : IAccountStorage
{
    public async Task<AccountData?> Read()
    {
        try
        {
            string? text = await SecureStorage.Default.GetAsync(AppConstants.AccountKey).ConfigureAwait(false);

            return text is null ? null : JsonSerializer.Deserialize<AccountData>(text);
        }
        catch (Exception)
        {
            // The secure store can be unreadable (for example after the OS key changed): the user signs in again.
            SecureStorage.Default.Remove(AppConstants.AccountKey);
            return null;
        }
    }

    public async Task Write(AccountData data)
    {
        await SecureStorage.Default.SetAsync(AppConstants.AccountKey, JsonSerializer.Serialize(data)).ConfigureAwait(false);
    }
}
