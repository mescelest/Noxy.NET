namespace Noxy.NET.Deploy.Services;

public enum ParsedKindEnum
{
    Line,

    // sudo waits for a password.
    SudoPrompt,

    // sudo did not take the password.
    WrongPassword,

    // The command ended: ExitCode says how.
    Exit
}
