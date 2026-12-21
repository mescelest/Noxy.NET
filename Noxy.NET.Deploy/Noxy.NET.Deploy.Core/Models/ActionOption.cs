namespace Noxy.NET.Deploy.Models;

// A step of an action that the user may leave out: ticked or not before the action runs. Help says what the step does.
public record ActionOption(string Key, string Name, bool Selected, string Help = "");
