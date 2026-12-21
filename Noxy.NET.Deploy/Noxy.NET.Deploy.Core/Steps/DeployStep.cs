namespace Noxy.NET.Deploy.Steps;

// One thing a run does. A step that fails throws DeployStepException with the message the user reads.
public abstract class DeployStep
{
    public abstract string Name { get; }

    // False for a step that must run to its end once begun (the database): it is given a token that cannot be cancelled.
    public virtual bool CanCancel => true;

    // True for the step that starts the service again: when it fails the run says the service may still be stopped.
    public virtual bool MayLeaveServiceStopped => false;

    public abstract Task Run(DeployContext context, CancellationToken token);
}
