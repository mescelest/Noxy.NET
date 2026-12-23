using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.IdleGame.API.Services;
using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.Test.IdleGame;

public class GameEndpointTest : IDisposable
{
    private readonly GameApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<GameView> Read(HttpClient client) => (await client.GetFromJsonAsync<GameView>("/game", Token))!;

    private static Task<HttpResponseMessage> Upgrade(HttpClient client, Guid buildingID) => client.PostAsync($"/game/buildings/{buildingID}/upgrade", null, Token);

    private static Task<HttpResponseMessage> Assign(HttpClient client, Guid workerID, Guid buildingID) => client.PostAsJsonAsync($"/game/workers/{workerID}/assign", new RequestWorkerAssign(buildingID), Token);

    private static async Task<string?> Code(HttpResponseMessage response)
    {
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));

        return document.RootElement.TryGetProperty("code", out JsonElement code) ? code.GetString() : null;
    }

    [Fact]
    public async Task SignedOut_Is401()
    {
        using HttpClient client = _factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/game", Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NewPlayer_HasMainAtLevel0AndOneWorker()
    {
        using HttpClient client = await _factory.SignUp();

        GameView game = await Read(client);
        BuildingView building = Assert.Single(game.BuildingList);
        WorkerView worker = Assert.Single(game.WorkerList);

        Assert.Equal((0, true, 0), (building.Level, building.CanUpgrade, building.WorkerSlotCount));
        Assert.Null(building.Cycle);
        Assert.Null(worker.BuildingID);
        Assert.Equal(0, game.Gold);
        Assert.Equal(building.ID, (await Read(client)).BuildingList.Single().ID);
    }

    [Fact]
    public async Task Tutorial_UpgradeAssignWait_GivesGold()
    {
        using HttpClient client = await _factory.SignUp();
        GameView game = await Read(client);
        Guid buildingID = game.BuildingList.Single().ID;

        using HttpResponseMessage upgraded = await Upgrade(client, buildingID);
        using HttpResponseMessage assigned = await Assign(client, game.WorkerList.Single().ID, buildingID);
        _factory.Clock.Advance(TimeSpan.FromSeconds(65));
        GameView after = await Read(client);

        Assert.Equal(HttpStatusCode.OK, upgraded.StatusCode);
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
        Assert.Equal(12, after.Gold);
        Assert.Equal(new CycleView(10, 5, 1), after.BuildingList.Single().Cycle);
        Assert.Equal(new CycleView(10, 5, 1), after.WorkerList.Single().Cycle);
    }

    [Fact]
    public async Task Refused_IsConflictWithCode()
    {
        using HttpClient client = await _factory.SignUp();
        GameView game = await Read(client);

        using HttpResponseMessage response = await Assign(client, game.WorkerList.Single().ID, game.BuildingList.Single().ID);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("NoSuchSlot", await Code(response));
    }

    [Fact]
    public async Task UpgradeSentTwiceAtOnce_OneSucceeds_OneIsRefused()
    {
        using HttpClient client = await _factory.SignUp();
        Guid buildingID = (await Read(client)).BuildingList.Single().ID;

        HttpResponseMessage[] responseList = await Task.WhenAll(Upgrade(client, buildingID), Upgrade(client, buildingID));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responseList.Select(x => x.StatusCode).Order());
        Assert.Equal(1, (await Read(client)).BuildingList.Single().Level);
        foreach (HttpResponseMessage response in responseList) response.Dispose();
    }

    // Both load the game before either saves, which two requests sent together only sometimes do.
    [Fact]
    public async Task TwoChangesThatOverlap_AreNotBothSaved()
    {
        GameService service = _factory.Services.GetRequiredService<GameService>();
        GameRules rules = _factory.Services.GetRequiredService<GameRules>();
        Guid userID = Guid.NewGuid();
        Guid buildingID = (await service.Execute(userID, null, Token)).Game.BuildingList.Single().ID;
        using Barrier barrier = new(2);

        Task<Exception?> Change()
        {
            bool isFirst = true;

            return Task.Run(async () => await Record.ExceptionAsync(() => service.Execute(userID, (game, now) =>
            {
                rules.Upgrade(game, buildingID, now);
                if (!isFirst) return;

                isFirst = false;
                Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(10), Token));
            }, Token)), Token);
        }

        Exception?[] resultList = await Task.WhenAll(Change(), Change());

        Assert.Single(resultList, x => x is null);
        Assert.IsType<GameRefusedException>(Assert.Single(resultList, x => x is not null));
    }

    [Fact]
    public async Task FirstReads_AtOnce_MakeOneGame()
    {
        using HttpClient client = await _factory.SignUp();

        GameView[] gameList = await Task.WhenAll(Read(client), Read(client), Read(client));

        Assert.Single(gameList.Select(x => x.BuildingList.Single().ID).Distinct());
    }

    [Fact]
    public async Task OtherPlayersWorker_Is404()
    {
        using HttpClient first = await _factory.SignUp();
        using HttpClient second = await _factory.SignUp("other@example.com");
        GameView theirs = await Read(first);
        GameView mine = await Read(second);
        using HttpResponseMessage upgraded = await Upgrade(second, mine.BuildingList.Single().ID);

        using HttpResponseMessage response = await Assign(second, theirs.WorkerList.Single().ID, mine.BuildingList.Single().ID);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
