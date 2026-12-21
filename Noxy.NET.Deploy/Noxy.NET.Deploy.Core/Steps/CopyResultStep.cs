using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// Puts what a build made into the folder the user chose, and says where it is.
public class CopyResultStep(string folder, Func<DeployContext, string> source) : DeployStep
{
    public override string Name => "Copy the result";

    public override Task Run(DeployContext context, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(folder)) throw new DeployStepException("Choose the folder to put the result in.");

        string from = source(context);
        if (!File.Exists(from)) throw new DeployStepException($"{from} is not there.");

        Directory.CreateDirectory(folder);
        string to = Path.Combine(folder, Path.GetFileName(from));
        File.Copy(from, to, true);
        context.Say($"Saved as {to}");
        return Task.CompletedTask;
    }
}
