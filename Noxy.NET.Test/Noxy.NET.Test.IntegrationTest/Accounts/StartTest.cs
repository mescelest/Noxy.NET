using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Noxy.NET.Test.Accounts;

public class StartTest
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Status_NamesTheLoginServer()
    {
        using AccountsApiFactory factory = new();

        ResponseServerStatus? status = await factory.CreateClient().GetFromJsonAsync<ResponseServerStatus>("/apps/mediaplayer/Auth/Status", Token);

        Assert.Equal("Noxy.NET.Accounts", status!.Name);
    }

    [Theory]
    [InlineData("/apps/nothing/Auth/Status")]
    [InlineData("/Auth/Status")]
    public async Task OtherRoutes_AreNotThere(string route)
    {
        using AccountsApiFactory factory = new();

        using HttpResponseMessage response = await factory.CreateClient().GetAsync(route, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task EachApp_HasItsBuiltInRolesAndIsClosed()
    {
        string database = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.sqlite");
        Dictionary<string, string?> shared = new() { ["ConnectionStrings:Database"] = $"Data Source={database}" };
        using (AccountsApiFactory first = new(shared)) first.CreateClient();
        using AccountsApiFactory factory = new(shared);
        factory.CreateClient();

        var apps = await factory.Query(x => x.App.ToListAsync(Token));
        var roles = await factory.Query(x => x.Role.ToListAsync(Token));

        Assert.Equal(["accounts", "idlegame", "mediaplayer"], apps.Select(x => x.Key).Order());
        Assert.Equal(6, roles.Count);
        foreach (var app in apps)
        {
            Assert.Equal(RegistrationModeEnum.Closed, app.RegistrationMode);
            var own = roles.Where(x => x.AppKey == app.Key).OrderBy(x => x.Rights).ToList();
            Assert.Equal(["User", "Administrator"], own.Select(x => x.Name));
            Assert.Equal([AppRightEnum.None, AppRightEnum.All], own.Select(x => x.Rights));
            Assert.Equal(own[0].ID, app.DefaultRoleID);
        }
    }

    [Theory]
    [InlineData("Apps:0:Key", "accounts")]
    [InlineData("Apps:0:Key", "idlegame")]
    [InlineData("Apps:0:Key", "Bad Key")]
    [InlineData("Apps:0:Secret", "too-short")]
    [InlineData("Apps:0:Address", "not-a-url")]
    public void Start_WithABadApp_Fails(string setting, string value)
    {
        using AccountsApiFactory factory = new(new() { [setting] = value });

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("Apps", exception.Message);
    }
}
