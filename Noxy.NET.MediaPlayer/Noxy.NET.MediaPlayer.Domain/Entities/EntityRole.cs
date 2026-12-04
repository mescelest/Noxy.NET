using Noxy.NET.MediaPlayer.Domain.Abstractions.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Entities;

/// <summary>A named set of rights. A user has at most one role.</summary>
public class EntityRole : BaseEntity
{
    public required string Name { get; set; }
    public RightEnum Rights { get; set; }
}
