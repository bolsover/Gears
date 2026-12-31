#ifndef Configuration
  #error Configuration must be provided by the GearsInstaller project.
#endif
#ifndef AppVersion
  #error AppVersion must be provided by the GearsInstaller project.
#endif
#define MinAlibreBuild 29100

[Setup]
AppId={{05A0F2F2-61D4-48B3-A737-BD23152F6FFF}
AppName=Gears for Alibre Design
AppVersion={#AppVersion}
AppPublisher=David Bolsover
AppCopyright=Copyright © 2026 David Bolsover 
DefaultDirName={commonappdata}\Alibre AddOns\GearsAddOn
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
OutputDir=bin\{#Configuration}
OutputBaseFilename=GearsInstaller
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
VersionInfoVersion={#AppVersion}.0
UninstallDisplayName=Gears for Alibre Design

[Files]
Source: "..\GearsAddOn\bin\{#Configuration}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb,*.xml,Install-GearsAddOn.ps1,AlibreAddOn.dll,AlibreX.dll"

[Registry]
Root: HKLM64; Subkey: "SOFTWARE\Alibre Design Add-Ons"; ValueType: string; ValueName: "{{05A0F2F2-61D4-48B3-A737-BD23152F6FFF}"; ValueData: "{app}"; Flags: uninsdeletevalue

[Code]
function IsDotNet481Installed: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 533320);
end;

function IsAlibreRunning: Boolean;
var
  ExitCode: Integer;
begin
  if not Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'), '-NoProfile -NonInteractive -Command "if (Get-Process -Name ''Alibre Design'' -ErrorAction SilentlyContinue) { exit 1 } else { exit 0 }"', '', SW_HIDE, ewWaitUntilTerminated, ExitCode) then
    Result := True
  else
    Result := ExitCode <> 0;
end;

function GetAlibreInstallDirectory: String;
var
  Subkeys: TArrayOfString;
  I: Integer;
  DisplayName: String;
  InstallLocation: String;
begin
  Result := ExpandConstant('{autopf}\Alibre Design');
  if not RegGetSubkeyNames(HKLM64, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall', Subkeys) then
    Exit;

  for I := 0 to GetArrayLength(Subkeys) - 1 do
  begin
    if RegQueryStringValue(HKLM64, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\' + Subkeys[I], 'DisplayName', DisplayName) and
       (Pos('Alibre Design', DisplayName) > 0) and
       RegQueryStringValue(HKLM64, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\' + Subkeys[I], 'InstallLocation', InstallLocation) and
       (InstallLocation <> '') then
    begin
      Result := RemoveBackslashUnlessRoot(InstallLocation);
      Exit;
    end;
  end;
end;

function GetAlibreBuild(var Build: Integer): Boolean;
var
  VersionString: String;
  ExecutablePath: String;
  DotPosition: Integer;
  I: Integer;
  BuildString: String;
begin
  ExecutablePath := AddBackslash(GetAlibreInstallDirectory) + 'Alibre Design.exe';
  Result := GetVersionNumbersString(ExecutablePath, VersionString);
  if not Result then
    Exit;

  DotPosition := 0;
  for I := 1 to Length(VersionString) do
    if VersionString[I] = '.' then
      DotPosition := I;
  if DotPosition = 0 then
  begin
    Result := False;
    Exit;
  end;

  BuildString := Copy(VersionString, DotPosition + 1, Length(VersionString) - DotPosition);
  Build := StrToIntDef(BuildString, -1);
  Result := Build >= 0;
end;

function InitializeSetup: Boolean;
var
  AlibreBuild: Integer;
  WarningMessage: String;
begin
  Result := False;
  WarningMessage := '';
  if not IsDotNet481Installed then
  begin
    MsgBox('.NET Framework 4.8.1 or later is required. Install it before installing Gears.', mbError, MB_OK);
    Exit;
  end;

  if not GetAlibreBuild(AlibreBuild) then
    WarningMessage := 'The Alibre Design installation or build number could not be detected. Gears requires Alibre build {#MinAlibreBuild} or later.'
  else if AlibreBuild < {#MinAlibreBuild} then
    WarningMessage := Format('Alibre Design build %d was detected. Gears requires build {#MinAlibreBuild} or later.', [AlibreBuild]);

  if WarningMessage <> '' then
    if MsgBox(WarningMessage + #13#10#13#10 + 'Continue with installation?', mbConfirmation, MB_YESNO) <> IDYES then
      Exit;

  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if IsAlibreRunning then
    Result := 'Close Alibre Design before installing Gears, then click Next to try again.';
end;

function InitializeUninstall: Boolean;
begin
  Result := True;
  if IsAlibreRunning then
  begin
    MsgBox('Close Alibre Design before uninstalling Gears, then run the uninstaller again.', mbError, MB_OK);
    Result := False;
  end;
end;
