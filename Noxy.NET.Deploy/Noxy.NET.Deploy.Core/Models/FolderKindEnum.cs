namespace Noxy.NET.Deploy.Models;

// The folders an action asks for on its card.
public enum FolderKindEnum
{
    // Where the PC app is installed.
    Install,

    // Where the built installer is put.
    Installer,

    // Where the built APK is put.
    Apk
}
