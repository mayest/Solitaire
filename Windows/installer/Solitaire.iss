#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef PublishDirectory
  #define PublishDirectory SourcePath + "..\publish\win-x64"
#endif
#ifndef InstallerOutput
  #define InstallerOutput SourcePath + "..\publish\installer"
#endif

[Setup]
AppId={{8B614563-C54E-407D-984C-85C5C8111614}
AppName=Solitaire
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
VersionInfoProductTextVersion={#AppVersion}
AppPublisher=mayest
AppPublisherURL=https://github.com/mayest/Solitaire
AppSupportURL=https://github.com/mayest/Solitaire/issues
AppUpdatesURL=https://github.com/mayest/Solitaire/releases
DefaultDirName={autopf}\Solitaire
DefaultGroupName=Solitaire
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#InstallerOutput}
OutputBaseFilename=Solitaire-{#AppVersion}-Windows-x64-Setup
SetupIconFile=..\src\Solitaire.Wpf\Solitaire.ico
UninstallDisplayIcon={app}\Solitaire.exe
LicenseFile=..\..\LICENSE
Compression=lzma2/normal
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
Uninstallable=yes
SetupLogging=yes

[Files]
Source: "{#PublishDirectory}\*"; DestDir: "{app}"; Excludes: "*.pdb,Solitaire.Wpf.*,Guide.json,custom-back.png,card-designs.json,session.json,playtest.json"; Flags: ignoreversion recursesubdirs createallsubdirs

Source: "..\..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE-Solitaire.txt"; Flags: ignoreversion

[Icons]
Name: "{group}\Solitaire"; Filename: "{app}\Solitaire.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\Solitaire.exe"; Description: "Launch Solitaire"; Flags: nowait postinstall skipifsilent

[InstallDelete]
Type: files; Name: "{app}\Guide.json"
Type: files; Name: "{app}\Solitaire.Wpf.exe"
Type: files; Name: "{app}\Solitaire.Wpf.dll"
Type: files; Name: "{app}\Solitaire.Wpf.pdb"
Type: files; Name: "{app}\Solitaire.Wpf.deps.json"
Type: files; Name: "{app}\Solitaire.Wpf.runtimeconfig.json"
; Replaces the old script-based installer. Saved games are outside this directory.
Type: files; Name: "{app}\Uninstall.ps1"

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  LegacyLocation: String;
begin
  if CurStep = ssPostInstall then
    if RegQueryStringValue(HKLM64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\SolitaireWindows', 'InstallLocation', LegacyLocation) then
      if CompareText(RemoveBackslashUnlessRoot(LegacyLocation), RemoveBackslashUnlessRoot(ExpandConstant('{app}'))) = 0 then
      begin
        DeleteFile(ExpandConstant('{autoprograms}\Solitaire.lnk'));
        RegDeleteKeyIncludingSubkeys(HKLM64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\SolitaireWindows');
      end;
end;
