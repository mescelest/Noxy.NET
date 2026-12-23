using System.ComponentModel;
using System.Globalization;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.Shared.Models;
using SortKey = Noxy.NET.Shared.Models.SortKey;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the users list of the admin page shows and allows, from what the server sent. The server enforces all of it.
public static class AdminUserListModel
{
    // The roles the caller may give: the ones whose rights are all within the caller's own. An administrator holds every right.
    public static List<ResponseRole> RoleChoicesFor(RightSet callerRights, List<ResponseRole> roleList)
    {
        return [.. roleList.Where(x => callerRights.Has((RightEnum)x.Rights))];
    }

    // The choices of a role select: no role first, then the roles the caller may give. The role the row has now is kept in the list even when the caller could not give it, so the select shows what is true.
    public static List<(Guid? ID, string Name)> RoleOptionListFor(Guid? currentRoleID, List<ResponseRole> allRoleList, List<ResponseRole> choiceList)
    {
        List<(Guid? ID, string Name)> list = [(null, PresentationTexts.UserNoRole), .. choiceList.Select(x => ((Guid?)x.ID, x.Name))];
        if (currentRoleID is { } id && list.All(x => x.ID != id) && allRoleList.FirstOrDefault(x => x.ID == id) is { } current) list.Add((id, current.Name));

        return list;
    }

    // The row of the signed-in user. The rights answer has the email and no ID, and an email is unique.
    public static bool IsCaller(ResponseUser user, string callerEmail)
    {
        return string.Equals(user.Email, callerEmail, StringComparison.OrdinalIgnoreCase);
    }

    // The role of a row can be changed unless it is the caller's own, an administrator's (whose role is ignored) or an account that is hard removed.
    public static bool CanEditRole(ResponseUser user, string callerEmail)
    {
        return !IsCaller(user, callerEmail) && !user.IsAdministrator && user.State != UserStateEnum.HardRemoved;
    }

    // The state in one word, for the cell of the table; StateDetailOf has the rest.
    public static string StateTextOf(ResponseUser user)
    {
        return user.State switch
        {
            UserStateEnum.Active => PresentationTexts.UserStateActive,
            UserStateEnum.SoftRemoved => PresentationTexts.UserStateSoftRemovedShort,
            UserStateEnum.HardRemoved => PresentationTexts.UserStateHardRemovedShort,
            _ => throw new InvalidEnumArgumentException(nameof(user), (int)user.State, typeof(UserStateEnum))
        };
    }

    // The state as it is said in full, for the tooltip of the cell: a removed account says when it is deleted for good.
    public static string StateDetailOf(ResponseUser user)
    {
        return user.State switch
        {
            UserStateEnum.Active => PresentationTexts.UserStateActive,
            UserStateEnum.SoftRemoved => user.TimeSoftRemoveEnds is { } ends ? string.Format(PresentationTexts.UserStateSoftRemoved, ends.ToLocalTime().ToString("d", CultureInfo.CurrentCulture)) : PresentationTexts.UserStateSoftRemovedNoDate,
            UserStateEnum.HardRemoved => PresentationTexts.UserStateHardRemoved,
            _ => throw new InvalidEnumArgumentException(nameof(user), (int)user.State, typeof(UserStateEnum))
        };
    }

    // An administrator's role is ignored, so the cell says what counts; otherwise the name the server sent.
    public static string RoleTextOf(ResponseUser user)
    {
        return user.IsAdministrator ? PresentationTexts.UserAdministrator : user.RoleName ?? PresentationTexts.UserNoRole;
    }

    // The users whose email or role holds what was searched for; all of them for an empty search.
    public static List<ResponseUser> Matching(IEnumerable<ResponseUser> userList, string search)
    {
        string text = search.Trim();

        return [.. userList.Where(x => x.Email.Contains(text, StringComparison.CurrentCultureIgnoreCase) || RoleTextOf(x).Contains(text, StringComparison.CurrentCultureIgnoreCase))];
    }

    // The users in the order of the sort. Role and inviter sort as the text of the cell, so what is on the screen is in order.
    public static List<ResponseUser> Sorted(IEnumerable<ResponseUser> userList, TableSort<AdminUserSortEnum> sort)
    {
        return [.. sort.Apply(userList, ComparerOf)];
    }

    private static IComparer<ResponseUser> ComparerOf(AdminUserSortEnum column)
    {
        return column switch
        {
            AdminUserSortEnum.Email => SortKey.Of<ResponseUser>(x => x.Email),
            AdminUserSortEnum.Role => SortKey.Of<ResponseUser>(RoleTextOf),
            AdminUserSortEnum.InvitedBy => SortKey.Of<ResponseUser>(InvitedByTextOf),
            AdminUserSortEnum.State => SortKey.Of<ResponseUser, int>(x => (int)x.State, Comparer<int>.Default),
            _ => throw new InvalidEnumArgumentException(nameof(column), (int)column, typeof(AdminUserSortEnum))
        };
    }

    // Who invited the account; an account nobody invited (the administrator's own, one made while sign-up was open, one from before invites) says it came from the system.
    public static string InvitedByTextOf(ResponseUser user)
    {
        return string.IsNullOrWhiteSpace(user.InvitedByEmail) ? PresentationTexts.UserInvitedBySystem : user.InvitedByEmail;
    }
}
