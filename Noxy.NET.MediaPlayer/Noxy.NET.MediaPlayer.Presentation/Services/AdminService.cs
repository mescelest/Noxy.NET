using System.Collections.Concurrent;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class AdminService(IAccessService serviceAccess) : IAdminService
{
    // The codes of the invites made since the app started. Only in memory: the server keeps a hash, and nothing is written to disk.
    private readonly ConcurrentDictionary<Guid, string> _inviteCodeMap = new();

    public Task<ResponseAccess> GetAccess()
    {
        return serviceAccess.Get();
    }

    public Task<ResponseInviteOptions> GetInviteOptions()
    {
        return serviceAccess.GetInviteOptions();
    }

    public Task<List<ResponseInvite>> GetInviteList()
    {
        return serviceAccess.GetInviteList();
    }

    public async Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes)
    {
        ResponseInviteCreated created = await serviceAccess.CreateInvite(email, expiryMinutes);
        if (!created.IsGranted) _inviteCodeMap[created.ID] = created.Code;

        return created;
    }

    public string? InviteCodeOf(Guid id)
    {
        return _inviteCodeMap.GetValueOrDefault(id);
    }

    public Task RevokeInvite(Guid id)
    {
        return serviceAccess.RevokeInvite(id);
    }
}
