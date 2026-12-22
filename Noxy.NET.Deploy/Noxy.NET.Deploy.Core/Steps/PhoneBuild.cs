using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// What the steps of one phone build hand on to each other.
public class PhoneBuild(string keyFolder, PhoneToolFinders finders)
{
    public const string PublishFolderName = "phone-publish";
    public const string ApkName = "com.noxy.net.mediaplayer-Signed.apk";
    public const string KeystoreName = "noxyplayer.keystore";
    public const string PasswordName = "noxyplayer.password";
    public const string KeyAlias = "noxyplayer";

    public static string DefaultKeyFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".noxy", "android");

    // Both halves of the key: the store and its password.
    public static bool HasKey(string keyFolder) => File.Exists(Path.Combine(keyFolder, KeystoreName)) && File.Exists(Path.Combine(keyFolder, PasswordName));

    // A trailing backslash would escape the quote around the path when it is handed to dotnet.
    public string KeyFolder { get; } = keyFolder.TrimEnd('\\', '/');

    public PhoneToolFinders Finders { get; } = finders;
    public string Keystore => Path.Combine(KeyFolder, KeystoreName);
    public string PasswordFile => Path.Combine(KeyFolder, PasswordName);

    public string Keytool { get; set; } = string.Empty;
    public string Apksigner { get; set; } = string.Empty;

    // The SHA-1 of the signing key, as keytool prints it.
    public string Fingerprint { get; set; } = string.Empty;

    public static string PublishFolder(DeployContext context) => Path.Combine(context.Scratch, PublishFolderName);
    public static string Apk(DeployContext context) => Path.Combine(PublishFolder(context), ApkName);
}
