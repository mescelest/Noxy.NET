using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Services;

// Runs a plan: the steps in order, stopping at the first failure or cancel, then the finally steps whatever happened.
public class DeployRun(SecretMasker masker)
{
    public async Task<RunReport> Run(DeployPlan plan, DeployContext context, Action<StepReport> onStep, CancellationToken token)
    {
        DeployContext masked = context with { Log = line => context.Log(line with { Text = masker.Mask(line.Text) }) };

        RunResultEnum result = RunResultEnum.Succeeded;
        string? message = null;

        for (int i = 0; i < plan.Steps.Count; i++)
        {
            if (token.IsCancellationRequested)
            {
                result = RunResultEnum.Cancelled;
                SkipFrom(i, plan.Steps.Count, onStep);
                break;
            }

            DeployStep step = plan.Steps[i];
            onStep(new(i, false, StepStateEnum.Running));
            try
            {
                await step.Run(masked, step.CanCancel ? token : CancellationToken.None);
                onStep(new(i, false, StepStateEnum.Done));
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                onStep(new(i, false, StepStateEnum.Failed));
                result = RunResultEnum.Cancelled;
                SkipFrom(i + 1, plan.Steps.Count, onStep);
                break;
            }
            catch (Exception e)
            {
                onStep(new(i, false, StepStateEnum.Failed));
                result = RunResultEnum.Failed;
                message = masker.Mask(e.Message);
                SkipFrom(i + 1, plan.Steps.Count, onStep);
                break;
            }
        }

        for (int i = 0; i < plan.Finally.Count; i++)
        {
            DeployStep step = plan.Finally[i];
            onStep(new(i, true, StepStateEnum.Running));
            try
            {
                await step.Run(masked, CancellationToken.None);
                onStep(new(i, true, StepStateEnum.Done));
            }
            catch (Exception e)
            {
                onStep(new(i, true, StepStateEnum.Failed));
                (result, message) = AfterFailedFinally(result, message, step, masker.Mask(e.Message));
            }
        }

        return new(result, message);
    }

    private static void SkipFrom(int first, int count, Action<StepReport> onStep)
    {
        for (int i = first; i < count; i++) onStep(new(i, false, StepStateEnum.Skipped));
    }

    private static (RunResultEnum, string?) AfterFailedFinally(RunResultEnum result, string? message, DeployStep step, string stepMessage)
    {
        string warning = step.MayLeaveServiceStopped ? " Careful: the service may still be stopped." : "";
        if (result == RunResultEnum.Succeeded) return (RunResultEnum.Failed, $"The step '{step.Name}' failed: {stepMessage}.{warning}");

        string first = message is null ? "" : message + ". ";
        return (result, $"{first}The finally step '{step.Name}' failed too: {stepMessage}.{warning}");
    }
}
