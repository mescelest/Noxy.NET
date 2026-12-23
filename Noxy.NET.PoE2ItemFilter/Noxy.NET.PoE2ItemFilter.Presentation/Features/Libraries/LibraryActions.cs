using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

// Every action names what it acts on by ID. A filter ID that is null means the open filter.

#region -- The library --

public record LibraryLoadAction;

// The saved library has been read. A library with no filter leaves the starter one in place.
public record LibraryLoadedAction(Library Library);

// Another library takes the place of the open one (a recovery copy that the user restores).
public record ReplaceLibraryAction(Library Library);

#endregion -- The library --

#region -- Colors --

public record AddColorAction(FilterColorTypeEnum Type);
public record RenameColorAction(Guid ColorID, string Name);
public record SetColorValueAction(Guid ColorID, int Red, int Green, int Blue, int Alpha);
public record DuplicateColorAction(Guid ColorID);

// Moves the color to the trash: the blocks that set it lose it.
public record DeleteColorAction(Guid ColorID);

#endregion -- Colors --

#region -- Blocks --

// A new block in the library, and in the group when there is one.
public record AddBlockAction(Guid? GroupID);
public record RenameBlockAction(Guid BlockID, string Name);
public record SetBlockVisibilityAction(Guid BlockID, bool IsShow);

// Null takes the color away.
public record SetBlockColorAction(Guid BlockID, FilterKeywordEnum Keyword, FilterColor? Color);

// Null takes the alert sound away.
public record SetBlockAlertSoundAction(Guid BlockID, FilterKeywordEnum? Keyword);
public record SetBlockDropSoundAction(Guid BlockID, FilterDropSoundEnum Mode);
public record SetBlockBaseTypesAction(Guid BlockID, IReadOnlyList<BaseType> BaseTypeList);

// A copy of the block under new IDs: in the group after the original, or with no group only in the library.
public record DuplicateBlockAction(Guid? GroupID, Guid BlockID);

// Moves the block to the trash: every group that holds it loses it.
public record DeleteBlockAction(Guid BlockID);
public record AddBlockToGroupAction(Guid GroupID, Guid BlockID, int? Index);

// A copy of the block under a new ID with no origin, put in the group: "add as my own copy".
public record AddBlockCopyToGroupAction(Guid GroupID, Guid BlockID, int? Index);
public record RemoveBlockFromGroupAction(Guid GroupID, Guid BlockID);
public record MoveBlockInGroupAction(Guid GroupID, Guid BlockID, int Index);

#endregion -- Blocks --

#region -- Groups --

// A new group in the library, and in the open filter unless the library page asks for the library only.
public record AddGroupAction(bool ToOpenFilter = true);
public record RenameGroupAction(Guid GroupID, string Name);

// A copy of the group under a new ID that holds the same blocks, in the open filter after the original when that uses it. The blocks are not copied: for a group that has blocks of its own, copy it and then replace it in the filter.
public record DuplicateGroupAction(Guid GroupID);

// Moves the group to the trash: every filter that uses it loses it.
public record DeleteGroupAction(Guid GroupID);
public record DeleteGroupsAction(IReadOnlyList<Guid> GroupIDList);

#endregion -- Groups --

#region -- Filters --

public record AddFilterAction;
public record RenameFilterAction(Guid FilterID, string Name);

// A copy of the filter under a new ID that uses the same groups. The groups are not copied, and the open filter stays open.
public record DuplicateFilterAction(Guid FilterID);
public record DeleteFilterAction(Guid FilterID);
public record OpenFilterAction(Guid FilterID);
public record AddGroupToFilterAction(Guid GroupID, int? Index, Guid? FilterID = null);

// A copy of the group under a new ID with no origin, and a copy of each of its blocks, put in the filter: "add as my own copy". The copy does not move when the blocks of the original are edited.
public record AddGroupCopyToFilterAction(Guid GroupID, int? Index, Guid? FilterID = null);
public record RemoveGroupFromFilterAction(Guid GroupID, Guid? FilterID = null);
public record SetGroupEnabledAction(Guid GroupID, bool IsEnabled, Guid? FilterID = null);
public record MoveGroupInFilterAction(Guid GroupID, int Index, Guid? FilterID = null);

// The filter uses the new group in the place of the old one, with the same state.
public record ReplaceGroupInFilterAction(Guid GroupID, Guid NewGroupID, Guid? FilterID = null);

#endregion -- Filters --

#region -- Trash --

// The item comes back, and what it needs that is in the trash too (the row says so before).
public record RestoreFromTrashAction(Guid EntryID);

// One entry dropped for good: its item does not come back.
public record DeleteFromTrashAction(Guid EntryID);
public record EmptyTrashAction;

#endregion -- Trash --

#region -- Files --

// A file of a filter has been read: it joins the library, and is opened.
public record ImportFilterExportAction(LibraryExport Export);

// A file of groups has been read: they join the library and the open filter.
public record ImportGroupExportAction(LibraryExport Export);

// A file of a block has been read: it joins the library and the group.
public record ImportBlockExportAction(Guid GroupID, LibraryExport Export);

#endregion -- Files --

public record LibraryLoadFailedAction(string Problem);
