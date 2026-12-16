using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Noxy.NET.Shared.Server.Services;

public class InviteCodeService : IInviteCodeService
{
    private const int CodeBytes = 20;

    public string NewCode()
    {
        return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(CodeBytes));
    }

    public string Hash(string code)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim())));
    }
}
