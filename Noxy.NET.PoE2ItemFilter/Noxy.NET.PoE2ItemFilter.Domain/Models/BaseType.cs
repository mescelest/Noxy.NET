namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A base type as a filter holds it, with what there is to know about it. A filter file keeps only the ID; the rest comes from the game data.
public sealed class BaseType(Guid id, string name, string? notice = null, BaseType? replacement = null, bool isDroppable = true) : IEquatable<BaseType>
{
    public Guid ID { get; } = id;

    public string Name { get; } = name;

    // What the user is told about a base type the game no longer has; null while it has it.
    public string? Notice { get; } = notice;

    // What stands in for a removed base type today, if anything.
    public BaseType? Replacement { get; } = replacement;

    public bool IsOutdated => Notice is not null;

    // False for one that the environment never drops: it is only there if a player drops it. The filter still matches it.
    public bool IsDroppable { get; } = isDroppable;

    // The ID is the base type: the name of one may change with a patch.
    public bool Equals(BaseType? other) => other is not null && other.ID == ID;

    public override bool Equals(object? obj) => Equals(obj as BaseType);

    public override int GetHashCode() => ID.GetHashCode();
}
