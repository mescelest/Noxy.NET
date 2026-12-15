namespace Noxy.NET.PoE2ItemFilter.Persistence.Changes;

// One line of a patch.
public abstract record GameDataChange;
public sealed record GameDataAddChange(string Category, string Name, string? IDSource) : GameDataChange;
public sealed record GameDataRenameChange(string Name, string NameNew) : GameDataChange;
public sealed record GameDataDeprecateChange(string Name, string Patch, string? ReplacedBy) : GameDataChange;
public sealed record GameDataMarkUndroppableChange(string Name) : GameDataChange;
public sealed record GameDataMoveCategoryChange(string Category, string After) : GameDataChange;
