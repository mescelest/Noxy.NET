namespace Noxy.NET.Test.IdleGame;

public sealed class FakeSession : ISessionService
{
    public bool IsSignedIn => HasSession;
    public bool HasSession { get; private set; } = true;

    public event Action? Changed;

    public void Restore()
    {
        HasSession = true;
        Changed?.Invoke();
    }

    public Task SignOut()
    {
        HasSession = false;
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task SignUp(string email, string password, string? inviteCode = null, string? setupKey = null) => Task.CompletedTask;
    public Task SignIn(string email, string password) => Task.CompletedTask;
    public Task<bool> SignInWithGoogle(string? inviteCode = null, CancellationToken cancellationToken = default) => Task.FromResult(true);
    public void DiscardGoogleSignIn() { }
    public Task<RestoreResultEnum> TryRestore() => Task.FromResult(RestoreResultEnum.SignedIn);
    public Task<SignInMethodEnum?> GetSignInMethod() => Task.FromResult<SignInMethodEnum?>(null);
    public Task<string?> GetAccessToken() => Task.FromResult<string?>(null);
    public Task<bool> Refresh() => Task.FromResult(HasSession);
}
