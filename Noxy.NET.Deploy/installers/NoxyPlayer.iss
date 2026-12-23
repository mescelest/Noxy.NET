; The NoxyPlayer installer for Windows. Built by the PC app page of Noxy Deploy, which passes the published folder (SourceFolder), the version and the output folder.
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
AppId={{E22F53DF-3AC3-407A-8B2F-38BE004160A0}
AppName=NoxyPlayer
AppVersion={#AppVersion}
AppPublisher=Noxy
DefaultDirName={autopf}\NoxyPlayer
DefaultGroupName=NoxyPlayer
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputFolder}
OutputBaseFilename=NoxyPlayer-Setup
UninstallDisplayIcon={app}\NoxyPlayer.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; A running NoxyPlayer holds its files: setup offers to close it and starts it again afterwards.
CloseApplications=yes
RestartApplications=yes

[Files]
Source: "{#SourceFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\NoxyPlayer"; Filename: "{app}\NoxyPlayer.exe"
Name: "{autodesktop}\NoxyPlayer"; Filename: "{app}\NoxyPlayer.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\NoxyPlayer.exe"; Description: "Start NoxyPlayer"; Flags: nowait postinstall skipifsilent
