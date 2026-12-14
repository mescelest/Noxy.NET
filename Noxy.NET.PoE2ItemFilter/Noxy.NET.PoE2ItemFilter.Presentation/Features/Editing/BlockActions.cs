using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public record AddBlockAction(Guid GroupID);
public record RenameBlockAction(Guid GroupID, Guid BlockID, string Name);
public record SetBlockVisibilityAction(Guid GroupID, Guid BlockID, bool IsShow);

// Null takes the color away.
public record SetBlockColorAction(Guid GroupID, Guid BlockID, FilterKeywordEnum Keyword, FilterColor? Color);

// Null takes the alert sound away.
public record SetBlockAlertSoundAction(Guid GroupID, Guid BlockID, FilterKeywordEnum? Keyword);
public record SetBlockDropSoundAction(Guid GroupID, Guid BlockID, FilterDropSoundEnum Mode);
public record SetBlockBaseTypesAction(Guid GroupID, Guid BlockID, IReadOnlyList<BaseType> BaseTypeList);
public record MoveBlockAction(Guid GroupID, Guid BlockID, int Index);
public record RemoveBlockAction(Guid GroupID, Guid BlockID);
public record CloneBlockAction(Guid GroupID, Guid BlockID);
