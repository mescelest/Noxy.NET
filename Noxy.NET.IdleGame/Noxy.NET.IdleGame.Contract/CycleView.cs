namespace Noxy.NET.IdleGame.Contract;

/// <summary>A running cycle: how long one takes, how far the current one had come, and what it pays.</summary>
public record CycleView(double Seconds, double ElapsedSeconds, long Gold);
