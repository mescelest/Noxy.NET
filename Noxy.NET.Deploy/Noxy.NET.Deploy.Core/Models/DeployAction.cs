using Noxy.NET.Deploy.Plans;

namespace Noxy.NET.Deploy.Models;

// A button of a target: what it is called, which of its steps are optional, and the plan it makes from the ticked ones.
public record DeployAction(string Name, string Icon, IReadOnlyList<ActionOption> Options, bool TakesServiceDown, Func<ActionInput, DeployPlan> Build)
{
    // The action's options are part of what it is: a card is new when they change.
    public string Identity => Name + ":" + string.Join(',', Options.Select(o => o.Key));

    // What the action does, in a sentence or two, shown on its card.
    public string Description { get; init; } = string.Empty;

    // What cannot be undone by running it again, said before it runs; empty when nothing is lost.
    public string Warning { get; init; } = string.Empty;

    // A thing of the whole target, not of a step list: it sits in the header of the page and not in a card.
    public bool IsGeneral { get; init; }

    // Whether the action writes the API port of the server (the card asks for it).
    public bool AsksPort { get; init; }

    // The folder the card asks for (where to install, where to put the result); null when it asks for none.
    public FolderKindEnum? Folder { get; init; }

    // Whether the card shows where the signing key of the phone app is.
    public bool AsksSigningKey { get; init; }

    // Whether the action may need the administrator email (the panel asks the server whether it does).
    public bool AsksAdminEmail { get; init; }

    // Why the ticked options cannot run, or null when they can.
    public Func<IReadOnlySet<string>, string?> Check { get; init; } = _ => null;
}
