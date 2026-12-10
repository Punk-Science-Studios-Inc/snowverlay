#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\artifacts\publish"
#endif
#ifndef InstallerDir
  #define InstallerDir "..\artifacts\installer"
#endif

[Setup]
AppId={{C1340344-4B36-4E1F-B3BE-44D7DDF0948F}
AppName=Snowverlay
AppVersion={#AppVersion}
AppPublisher=Punk Science Studios Inc.
AppPublisherURL=https://punkscience.ca
AppSupportURL=https://github.com/Punk-Science-Studios-Inc/snowverlay
AppCopyright=Copyright (C) 2026 Punk Science Studios Inc.
DefaultDirName={localappdata}\Programs\Snowverlay
DefaultGroupName=Snowverlay
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#InstallerDir}
OutputBaseFilename=Snowverlay-{#AppVersion}-windows-x64-setup
SetupIconFile=..\src\Snowverlay\Assets\snowverlay.ico
UninstallDisplayIcon={app}\Snowverlay.exe
LicenseFile=..\..\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
WizardImageFile=wizard-202.png,wizard-336.png,wizard-534.png
WizardSmallImageFile=wizard-small-58.png,wizard-small-97.png,wizard-small-159.png
WizardImageBackColor=$2A1A0B
DisableWelcomePage=no
CloseApplications=yes
RestartApplications=no
SetupMutex=Local\PunkScience.Snowverlay.Installer

[Messages]
WelcomeLabel1=Welcome to Snowverlay
WelcomeLabel2=A little winter for your Windows desktop, from punk.science.%n%nThis will install [name/ver] on your computer.

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Snowverlay"; Filename: "{app}\Snowverlay.exe"; Parameters: "--settings"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "Snowverlay"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\Snowverlay.exe"; Description: "Start Snowverlay"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\Snowverlay.exe"; Parameters: "--exit"; RunOnceId: "StopSnowverlay"; Flags: runhidden waituntilterminated skipifdoesntexist

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  Result := '';
  if FileExists(ExpandConstant('{app}\Snowverlay.exe')) then begin
    Exec(ExpandConstant('{app}\Snowverlay.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Sleep(1000);
  end;
end;
