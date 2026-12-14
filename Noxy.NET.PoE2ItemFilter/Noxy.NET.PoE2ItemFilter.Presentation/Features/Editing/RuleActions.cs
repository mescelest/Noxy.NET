using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public record AddConditionAction(Guid GroupID, Guid BlockID);

// Adds the rule of the keyword, when the block does not have one.
public record EnableRuleAction(Guid GroupID, Guid BlockID, FilterKeywordEnum Keyword);
public record ChangeRuleKeywordAction(Guid GroupID, Guid BlockID, Guid RuleID, FilterKeywordEnum Keyword);

// The rule with its new value: what a value is depends on the kind of rule.
public record ChangeRuleValueAction(Guid GroupID, Guid BlockID, FilterRule Rule);

// The rule takes the place the target has.
public record MoveRuleAction(Guid GroupID, Guid BlockID, Guid RuleID, Guid TargetRuleID);
public record RemoveRuleAction(Guid GroupID, Guid BlockID, Guid RuleID);
public record CloneRuleAction(Guid GroupID, Guid BlockID, Guid RuleID);
