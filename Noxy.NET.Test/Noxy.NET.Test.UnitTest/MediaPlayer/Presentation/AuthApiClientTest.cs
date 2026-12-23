using System.Net;
using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AuthApiClientTest
{
    private const string Tokens = "{\"accessToken\":\"access\",\"refreshToken\":\"refresh\"}";

    private readonly FakeHttpMessageHandler _handler = new();
    private readonly FakeServerAddressStorage _address = new();
    private readonly AuthApiClient _client;

    public AuthApiClientTest()
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, Tokens);
        _client = new(new(_handler), _address, new("Test", ServerIdentity.Name));
    }

    private FakeHttpMessageHandler.RecordedRequest Single()
    {
        return Assert.Single(_handler.RequestList);
    }

    private static JsonElement Body(FakeHttpMessageHandler.RecordedRequest request)
    {
        return JsonDocument.Parse(request.Body ?? throw new InvalidOperationException("The request has no body.")).RootElement;
    }

    [Fact]
    public async Task SignUp_PostsTheEmailAndPasswordToTheSavedAddress_WithNoAuthorization_AndReturnsTheTokens()
    {
        ResponseAuthentication tokens = await _client.SignUp("a@example.com", "a-long-enough-password");

        FakeHttpMessageHandler.RecordedRequest request = Single();
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://server.example/Auth/SignUp", request.Uri?.ToString());
        Assert.Null(request.Authorization);
        Assert.Equal("a@example.com", Body(request).GetProperty("email").GetString());
        Assert.Equal("a-long-enough-password", Body(request).GetProperty("password").GetString());
        Assert.Equal("access", tokens.AccessToken);
        Assert.Equal("refresh", tokens.RefreshToken);
    }

    [Fact]
    public async Task SignUp_SendsTheInviteCodeAndSetupKey_WhenGiven()
    {
        await _client.SignUp("a@example.com", "a-long-enough-password", "the-code", "the-key");

        JsonElement body = Body(Single());
        Assert.Equal("the-code", body.GetProperty("inviteCode").GetString());
        Assert.Equal("the-key", body.GetProperty("setupKey").GetString());
    }

    [Fact]
    public async Task SignUp_SendsNoInviteCodeOrSetupKey_WhenNoneIsGiven()
    {
        await _client.SignUp("a@example.com", "a-long-enough-password");

        JsonElement body = Body(Single());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("inviteCode").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("setupKey").ValueKind);
    }

    [Fact]
    public async Task SignInGoogle_SendsTheInviteCode_WhenGiven()
    {
        await _client.SignInGoogle("id-token", "the-code");

        Assert.Equal("the-code", Body(Single()).GetProperty("inviteCode").GetString());
    }

    [Fact]
    public async Task SignIn_PostsToSignIn()
    {
        await _client.SignIn("a@example.com", "pw");

        Assert.Equal("https://server.example/Auth/SignIn", Single().Uri?.ToString());
        Assert.Equal("pw", Body(Single()).GetProperty("password").GetString());
    }

    [Fact]
    public async Task SignInGoogle_PostsTheIdTokenToGoogle()
    {
        await _client.SignInGoogle("the-id-token");

        Assert.Equal("https://server.example/Auth/Google", Single().Uri?.ToString());
        Assert.Equal("the-id-token", Body(Single()).GetProperty("idToken").GetString());
    }

    [Fact]
    public async Task Refresh_PostsTheRefreshTokenToRefresh()
    {
        await _client.Refresh("old-refresh");

        Assert.Equal("https://server.example/Auth/Refresh", Single().Uri?.ToString());
        Assert.Equal("old-refresh", Body(Single()).GetProperty("refreshToken").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "Invalid credentials.")]
    [InlineData(HttpStatusCode.Conflict, "The email is already in use.")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Google login is not configured.")]
    public async Task AProblemResponse_ThrowsApiExceptionWithItsStatusAndTitle(HttpStatusCode status, string title)
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Problem(status, title);

        ApiException exception = await Assert.ThrowsAsync<ApiException>(() => _client.SignIn("a@example.com", "pw"));

        Assert.Equal(status, exception.Status);
        Assert.Equal(title, exception.Title);
    }

    [Fact]
    public async Task WithNoSavedAddress_ThrowsServerAddressMissing_AndSendsNothing()
    {
        _address.Address = null;

        await Assert.ThrowsAsync<ServerAddressMissingException>(() => _client.SignIn("a@example.com", "pw"));

        Assert.Empty(_handler.RequestList);
    }

    [Fact]
    public async Task ANewAddress_AppliesToTheNextCall()
    {
        await _client.Refresh("r");
        await _address.SetAddress("http://other.example:8080/");
        await _client.Refresh("r");

        Assert.Equal(["https://server.example/Auth/Refresh", "http://other.example:8080/Auth/Refresh"], _handler.RequestList.Select(x => x.Uri?.ToString()));
    }

    [Fact]
    public async Task ANetworkFailure_PropagatesAsHttpRequestException()
    {
        _handler.Failure = new HttpRequestException("The network is down.");

        await Assert.ThrowsAsync<HttpRequestException>(() => _client.Refresh("r"));
    }

    [Fact]
    public async Task ASuccessBodyThatIsNotTokens_ThrowsApiException_WithoutEchoingTheBody()
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, "null");

        ApiException exception = await Assert.ThrowsAsync<ApiException>(() => _client.Refresh("secret-refresh-token"));

        Assert.DoesNotContain("secret-refresh-token", exception.Message);
    }

    [Theory]
    [InlineData("Closed", RegistrationModeEnum.Closed)]
    [InlineData("InviteOnly", RegistrationModeEnum.InviteOnly)]
    [InlineData("Open", RegistrationModeEnum.Open)]
    public async Task GetRegistrationMode_ReadsTheModeAnonymously(string json, RegistrationModeEnum expected)
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, $"{{\"mode\":\"{json}\"}}");

        RegistrationModeEnum mode = await _client.GetRegistrationMode();

        FakeHttpMessageHandler.RecordedRequest request = Single();
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://server.example/Auth/RegistrationMode", request.Uri?.ToString());
        Assert.Null(request.Authorization);
        Assert.Equal(expected, mode);
    }

    [Fact]
    public async Task Probe_OfAnotherAppsServer_IsFalse()
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, "{\"name\":\"Noxy.NET.IdleGame\"}");

        Assert.False(await _client.Probe("https://other.example", Token));
    }

    [Fact]
    public async Task Probe_ServerAnswersItsIdentity_ReturnsTrue()
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, "{\"name\":\"Noxy.NET.MediaPlayer\"}");

        Assert.True(await _client.Probe("https://other.example", Token));
    }

    [Fact]
    public async Task Probe_RequestsTheGivenAddress_NotTheStoredOne()
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, "{\"name\":\"Noxy.NET.MediaPlayer\"}");

        await _client.Probe("https://other.example", Token);

        FakeHttpMessageHandler.RecordedRequest request = Single();
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://other.example/Auth/Status", request.Uri?.ToString());
        Assert.Null(request.Authorization);
        Assert.Equal("https://server.example", _address.Address);
    }

    [Theory]
    [InlineData("{\"name\":\"Something else\"}")]
    [InlineData("{}")]
    [InlineData("<html>a web server</html>")]
    [InlineData("null")]
    public async Task Probe_AnythingButTheIdentity_ReturnsFalse(string body)
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Json(HttpStatusCode.OK, body);

        Assert.False(await _client.Probe("https://other.example", Token));
    }

    [Fact]
    public async Task Probe_NotASuccess_ReturnsFalse()
    {
        _handler.Respond = _ => FakeHttpMessageHandler.Problem(HttpStatusCode.NotFound, "Not found");

        Assert.False(await _client.Probe("https://other.example", Token));
    }

    [Fact]
    public async Task Probe_ConnectionFails_ReturnsFalse()
    {
        _handler.Failure = new HttpRequestException("down");

        Assert.False(await _client.Probe("https://other.example", Token));
    }

    [Fact]
    public async Task Probe_TokenAlreadyCancelled_ReturnsFalseWithoutThrowing()
    {
        using CancellationTokenSource source = new();
        await source.CancelAsync();

        Assert.False(await _client.Probe("https://other.example", source.Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
