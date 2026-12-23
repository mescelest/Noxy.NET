using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Services;

public class SshRemoteSessionFactory(SudoPasswordSession sudo, IPrompts appPrompts, SecretMasker masker) : IRemoteSessionFactory
{
    public IRemoteSession Create(ServerSettings server, Func<string, Task> saveHostKey, IPrompts? prompts = null) => new SshRemoteSession(server, saveHostKey, sudo, prompts ?? appPrompts, masker);
}
