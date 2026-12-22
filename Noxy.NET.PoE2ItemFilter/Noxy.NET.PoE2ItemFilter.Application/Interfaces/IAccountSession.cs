namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The account on the server. Every call throws RemoteException when it could not be done.
public interface IAccountSession
{
    Task SignUp(string address, string email, string password, string? inviteCode, string? setupKey);

    Task SignIn(string address, string email, string password);

    // False when the user closed the Google sign-in: nothing was signed in.
    Task<bool> SignInWithGoogle(string address, string? inviteCode);

    Task SignOut();

    // Null when the account is not the server's owner: only the owner sees invites.
    Task<IReadOnlyList<ResponseInvite>?> GetInviteList();

    Task<ResponseInviteOptions> GetInviteOptions();

    Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes);

    Task RevokeInvite(Guid id);

    Task<RegistrationModeEnum> GetRegistrationMode();

    Task SetRegistrationMode(RegistrationModeEnum mode);
}
