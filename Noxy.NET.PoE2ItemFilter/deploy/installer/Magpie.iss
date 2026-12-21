; The Magpie installer for Windows. Built by Noxy Deploy (the Magpie PC app), which passes the published folder (SourceFolder), the version and the output folder.
; Installs for the current user only (no admin rights) and shows up in Apps & Features, where it is uninstalled. The app's own data lives in the user profile and is left alone.

#ifndef SourceFolder
  #error SourceFolder is not set: build this with Noxy Deploy.
#endif
#ifndef AppVersion
  #define AppVersion "1.0"
#endif
#ifndef OutputFolder
  #define OutputFolder "."
#endif

[Setup]
; Keeps one install for every version: a new setup replaces the old one. Never change it.
AppId={{6B0E5F0A-3C58-4F5B-9B6E-2F1D7C94A8E3}
AppName=Magpie
AppVersion={#AppVersion}
AppPublisher=Noxy
DefaultDirName={autopf}\Magpie
DefaultGroupName=Magpie
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputFolder}
OutputBaseFilename=Magpie-Setup
UninstallDisplayIcon={app}\Magpie.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; A running Magpie holds its files: setup offers to close it and starts it again afterwards.
CloseApplications=yes
RestartApplications=yes

[Files]
Source: "{#SourceFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Magpie"; Filename: "{app}\Magpie.exe"
Name: "{autodesktop}\Magpie"; Filename: "{app}\Magpie.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\Magpie.exe"; Description: "Start Magpie"; Flags: nowait postinstall skipifsilent
