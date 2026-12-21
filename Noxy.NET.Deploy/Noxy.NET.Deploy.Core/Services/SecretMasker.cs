namespace Noxy.NET.Deploy.Services;

// Holds the secrets of this session (the sudo password) and takes them out of any text that is shown or kept.
public class SecretMasker
{
    public const string Replacement = "••••";

    private readonly List<string> _secretList = [];

    public void Add(string secret)
    {
        if (secret.Length == 0 || _secretList.Contains(secret)) return;
        _secretList.Add(secret);
    }

    public void Remove(string secret) => _secretList.Remove(secret);

    public void Clear() => _secretList.Clear();

    public string Mask(string text)
    {
        // The longest first: a secret that is part of another must not leave the rest of the other showing.
        foreach (string secret in _secretList.OrderByDescending(s => s.Length)) text = text.Replace(secret, Replacement);
        return text;
    }
}
