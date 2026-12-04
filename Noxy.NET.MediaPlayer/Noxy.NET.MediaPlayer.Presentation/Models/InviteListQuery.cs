using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the user has asked of the invites table: a search by email and a sort. With no sort the list stays in the order the server sent it (newest first).
public sealed record InviteListQuery(string Search, TableSort<InviteSortEnum> Sort)
{
    public static InviteListQuery None { get; } = new(string.Empty, TableSort<InviteSortEnum>.None);

    // How the table starts: the newest invite first.
    public static InviteListQuery Default { get; } = new(string.Empty, TableSort<InviteSortEnum>.Of(InviteSortEnum.Invited, true));

    public InviteListQuery WithSearch(string? search) => this with { Search = search ?? string.Empty };

    public InviteListQuery WithSortClicked(InviteSortEnum sort) => this with { Sort = Sort.Clicked(sort) };

    public bool IsAscending(InviteSortEnum sort) => Sort.IsAscending(sort);

    public bool IsDescending(InviteSortEnum sort) => Sort.IsDescending(sort);

    public List<ResponseInvite> Apply(IReadOnlyList<ResponseInvite> inviteList)
    {
        string search = Search.Trim();
        IEnumerable<ResponseInvite> shown = search.Length == 0 ? inviteList : inviteList.Where(x => x.Email.Contains(search, StringComparison.OrdinalIgnoreCase));

        return [.. Sort.Apply(shown, ComparerOf)];
    }

    private static IComparer<ResponseInvite> ComparerOf(InviteSortEnum column)
    {
        return column switch
        {
            InviteSortEnum.Email => SortKey.Of<ResponseInvite>(x => x.Email),
            InviteSortEnum.Invited => SortKey.Of<ResponseInvite, DateTime>(x => x.TimeCreated, Comparer<DateTime>.Default),
            InviteSortEnum.Status => SortKey.Of<ResponseInvite, int>(x => (int)x.Status, Comparer<int>.Default),
            InviteSortEnum.Expires => SortKey.Of<ResponseInvite, DateTime>(x => x.TimeExpires, Comparer<DateTime>.Default),
            _ => throw new InvalidEnumArgumentException(nameof(column), (int)column, typeof(InviteSortEnum))
        };
    }
}
