namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The account on the server. Every call throws RemoteException when it could not be done.
public interface IAccountSession
{
    Task SignUp(string address, string email, string password, string? inviteCode);

    Task SignIn(string address, string email, string password);

    // False when the user closed the Google sign-in: nothing was signed in.
    Task<bool> SignInWithGoogle(string address, string? inviteCode);

    Task SignOut();

    // What the account may do with this server. One may be signed in and still have no access.
    Task<ResponseAccess> GetAccess();

    Task RequestAccess();

    Task RedeemCode(string code);

    // Null when the account may not invite others.
    Task<IReadOnlyList<ResponseInvite>?> GetInviteList();

    Task<ResponseInviteOptions> GetInviteOptions();

    Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes);

    Task RevokeInvite(Guid id);
}
