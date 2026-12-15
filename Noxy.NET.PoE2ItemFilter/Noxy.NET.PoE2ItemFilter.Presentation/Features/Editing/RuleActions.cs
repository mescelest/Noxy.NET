using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public record AddConditionAction(Guid BlockID);

// Adds the rule of the keyword, when the block does not have one.
public record EnableRuleAction(Guid BlockID, FilterKeywordEnum Keyword);
public record ChangeRuleKeywordAction(Guid BlockID, Guid RuleID, FilterKeywordEnum Keyword);

// The rule with its new value: what a value is depends on the kind of rule.
public record ChangeRuleValueAction(Guid BlockID, FilterRule Rule);

// The rule takes the place the target has.
public record MoveRuleAction(Guid BlockID, Guid RuleID, Guid TargetRuleID);
public record RemoveRuleAction(Guid BlockID, Guid RuleID);
public record CloneRuleAction(Guid BlockID, Guid RuleID);
