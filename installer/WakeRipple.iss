[Setup]
AppId={{ec494224-6ff7-4f19-aa82-15b7db5119b8}
AppName=WakeRipple
AppVersion=0.17.0
AppPublisher=nekomimiyks
DefaultDirName={localappdata}\Programs\WakeRipple
DefaultGroupName=WakeRipple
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
OutputBaseFilename=WakeRipple-0.17.0-Setup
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
english.LaunchFailed=Could not start WakeRipple. Open it from the Start menu.
japanese.LaunchFailed=WakeRippleを起動できませんでした。スタートメニューから起動してください。
korean.LaunchFailed=WakeRipple을 시작할 수 없습니다. 시작 메뉴에서 열어 주세요.
simplified.LaunchFailed=无法启动 WakeRipple。请从开始菜单打开。
traditional.LaunchFailed=無法啟動 WakeRipple。請從開始功能表開啟。
german.LaunchFailed=WakeRipple konnte nicht gestartet werden. Öffnen Sie die App über das Startmenü.
french.LaunchFailed=Impossible de lancer WakeRipple. Ouvrez l’application depuis le menu Démarrer.
spanish.LaunchFailed=No se pudo iniciar WakeRipple. Ábrelo desde el menú Inicio.
brazilian.LaunchFailed=Não foi possível iniciar o WakeRipple. Abra o aplicativo pelo menu Iniciar.


[Files]
Source: "..\WakeRipple17.exe"; DestDir: "{app}"; DestName: "WakeRipple.exe"; Flags: ignoreversion
[Icons]
Name: "{autoprograms}\WakeRipple"; Filename: "{app}\WakeRipple.exe"
[Run]
Filename: "{app}\WakeRipple.exe"; Description: "{cm:LaunchQuestion}"; Flags: postinstall nowait skipifsilent
