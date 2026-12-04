using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class InviteListQueryTest
{
    private static readonly DateTime T0 = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    private static ResponseInvite Invite(string email, InviteStatusEnum status = InviteStatusEnum.Waiting, int days = 1, int createdDays = 0)
    {
        return new() { ID = Guid.CreateVersion7(), Email = email, TimeCreated = T0.AddDays(createdDays), TimeExpires = T0.AddDays(days), Status = status };
    }

    private static List<string> EmailsOf(List<ResponseInvite> list) => [.. list.Select(x => x.Email)];

    [Fact]
    public void Apply_FiltersByEmailIgnoringCaseAndSurroundingSpaces()
    {
        List<ResponseInvite> list = [Invite("bob@x.com"), Invite("ann@x.com")];

        Assert.Equal(["bob@x.com"], EmailsOf(InviteListQuery.None.WithSearch("  BOB ").Apply(list)));
    }

    [Fact]
    public void Apply_AWhitespaceSearchKeepsEverything()
    {
        List<ResponseInvite> list = [Invite("bob@x.com"), Invite("ann@x.com")];

        Assert.Equal(["bob@x.com", "ann@x.com"], EmailsOf(InviteListQuery.None.WithSearch("   ").Apply(list)));
    }

    [Fact]
    public void WithSearch_NullBecomesEmpty()
    {
        Assert.Equal(string.Empty, InviteListQuery.None.WithSearch(null).Search);
    }

    [Fact]
    public void Apply_WithNoSortKeepsTheServerOrder()
    {
        List<ResponseInvite> list = [Invite("c@x.com"), Invite("a@x.com"), Invite("b@x.com")];

        Assert.Equal(["c@x.com", "a@x.com", "b@x.com"], EmailsOf(InviteListQuery.None.Apply(list)));
    }

    [Fact]
    public void Apply_SortsByEmailIgnoringCase()
    {
        List<ResponseInvite> list = [Invite("b@x.com"), Invite("A@x.com"), Invite("c@x.com")];

        Assert.Equal(["A@x.com", "b@x.com", "c@x.com"], EmailsOf(InviteListQuery.None.WithSortClicked(InviteSortEnum.Email).Apply(list)));
    }

    [Fact]
    public void Apply_SortsByStatusInTheOrderWaitingUsedExpiredRevoked()
    {
        List<ResponseInvite> list = [Invite("r", InviteStatusEnum.Revoked), Invite("w", InviteStatusEnum.Waiting), Invite("e", InviteStatusEnum.Expired), Invite("u", InviteStatusEnum.Used)];

        Assert.Equal(["w", "u", "e", "r"], EmailsOf(InviteListQuery.None.WithSortClicked(InviteSortEnum.Status).Apply(list)));
    }

    [Fact]
    public void Apply_SortsByTheTimeNotTheText()
    {
        // "10/12/2026" sorts before "9/12/2026" as text, but the 10th is the later time.
        List<ResponseInvite> list = [Invite("tenth", days: 6), Invite("ninth", days: 5)];

        Assert.Equal(["ninth", "tenth"], EmailsOf(InviteListQuery.None.WithSortClicked(InviteSortEnum.Expires).Apply(list)));
    }

    [Fact]
    public void Apply_DescendingReverses()
    {
        List<ResponseInvite> list = [Invite("a@x.com"), Invite("b@x.com"), Invite("c@x.com")];
        InviteListQuery query = InviteListQuery.None.WithSortClicked(InviteSortEnum.Email).WithSortClicked(InviteSortEnum.Email);

        Assert.Equal(["c@x.com", "b@x.com", "a@x.com"], EmailsOf(query.Apply(list)));
    }

    [Fact]
    public void Apply_TiesKeepTheServerOrder()
    {
        List<ResponseInvite> list = [Invite("z@x.com"), Invite("a@x.com")];

        Assert.Equal(["z@x.com", "a@x.com"], EmailsOf(InviteListQuery.None.WithSortClicked(InviteSortEnum.Status).Apply(list)));
    }

    [Fact]
    public void WithSortClicked_CyclesAscendingDescendingNone()
    {
        InviteListQuery ascending = InviteListQuery.None.WithSortClicked(InviteSortEnum.Email);
        InviteListQuery descending = ascending.WithSortClicked(InviteSortEnum.Email);
        InviteListQuery none = descending.WithSortClicked(InviteSortEnum.Email);

        Assert.True(ascending.IsAscending(InviteSortEnum.Email));
        Assert.True(descending.IsDescending(InviteSortEnum.Email));
        Assert.False(none.IsAscending(InviteSortEnum.Email) || none.IsDescending(InviteSortEnum.Email));
        Assert.Null(none.Sort.Column);
    }

    [Fact]
    public void WithSortClicked_ADifferentColumnStartsAscending()
    {
        InviteListQuery query = InviteListQuery.None.WithSortClicked(InviteSortEnum.Email).WithSortClicked(InviteSortEnum.Email).WithSortClicked(InviteSortEnum.Status);

        Assert.True(query.IsAscending(InviteSortEnum.Status));
        Assert.False(query.IsAscending(InviteSortEnum.Email) || query.IsDescending(InviteSortEnum.Email));
    }

    [Fact]
    public void WithSortClicked_KeepsTheSearch()
    {
        Assert.Equal("bob", InviteListQuery.None.WithSearch("bob").WithSortClicked(InviteSortEnum.Email).Search);
    }

    [Fact]
    public void Apply_SortsByWhenTheInviteWasMade()
    {
        List<ResponseInvite> list = [Invite("new", createdDays: 2), Invite("old", createdDays: 0), Invite("mid", createdDays: 1)];

        Assert.Equal(["old", "mid", "new"], EmailsOf(InviteListQuery.None.WithSortClicked(InviteSortEnum.Invited).Apply(list)));
    }

    [Fact]
    public void Default_ShowsTheNewestInviteFirst()
    {
        List<ResponseInvite> list = [Invite("old", createdDays: 0), Invite("new", createdDays: 2), Invite("mid", createdDays: 1)];

        Assert.Equal(["new", "mid", "old"], EmailsOf(InviteListQuery.Default.Apply(list)));
        Assert.True(InviteListQuery.Default.IsDescending(InviteSortEnum.Invited));
    }

    [Fact]
    public void Default_KeepsTheSearchWhenTheDefaultSortIsClickedAway()
    {
        InviteListQuery query = InviteListQuery.Default.WithSearch("bob").WithSortClicked(InviteSortEnum.Email);

        Assert.Equal("bob", query.Search);
        Assert.True(query.IsAscending(InviteSortEnum.Email));
    }
}
