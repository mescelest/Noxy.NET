using Noxy.NET.Shared.Accounts;
using Noxy.NET.Shared.Client;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeAccessService : IAccessService
{
    public ResponseAccess? Current { get; set; }

    public event Action? Changed;

    public ResponseInviteCreated InviteCreated { get; set; } = new() { ID = Guid.CreateVersion7(), Code = "the-code", TimeExpires = DateTime.UtcNow.AddDays(1) };

    public Task Refresh()
    {
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public Task Request() => Task.CompletedTask;

    public Task Redeem(string code) => Task.CompletedTask;

    public Task<ResponseAccess> Get() => Task.FromResult(Current ?? new ResponseAccess { Email = "me@example.com", HasAccess = true });

    public Task<ResponseInviteOptions> GetInviteOptions() => Task.FromResult(new ResponseInviteOptions { ExpiryMinutesList = [10, 60, 1440], DefaultMinutes = 1440 });

    public Task<List<ResponseInvite>> GetInviteList() => Task.FromResult(new List<ResponseInvite>());

    public Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes) => Task.FromResult(InviteCreated);

    public Task RevokeInvite(Guid id) => Task.CompletedTask;
}
