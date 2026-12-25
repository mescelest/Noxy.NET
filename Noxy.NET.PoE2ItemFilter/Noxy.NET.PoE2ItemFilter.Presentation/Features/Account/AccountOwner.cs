namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

public sealed record AccountOwner(IReadOnlyList<ResponseInvite> InviteList, ResponseInviteOptions Options, ResponseInviteCreated? Created);
