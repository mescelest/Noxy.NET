namespace Noxy.NET.Deploy.Models;

// A step changed state. Index is the place in the plan's Steps, or in its Finally list when IsFinally.
public record StepReport(int Index, bool IsFinally, StepStateEnum State);
