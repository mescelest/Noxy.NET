using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

public record AccountLoadAction;
public record AccountLoadedAction(AccountData? Data);
public record SignInAction(string Address, string Email, string Password);
public record SignUpAction(string Address, string Email, string Password, string? InviteCode);
public record SignInGoogleAction(string Address, string? InviteCode);
public record SignOutAction;
public record LinkAction(bool IsAddingMine);
public record SyncNowAction;
public record AccountFailedAction(string Message);
public record AccountLinkChoiceAction(LibraryCounts Counts);
public record AccountOwnerLoadedAction(AccountOwner Owner);
public record InviteCreateAction(string Email, int ExpiryMinutes);
public record InviteFinishedAction;
public record InviteRevokeAction(Guid ID);
public record AccessLoadedAction(ResponseAccess Access);
public record AccessRequestAction;
public record CodeRedeemAction(string Code);
public record SyncReportedAction(string? Problem);
