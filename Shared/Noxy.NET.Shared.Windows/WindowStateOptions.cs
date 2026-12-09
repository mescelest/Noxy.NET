namespace Noxy.NET.Shared.Windows;

// What an app tells the WindowStateKeeper about its window. The minimum width is in device independent pixels: the keeper scales it to the display the window is on.
public sealed record WindowStateOptions(int MinimumWidth);
