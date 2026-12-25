namespace Noxy.NET.Shared.Client;

// Sends no bearer token. A response that is not a success throws ApiException with the server's status and title.
public interface IAuthApiClient
{
    // The invite code is needed in Invite-only mode, and the setup key when an owner signs up with a password.
    Task<ResponseAuthentication> SignUp(string email, string password, string? inviteCode = null, string? setupKey = null);

    Task<ResponseAuthentication> SignIn(string email, string password);

    // The invite code is needed when the sign-in would create an account in Invite-only mode.
    Task<ResponseAuthentication> SignInGoogle(string idToken, string? inviteCode = null);

    Task<ResponseAuthentication> Refresh(string refreshToken);

    // Where sign-in happens for the server in use: the address its status names, or its own when it holds its accounts itself.
    Task<string> GetAccountsAddress();

    // Who may sign up (GET /Auth/RegistrationMode). Needs no sign-in.
    Task<RegistrationModeEnum> GetRegistrationMode();

    // Whether the app's own server answers at the address (GET /Auth/Status), which is given normalised and is not the one in use. Any failure, timeout or other kind of server is false; never throws.
    Task<bool> Probe(string address, CancellationToken cancellationToken = default);
}
