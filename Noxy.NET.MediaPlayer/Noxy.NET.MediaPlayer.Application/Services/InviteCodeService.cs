using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Application.Services;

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
