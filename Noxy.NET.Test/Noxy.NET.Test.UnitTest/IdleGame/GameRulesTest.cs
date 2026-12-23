using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.Test.IdleGame;

public class GameRulesTest
{
    private static readonly DateTime Start = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private readonly GameRules _rules = new(new(10, 1, 10, 2));

    private static GameBuilding MainBuilding(Game game) => game.BuildingList.Single();

    private static GameWorker Worker(Game game) => game.WorkerList.Single();

    private Game Upgraded()
    {
        Game game = _rules.Create(Guid.NewGuid());
        _rules.Upgrade(game, MainBuilding(game).ID, Start);

        return game;
    }

    private Game Staffed()
    {
        Game game = Upgraded();
        _rules.Assign(game, Worker(game).ID, MainBuilding(game).ID, Start);

        return game;
    }

    private static void AssertRefused(GameRefusalEnum refusal, Action action)
    {
        Assert.Equal(refusal, Assert.Throws<GameRefusedException>(action).Refusal);
    }

    [Fact]
    public void NewGame_HasMainAtLevel0_OneIdleWorker_NoGold()
    {
        Game game = _rules.Create(Guid.NewGuid());

        Assert.Equal((0, 0, 0), (MainBuilding(game).X, MainBuilding(game).Y, MainBuilding(game).Level));
        Assert.Null(MainBuilding(game).CycleStarted);
        Assert.Null(Worker(game).BuildingID);
        Assert.Equal(0, game.Gold);
    }

    [Fact]
    public void Level0_AfterAnHour_NoGold()
    {
        Game game = _rules.Create(Guid.NewGuid());

        _rules.Settle(game, Start.AddHours(1));

        Assert.Equal(0, game.Gold);
    }

    [Fact]
    public void Upgrade_ThenSixtySeconds_Gives6()
    {
        Game game = Upgraded();

        _rules.Settle(game, Start.AddSeconds(60));

        Assert.Equal(6, game.Gold);
    }

    [Fact]
    public void WorkerAssigned_ThenSixtySeconds_Gives18()
    {
        Game game = Staffed();

        _rules.Settle(game, Start.AddSeconds(60));

        Assert.Equal(18, game.Gold);
    }

    [Fact]
    public void SettlingEverySecondForAMinute_EqualsSettlingOnce()
    {
        Game game = Staffed();

        for (int second = 1; second <= 60; second++) _rules.Settle(game, Start.AddSeconds(second));

        Assert.Equal(18, game.Gold);
    }

    [Fact]
    public void ClockWentBack_ChangesNothing()
    {
        Game game = Staffed();

        _rules.Settle(game, Start.AddHours(-1));

        Assert.Equal(0, game.Gold);
        Assert.Equal(Start, MainBuilding(game).CycleStarted);
        Assert.Equal(Start, Worker(game).CycleStarted);
    }

    [Fact]
    public void ThousandYears_WithHugeCycleGold_StopsAtMaxValue()
    {
        GameRules rules = new(new(10, long.MaxValue, 10, long.MaxValue));
        Game game = rules.Create(Guid.NewGuid());
        rules.Upgrade(game, MainBuilding(game).ID, Start);
        rules.Assign(game, Worker(game).ID, MainBuilding(game).ID, Start);

        rules.Settle(game, Start.AddYears(1000));

        Assert.Equal(long.MaxValue, game.Gold);
    }

    [Fact]
    public void UpgradeTwice_Refused_MaximumReached()
    {
        Game game = Upgraded();

        AssertRefused(GameRefusalEnum.MaximumReached, () => _rules.Upgrade(game, MainBuilding(game).ID, Start.AddSeconds(5)));
        Assert.Equal((1, Start), (MainBuilding(game).Level, MainBuilding(game).CycleStarted));
    }

    [Fact]
    public void Assign_AtLevel0_Refused_NoSuchSlot()
    {
        Game game = _rules.Create(Guid.NewGuid());

        AssertRefused(GameRefusalEnum.NoSuchSlot, () => _rules.Assign(game, Worker(game).ID, MainBuilding(game).ID, Start));
        Assert.Null(Worker(game).BuildingID);
    }

    [Fact]
    public void UnknownIds_Refused_NotFound()
    {
        Game game = Upgraded();

        AssertRefused(GameRefusalEnum.NotFound, () => _rules.Upgrade(game, Guid.NewGuid(), Start));
        AssertRefused(GameRefusalEnum.NotFound, () => _rules.Assign(game, Guid.NewGuid(), MainBuilding(game).ID, Start));
        AssertRefused(GameRefusalEnum.NotFound, () => _rules.Assign(game, Worker(game).ID, Guid.NewGuid(), Start));
    }

    [Fact]
    public void AssignAgainToSameBuilding_KeepsTheCycleStart()
    {
        Game game = Staffed();

        _rules.Assign(game, Worker(game).ID, MainBuilding(game).ID, Start.AddSeconds(7));

        Assert.Equal(Start, Worker(game).CycleStarted);
    }
}
