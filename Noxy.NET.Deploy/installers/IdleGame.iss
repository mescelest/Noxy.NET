; The IdleGame installer for Windows. Built by Noxy Deploy (the IdleGame PC app), which passes the published folder (SourceFolder), the version and the output folder.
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
AppId={{C659FA47-CDA0-4B03-807A-D54EFA1CB0F6}
AppName=IdleGame
AppVersion={#AppVersion}
AppPublisher=Noxy
DefaultDirName={autopf}\IdleGame
DefaultGroupName=IdleGame
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputFolder}
OutputBaseFilename=IdleGame-Setup
UninstallDisplayIcon={app}\IdleGame.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; A running IdleGame holds its files: setup offers to close it and starts it again afterwards.
CloseApplications=yes
RestartApplications=yes

[Files]
Source: "{#SourceFolder}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\IdleGame"; Filename: "{app}\IdleGame.exe"
Name: "{autodesktop}\IdleGame"; Filename: "{app}\IdleGame.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\IdleGame.exe"; Description: "Start IdleGame"; Flags: nowait postinstall skipifsilent
