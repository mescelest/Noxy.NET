namespace Noxy.NET.Shared.Client;

public class SessionStorage(ISecretStore store, ClientKeys keys) : ISessionStorage
{
    public async Task<string?> GetRefreshToken()
    {
        try
        {
            return await store.Get(keys.RefreshToken);
        }
        catch (Exception)
        {
            // The secure store can be unreadable (for example after the OS key changed): the user signs in again.
            store.Remove(keys.RefreshToken);
            return null;
        }
    }

    public async Task SetRefreshToken(string token)
    {
        await store.Set(keys.RefreshToken, token);
    }

    public Task ClearRefreshToken()
    {
        store.Remove(keys.RefreshToken);
        return Task.CompletedTask;
    }

    public async Task<SignInMethodEnum?> GetSignInMethod()
    {
        try
        {
            string? text = await store.Get(keys.SignInMethod);

            return Enum.TryParse(text, out SignInMethodEnum method) && Enum.IsDefined(method) ? method : null;
        }
        catch (Exception)
        {
            // Only a note for the settings page: when it cannot be read it is not shown.
            store.Remove(keys.SignInMethod);
            return null;
        }
    }

    public async Task SetSignInMethod(SignInMethodEnum method)
    {
        await store.Set(keys.SignInMethod, method.ToString());
    }

    public Task ClearSignInMethod()
    {
        store.Remove(keys.SignInMethod);
        return Task.CompletedTask;
    }
}
