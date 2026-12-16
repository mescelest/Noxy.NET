using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// A library with a subscribed filter (filter, group, two blocks, color) beside a filter, group and block of the user's own.
public static class SubscribedSample
{
    public static readonly FilterColor Red = new() { Name = "Red", Red = 255, Green = 0, Blue = 0 };
    public static readonly FilterBlock Taken = new FilterBlock { Name = "Taken", RuleList = [new FilterRule<FilterFontSize> { Keyword = FilterKeywordEnum.SetFontSize, Value = new(32) }] }.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID);
    public static readonly FilterBlock Second = new() { Name = "Second" };
    public static readonly LibraryGroup TakenGroup = new() { Name = "Taken group", BlockIDList = [Taken.ID, Second.ID] };
    public static readonly LibraryGroup OtherTakenGroup = new() { Name = "Other taken group", BlockIDList = [Second.ID] };
    public static readonly Filter TakenFilter = new() { Name = "Taken filter", GroupRefList = [new() { GroupID = TakenGroup.ID }, new() { GroupID = OtherTakenGroup.ID }] };

    public static readonly FilterBlock Own = new() { Name = "Own" };
    public static readonly LibraryGroup OwnGroup = new() { Name = "Own group", BlockIDList = [Own.ID] };
    public static readonly Filter OwnFilter = new() { Name = "Own filter", GroupRefList = [new() { GroupID = OwnGroup.ID }] };

    public static readonly LibraryLink Link = new()
    {
        PublicationID = Guid.NewGuid(),
        Role = PublicationRoleEnum.Subscriber,
        Version = 1,
        RootKind = LibraryItemKindEnum.Filter,
        RootID = TakenFilter.ID,
        ItemList =
        [
            new(LibraryItemKindEnum.Color, Red.ID), new(LibraryItemKindEnum.Block, Taken.ID), new(LibraryItemKindEnum.Block, Second.ID),
            new(LibraryItemKindEnum.Group, TakenGroup.ID), new(LibraryItemKindEnum.Group, OtherTakenGroup.ID), new(LibraryItemKindEnum.Filter, TakenFilter.ID)
        ]
    };

    public static Library Sample { get; } = new Library()
        .WithColor(FilterColorTypeEnum.Text, Red)
        .WithBlock(Taken).WithBlock(Second).WithBlock(Own)
        .WithGroup(TakenGroup).WithGroup(OtherTakenGroup).WithGroup(OwnGroup)
        .WithFilter(TakenFilter).WithFilter(OwnFilter)
        .WithLink(Link);
}
