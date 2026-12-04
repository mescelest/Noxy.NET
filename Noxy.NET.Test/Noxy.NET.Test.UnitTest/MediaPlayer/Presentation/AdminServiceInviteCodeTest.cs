using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AdminServiceInviteCodeTest
{
    private readonly FakeApiClient _api = new();
    private readonly AdminService _service;

    public AdminServiceInviteCodeTest()
    {
        _service = new(_api, new FakeAuthApiClient(TimeProvider.System));
    }

    [Fact]
    public async Task InviteCodeOf_GivesTheCodeOfAnInviteMadeInThisRun()
    {
        ResponseInviteCreated created = await _service.CreateInvite("a@example.com", 60);

        Assert.Equal(_api.InviteCreated.Code, _service.InviteCodeOf(created.ID));
    }

    [Fact]
    public void InviteCodeOf_IsNullForAnInviteTheAppNeverMade()
    {
        Assert.Null(_service.InviteCodeOf(Guid.CreateVersion7()));
    }
}
