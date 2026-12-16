using System.Net;
using System.Text.Json;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

// The admin calls of ApiClient: the route, the method and the body each one sends.
public class AdminApiClientTest
{
    private static readonly Guid ID = Guid.CreateVersion7();

    private readonly FakeHttpMessageHandler _handler = new();
    private readonly ApiClient _client;

    public AdminApiClientTest()
    {
        _client = new(new(_handler), new FakeSessionService(), new FakeServerAddressStorage());
    }

    private FakeHttpMessageHandler.RecordedRequest Single()
    {
        return Assert.Single(_handler.RequestList);
    }

    private void Answer(string json)
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, json);
    }

    private void AnswerNoContent()
    {
        _handler.Respond = _ => new(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task GetMyRights_ReadsTheRights()
    {
        Answer("{\"rights\":3,\"isAdministrator\":false,\"email\":\"a@example.com\",\"roleName\":\"Helper\"}");

        ResponseMyRights rights = await _client.GetMyRights();

        Assert.Equal("https://server.example/Admin/Rights/Mine", Single().Uri?.ToString());
        Assert.Equal(3, rights.Rights);
        Assert.Equal("Helper", rights.RoleName);
    }

    [Fact]
    public async Task CreateInvite_PostsTheEmailAndExpiry()
    {
        Answer($"{{\"id\":\"{ID}\",\"code\":\"abc\",\"timeExpires\":\"2026-12-05T00:00:00Z\"}}");

        ResponseInviteCreated created = await _client.CreateInvite("a@example.com", 60);

        FakeHttpMessageHandler.RecordedRequest request = Single();
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://server.example/Admin/Invites", request.Uri?.ToString());
        JsonElement body = JsonDocument.Parse(request.Body!).RootElement;
        Assert.Equal("a@example.com", body.GetProperty("email").GetString());
        Assert.Equal(60, body.GetProperty("expiryMinutes").GetInt32());
        Assert.Equal("abc", created.Code);
    }

    [Fact]
    public async Task GetInviteOptions_And_GetInviteList_UseTheirRoutes()
    {
        Answer("{\"expiryMinutesList\":[10,60],\"defaultMinutes\":60}");
        await _client.GetInviteOptions();
        Answer("[]");
        await _client.GetInviteList();

        Assert.Equal(["https://server.example/Admin/Invites/Options", "https://server.example/Admin/Invites"], _handler.RequestList.Select(x => x.Uri?.ToString()));
    }

    [Fact]
    public async Task RevokeInvite_PostsToRevoke()
    {
        AnswerNoContent();

        await _client.RevokeInvite(ID);

        Assert.Equal(HttpMethod.Post, Single().Method);
        Assert.Equal($"https://server.example/Admin/Invites/{ID}/Revoke", Single().Uri?.ToString());
    }

    [Fact]
    public async Task SetUserRole_PutsTheRoleID_OrNull()
    {
        AnswerNoContent();

        await _client.SetUserRole(ID, null);

        Assert.Equal(HttpMethod.Put, Single().Method);
        Assert.Equal($"https://server.example/Admin/Users/{ID}/Role", Single().Uri?.ToString());
        Assert.Equal(JsonValueKind.Null, JsonDocument.Parse(Single().Body!).RootElement.GetProperty("roleID").ValueKind);
    }

    [Theory]
    [InlineData("SoftRemove")]
    [InlineData("Restore")]
    [InlineData("HardRemove")]
    public async Task RemovalCalls_PostToTheirRoute(string segment)
    {
        AnswerNoContent();

        Task call = segment switch
        {
            "SoftRemove" => _client.SoftRemoveUser(ID),
            "Restore" => _client.RestoreUser(ID),
            "HardRemove" => _client.HardRemoveUser(ID),
            _ => throw new ArgumentOutOfRangeException(nameof(segment))
        };
        await call;

        Assert.Equal(HttpMethod.Post, Single().Method);
        Assert.Equal($"https://server.example/Admin/Users/{ID}/{segment}", Single().Uri?.ToString());
    }

    [Fact]
    public async Task RoleCalls_UseTheirRoutesAndSendTheRightsAsANumber()
    {
        Answer($"{{\"id\":\"{ID}\",\"name\":\"Helper\",\"rights\":5,\"userCount\":0}}");
        await _client.CreateRole("Helper", RightEnum.ManageInvites | RightEnum.ManageRoles);
        await _client.UpdateRole(ID, "Helper", RightEnum.ManageInvites);
        AnswerNoContent();
        await _client.DeleteRole(ID);

        Assert.Equal(HttpMethod.Post, _handler.RequestList[0].Method);
        Assert.Equal(5, JsonDocument.Parse(_handler.RequestList[0].Body!).RootElement.GetProperty("rights").GetInt32());
        Assert.Equal(HttpMethod.Put, _handler.RequestList[1].Method);
        Assert.Equal($"https://server.example/Admin/Roles/{ID}", _handler.RequestList[1].Uri?.ToString());
        Assert.Equal(HttpMethod.Delete, _handler.RequestList[2].Method);
    }

    [Fact]
    public async Task DefaultRole_IsReadAndPut()
    {
        Answer($"{{\"roleID\":\"{ID}\"}}");
        Guid? roleID = await _client.GetDefaultRole();
        AnswerNoContent();
        await _client.SetDefaultRole(null);

        Assert.Equal(ID, roleID);
        Assert.Equal("https://server.example/Admin/Registration/DefaultRole", _handler.RequestList[0].Uri?.ToString());
        Assert.Equal(HttpMethod.Put, _handler.RequestList[1].Method);
    }

    [Fact]
    public async Task SetRegistrationMode_PutsTheModeAsText()
    {
        AnswerNoContent();

        await _client.SetRegistrationMode(RegistrationModeEnum.InviteOnly);

        Assert.Equal(HttpMethod.Put, Single().Method);
        Assert.Equal("https://server.example/Admin/Registration/Mode", Single().Uri?.ToString());
        Assert.Equal("InviteOnly", JsonDocument.Parse(Single().Body!).RootElement.GetProperty("mode").GetString());
    }

    [Fact]
    public async Task AForbiddenAnswer_ThrowsItsMessage()
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Problem(HttpStatusCode.Forbidden, "You cannot do that.");

        ApiException exception = await Assert.ThrowsAsync<ApiException>(() => _client.GetUserList());

        Assert.Equal("You cannot do that.", exception.Title);
    }
}
