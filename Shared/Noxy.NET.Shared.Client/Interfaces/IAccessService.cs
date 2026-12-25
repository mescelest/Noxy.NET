namespace Noxy.NET.Shared.Client;

/// <summary>What the signed-in person may do in this app, as the login server has it.</summary>
public interface IAccessService
{
    /// <summary>Null before it has been asked, and while nobody is signed in.</summary>
    ResponseAccess? Current { get; }

    event Action? Changed;

    /// <summary>Asks again. When it cannot be asked, what was known stays.</summary>
    Task Refresh();

    Task Request();

    Task Redeem(string code);

    /// <summary>Asks now, and throws when that cannot be done.</summary>
    Task<ResponseAccess> Get();

    Task<ResponseInviteOptions> GetInviteOptions();

    Task<List<ResponseInvite>> GetInviteList();

    Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes);

    Task RevokeInvite(Guid id);
}
