using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class InviteListModelTest
{
    private static ResponseInviteOptions Options(int defaultMinutes, params int[] minutesList)
    {
        return new() { ExpiryMinutesList = [.. minutesList], DefaultMinutes = defaultMinutes };
    }

    private static ResponseInvite Invite(InviteStatusEnum status)
    {
        return new() { ID = Guid.CreateVersion7(), Email = "a@example.com", CreatedByUserID = Guid.CreateVersion7(), TimeCreated = DateTime.UtcNow, TimeExpires = DateTime.UtcNow, Status = status };
    }

    [Fact]
    public void ExpiryChoiceList_FormatsMinutesAsTheLargestWholeUnit()
    {
        List<(int Minutes, string Text)> list = InviteListModel.ExpiryChoiceList(Options(1440, 1, 10, 60, 90, 120, 1440, 10080));

        Assert.Equal([(1, "1 minute"), (10, "10 minutes"), (60, "1 hour"), (90, "90 minutes"), (120, "2 hours"), (1440, "1 day"), (10080, "7 days")], list);
    }

    [Fact]
    public void ExpiryChoiceList_KeepsTheOrderOfTheServer()
    {
        List<(int Minutes, string Text)> list = InviteListModel.ExpiryChoiceList(Options(10, 10080, 10));

        Assert.Equal([10080, 10], list.Select(x => x.Minutes));
    }

    [Fact]
    public void DefaultMinutesOf_PreselectsTheServerDefault()
    {
        Assert.Equal(1440, InviteListModel.DefaultMinutesOf(Options(1440, 10, 60, 1440, 10080)));
    }

    [Fact]
    public void DefaultMinutesOf_FallsBackToTheFirstChoice_WhenTheDefaultIsNotAmongThem()
    {
        Assert.Equal(10, InviteListModel.DefaultMinutesOf(Options(999, 10, 60)));
    }

    [Theory]
    [InlineData(InviteStatusEnum.Waiting, nameof(PresentationTexts.InviteStatusWaiting))]
    [InlineData(InviteStatusEnum.Used, nameof(PresentationTexts.InviteStatusUsed))]
    [InlineData(InviteStatusEnum.Expired, nameof(PresentationTexts.InviteStatusExpired))]
    [InlineData(InviteStatusEnum.Revoked, nameof(PresentationTexts.InviteStatusRevoked))]
    public void StatusText_PerStatus(InviteStatusEnum status, string textName)
    {
        string expected = (string)typeof(PresentationTexts).GetProperty(textName)!.GetValue(null)!;

        Assert.Equal(expected, InviteListModel.StatusTextOf(Invite(status)));
    }

    [Fact]
    public void StatusText_IsDifferentForEveryStatus()
    {
        Assert.Equal(4, Enum.GetValues<InviteStatusEnum>().Select(x => InviteListModel.StatusTextOf(Invite(x))).Distinct().Count());
    }

    [Fact]
    public void DetailText_ListsWhoMadeItAndWhoUsedIt()
    {
        ResponseInvite invite = new()
        {
            ID = Guid.CreateVersion7(), Email = "a@example.com", CreatedByUserID = Guid.CreateVersion7(), CreatedByEmail = "boss@example.com", TimeCreated = DateTime.UtcNow, TimeExpires = DateTime.UtcNow,
            Status = InviteStatusEnum.Used, UsedByUserID = Guid.CreateVersion7(), UsedByEmail = "a@example.com"
        };

        Assert.Equal("Invited by boss@example.com · Used by a@example.com", InviteListModel.DetailTextOf(invite));
    }

    [Fact]
    public void DetailText_LeavesOutWhatIsNotKnown()
    {
        Assert.Equal(string.Empty, InviteListModel.DetailTextOf(Invite(InviteStatusEnum.Waiting)));
    }
}
