using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Interfaces;

// Where the Inno Setup compiler is.
public interface IIsccFinder
{
    // Null when it is not on the PC.
    string? Locate(DeploySettings settings);
}
