; MahmutCandan PC Care PRO - installer (Inno Setup 6)
; Build: ISCC.exe /DAppVer=2.0.0-alpha.2 /DSrc=<folder with MCPCCarePro.exe> /O<output folder> setup.iss
#ifndef AppVer
  #define AppVer "2.0.0"
#endif
#ifndef Src
  #define Src "..\..\out-sc"
#endif

[Setup]
AppId={{B7C1E6E2-5A0F-4C6B-9B55-6D1E0A2C7F10}
AppName=MahmutCandan PC Care PRO
AppVersion={#AppVer}
AppPublisher=Mahmut Candan
AppCopyright=MahmutCandan (c) 2026
DefaultDirName={autopf}\MahmutCandan PC Care PRO
DefaultGroupName=MahmutCandan PC Care PRO
DisableProgramGroupPage=yes
; Per-user install by default: no administrator rights needed. The user may choose "all users".
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=MC-PC-Care-PRO-{#AppVer}-setup-win-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\PcCare.App\app.ico
UninstallDisplayIcon={app}\MCPCCarePro.exe
UninstallDisplayName=MahmutCandan PC Care PRO
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#Src}\MCPCCarePro.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\MahmutCandan PC Care PRO"; Filename: "{app}\MCPCCarePro.exe"
Name: "{autodesktop}\MahmutCandan PC Care PRO"; Filename: "{app}\MCPCCarePro.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\MCPCCarePro.exe"; Description: "{cm:LaunchProgram,MahmutCandan PC Care PRO}"; Flags: nowait postinstall skipifsilent

; Uninstall removes only the program files. Settings in %LOCALAPPDATA% and any exported reports are left alone.
