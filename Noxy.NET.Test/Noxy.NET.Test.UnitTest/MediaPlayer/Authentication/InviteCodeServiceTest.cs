using Noxy.NET.MediaPlayer.Application.Services;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class InviteCodeServiceTest
{
    private readonly InviteCodeService _service = new();

    [Fact]
    public void NewCode_IsUniqueAndLongEnough()
    {
        HashSet<string> codeSet = [.. Enumerable.Range(0, 200).Select(_ => _service.NewCode())];

        Assert.Equal(200, codeSet.Count);
        Assert.All(codeSet, code => Assert.True(code.Length >= 22, "128 bits is at least 22 base64 characters"));
        Assert.All(codeSet, code => Assert.Matches("^[A-Za-z0-9_-]+$", code));
    }

    [Fact]
    public void Hash_IsStableAndNotTheCode()
    {
        string code = _service.NewCode();

        Assert.Equal(_service.Hash(code), _service.Hash(code));
        Assert.NotEqual(code, _service.Hash(code));
        Assert.NotEqual(_service.Hash(code), _service.Hash(_service.NewCode()));
    }

    [Fact]
    public void Hash_IgnoresSurroundingSpaces_SoAPastedCodeWorks()
    {
        Assert.Equal(_service.Hash("abc"), _service.Hash("  abc "));
    }
}
