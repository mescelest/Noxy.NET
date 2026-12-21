using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class SecretMaskerTest
{
    [Fact]
    public void Mask_ReplacesEverySecretOccurrence()
    {
        SecretMasker masker = new();
        masker.Add("hunter2");

        Assert.Equal("a •••• b •••• c", masker.Mask("a hunter2 b hunter2 c"));
    }

    [Fact]
    public void Mask_EmptySecretChangesNothing()
    {
        SecretMasker masker = new();
        masker.Add("");

        Assert.Equal("abc", masker.Mask("abc"));
    }

    [Fact]
    public void Mask_SecretInsideLongerWord()
    {
        SecretMasker masker = new();
        masker.Add("pw");

        Assert.Equal("••••d", masker.Mask("pwd"));
    }

    [Fact]
    public void Clear_StopsMasking()
    {
        SecretMasker masker = new();
        masker.Add("pw");
        masker.Clear();

        Assert.Equal("pw", masker.Mask("pw"));
    }

    [Fact]
    public void Mask_LongerSecretFirst()
    {
        SecretMasker masker = new();
        masker.Add("abc");
        masker.Add("abcdef");

        Assert.Equal("••••", masker.Mask("abcdef"));
    }
}
