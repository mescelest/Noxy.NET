namespace Noxy.NET.MediaPlayer.Application.Models.Authentication;

/// <summary>What the gate decided for an account that may be created.</summary>
/// <param name="InviteID">The invite to consume when the account is made; null when none was needed.</param>
/// <param name="MarkEmailVerified">True when the setup key proved the owner's email.</param>
/// <param name="RoleID">The role the new account gets: the default role, if one is set.</param>
public record RegistrationDecision(Guid? InviteID, bool MarkEmailVerified, Guid? RoleID);
