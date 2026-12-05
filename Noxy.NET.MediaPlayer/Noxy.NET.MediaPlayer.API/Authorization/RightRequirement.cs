using Microsoft.AspNetCore.Authorization;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.API.Authorization;

/// <summary>Met by a user who holds at least one of the rights, or who is an administrator.</summary>
public sealed class RightRequirement(RightEnum anyOf) : IAuthorizationRequirement
{
    public RightEnum AnyOf { get; } = anyOf;
}
