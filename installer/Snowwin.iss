#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\artifacts\publish"
#endif
#ifndef InstallerDir
  #define InstallerDir "..\artifacts\installer"
#endif

[Setup]
AppId={{649445C6-51DB-4F02-9486-466B3CA7C9AE}
AppName=Snowwin
AppVersion={#AppVersion}
AppPublisher=Punk Science Studios Inc.
DefaultDirName={localappdata}\Programs\Snowwin
DefaultGroupName=Snowwin
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#InstallerDir}
OutputBaseFilename=Snowwin-{#AppVersion}-windows-x64-setup
SetupIconFile=..\src\Snowwin\Assets\snowwin.ico
UninstallDisplayIcon={app}\Snowwin.exe
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
SetupMutex=Local\PunkScience.Snowwin.Installer

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Snowwin"; Filename: "{app}\Snowwin.exe"; Parameters: "--settings"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "Snowwin"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\Snowwin.exe"; Description: "Start Snowwin"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\Snowwin.exe"; Parameters: "--exit"; RunOnceId: "StopSnowwin"; Flags: runhidden waituntilterminated skipifdoesntexist

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\Snowwin.exe')) then begin
    Exec(ExpandConstant('{app}\Snowwin.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Sleep(1000);
  end;
end;
