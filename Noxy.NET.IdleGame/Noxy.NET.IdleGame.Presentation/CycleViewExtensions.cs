using Noxy.NET.IdleGame.Contract;

namespace Noxy.NET.IdleGame.Presentation;

public static class CycleViewExtensions
{
    extension(CycleView cycle)
    {
        // For the bar on screen only: what was made is what the server says.
        public double Progress(TimeSpan sinceReceived)
        {
            return Math.Clamp((cycle.ElapsedSeconds + sinceReceived.TotalSeconds) / cycle.Seconds, 0, 1);
        }

        public bool IsDue(TimeSpan sinceReceived) => cycle.Progress(sinceReceived) >= 1;
    }
}
