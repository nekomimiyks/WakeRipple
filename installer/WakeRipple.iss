[Setup]
AppId={{ec494224-6ff7-4f19-aa82-15b7db5119b8}
AppName={code:ProductTitle}
VersionInfoProductName=WakeRipple
VersionInfoDescription=WakeRipple Setup
AppVersion=0.23.0
AppPublisher=nekomimiyks
DefaultDirName={localappdata}\Programs\WakeRipple
DefaultGroupName={code:ProductTitle}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.19041
AppMutex=Local\TVSync55C745
SetupMutex=Local\WakeRipple.Setup
CloseApplications=no
UninstallDisplayIcon={app}\WakeRipple.exe
SetupIconFile=..\WakeRipple.ico
OutputDir=..\dist
OutputBaseFilename=WakeRipple-0.23.0-Setup
WizardStyle=modern
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "simplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "traditional"; MessagesFile: "compiler:Languages\ChineseTraditional.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "brazilian"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
english.LaunchQuestion=Do you want to start WakeRipple now?
japanese.LaunchQuestion=今すぐアプリを起動しますか？
korean.LaunchQuestion=지금 WakeRipple을 시작할까요?
simplified.LaunchQuestion=现在启动 WakeRipple 吗？
traditional.LaunchQuestion=要立即啟動 WakeRipple 嗎？
german.LaunchQuestion=Möchten Sie WakeRipple jetzt starten?
french.LaunchQuestion=Voulez-vous lancer WakeRipple maintenant ?
spanish.LaunchQuestion=¿Quieres iniciar WakeRipple ahora?
brazilian.LaunchQuestion=Deseja iniciar o WakeRipple agora?


[Files]
#ifndef WakeExecutable
#define WakeExecutable "..\WakeRipple23.exe"
#endif
Source: "{#WakeExecutable}"; DestDir: "{app}"; DestName: "WakeRipple.exe"; Flags: ignoreversion
[Icons]
Name: "{autodesktop}\{code:ProductTitle}"; Filename: "{app}\WakeRipple.exe"; WorkingDir: "{app}"; Check: ShouldCreateDesktopLink
Name: "{autoprograms}\{code:ProductTitle}"; Filename: "{app}\WakeRipple.exe"
[Run]
Filename: "{app}\WakeRipple.exe"; Description: "{cm:LaunchQuestion}"; Flags: postinstall nowait skipifsilent

[Code]
var
  CreateDesktopLink: Boolean;
  PreviousTitle: String;

function WindowsUILanguage: Word;
  external 'GetUserDefaultUILanguage@kernel32.dll stdcall';

function ProductTitle(Param: String): String;
var
  Lang: Word;
begin
  Lang := WindowsUILanguage;
  case Lang and $3FF of
    $11: Result := 'WakeRipple – テレビの自動電源連動';
    $12: Result := 'WakeRipple – TV 전원 자동 연동';
    $04: if (Lang = $0404) or (Lang = $0C04) or (Lang = $1404) or (Lang = $7C04) then
           Result := 'WakeRipple – 電視電源自動連動'
         else Result := 'WakeRipple – 电视电源自动联动';
    $07: Result := 'WakeRipple – TV automatisch ein- und ausschalten';
    $0C: Result := 'WakeRipple – Synchronisation de l’alimentation TV';
    $0A: Result := 'WakeRipple – Encendido y apagado automático del TV';
    $16: Result := 'WakeRipple – Liga e desliga automático da TV';
  else Result := 'WakeRipple – Automatic TV Power Sync';
  end;
end;

function ShouldCreateDesktopLink: Boolean;
begin
  Result := CreateDesktopLink;
end;

function OwnLink(Path: String): Boolean;
var
  Shell, Link: Variant;
begin
  Result := False;
  if not FileExists(Path) then Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(Path);
    Result := (CompareText(Link.TargetPath, ExpandConstant('{app}\WakeRipple.exe')) = 0) and
              (Link.Arguments = '');
  except
    Log('Could not verify shortcut ' + Path);
  end;
end;

procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, 'ShortcutTitle', ProductTitle(''));
end;

procedure CheckInstall;
begin
  { Check before [Files] replaces the executable, including on silent upgrades. }
  PreviousTitle := GetPreviousData('ShortcutTitle', 'WakeRipple');
  if (ExtractFileName(PreviousTitle) <> PreviousTitle) or
     (Pos('WakeRipple – ', PreviousTitle) <> 1) then
    PreviousTitle := 'WakeRipple';
  CreateDesktopLink :=
    not RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{ec494224-6ff7-4f19-aa82-15b7db5119b8}_is1') and
    not FileExists(ExpandConstant('{app}\WakeRipple.exe')) and
    not FileExists(ExpandConstant('{autodesktop}\WakeRipple.lnk')) and
    not FileExists(ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk'));
end;

procedure MigrateLinks;
var
  OldDesktop, NewDesktop, OldStart: String;
begin
  OldDesktop := ExpandConstant('{autodesktop}\') + PreviousTitle + '.lnk';
  NewDesktop := ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk');
  OldStart := ExpandConstant('{autoprograms}\') + PreviousTitle + '.lnk';
  if (PreviousTitle <> ProductTitle('')) and OwnLink(OldStart) and OwnLink(ExpandConstant('{autoprograms}\{code:ProductTitle}.lnk')) then
    DeleteFile(OldStart);
  if OwnLink(OldDesktop) and not FileExists(NewDesktop) then
    RenameFile(OldDesktop, NewDesktop);
end;

procedure RemoveMigratedLink;
var
  Path: String;
begin
  Path := ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk');
  if OwnLink(Path) then DeleteFile(Path);
end;


procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
  Key: String;
begin
  if CurUninstallStep = usUninstall then RemoveMigratedLink;
  Key := 'Software\Microsoft\Windows\CurrentVersion\Run';
  if CurUninstallStep = usUninstall then
    if RegQueryStringValue(HKCU, Key, 'TVSync', Command) then
      if CompareText(Command, ExpandConstant('"{app}\WakeRipple.exe" /boot')) = 0 then
        RegDeleteValue(HKCU, Key, 'TVSync');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then CheckInstall;
  if CurStep = ssPostInstall then MigrateLinks;
end;
