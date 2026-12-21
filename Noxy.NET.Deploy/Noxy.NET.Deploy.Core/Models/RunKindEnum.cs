namespace Noxy.NET.Deploy.Models;

public enum RunKindEnum
{
    // Changes something; one at a time, app-wide.
    Deploy,

    // Only watches (the live log): takes no lock, so it never keeps a deploy from starting.
    Stream
}
