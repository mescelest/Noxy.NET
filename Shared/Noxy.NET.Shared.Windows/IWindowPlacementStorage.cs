namespace Noxy.NET.Shared.Windows;

// Where an app keeps the one text that says where its window was and how big (a WindowPlacement, serialized). Each app decides where: this library does not know.
public interface IWindowPlacementStorage
{
    // Null when nothing is kept.
    Task<string?> Get();

    Task Set(string text);
}
