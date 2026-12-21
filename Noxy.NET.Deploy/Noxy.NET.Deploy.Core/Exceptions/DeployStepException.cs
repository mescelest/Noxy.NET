namespace Noxy.NET.Deploy.Exceptions;

// A step could not do its work. The message is what the user reads.
public class DeployStepException(string message) : Exception(message);
