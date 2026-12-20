; The Windows installer for Tall Tales (Inno Setup 6). It packs the export in builds\windows into
; builds\TallTales-<version>-setup.exe. Built by installer.cmd, and by the release workflow on a tag:
;   iscc /DVersion=1.2.0 tools\installer\TallTales.iss
; Installs for the current user by default (no admin prompt), or for everyone if they choose.
; Saves live in the user's AppData, so uninstalling leaves them be.

#ifndef Version
  #define Version "0.0.0-dev"
#endif

[Setup]
; Keep the AppId: it's how Windows knows a new version replaces an old one.
AppId={{8B5FA748-6903-4150-8EF7-B9CF30E1F4CF}
AppName=Tall Tales
AppVersion={#Version}
AppVerName=Tall Tales {#Version}
DefaultDirName={autopf}\Tall Tales
DefaultGroupName=Tall Tales
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\builds
OutputBaseFilename=TallTales-{#Version}-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\TallTales.exe
UninstallDisplayName=Tall Tales

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
; The .NET files are replaced whole on an upgrade, so none from an older version linger.
Type: filesandordirs; Name: "{app}\data_TallTales_windows_x86_64"

[Files]
Source: "..\..\builds\windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Tall Tales"; Filename: "{app}\TallTales.exe"
Name: "{autodesktop}\Tall Tales"; Filename: "{app}\TallTales.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TallTales.exe"; Description: "{cm:LaunchProgram,Tall Tales}"; Flags: nowait postinstall skipifsilent
