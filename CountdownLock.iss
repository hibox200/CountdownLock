#define MyAppName "倒计时锁定"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "hibox200"
#define MyAppExeName "倒计时锁定.exe"

[Setup]
AppId={{677BB7BF-D6D7-469B-9E41-88DED7C7D43F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\CountdownLock
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir={#SourcePath}
OutputBaseFilename=倒计时锁定_安装包_v1.0.0
SetupIconFile={#SourcePath}\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
MinVersion=10.0
ArchitecturesInstallIn64BitMode=x64compatible
VersionInfoVersion=1.0.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} 安装程序
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion=1.0.0.0
CloseApplications=no
RestartApplications=no

[Languages]
Name: "chinesesimp"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务："; Flags: checkedonce

[Files]
Source: "{#SourcePath}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\app.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\InstallTasks.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\RemoveTasks.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\CountdownLock.cs"; DestDir: "{app}\source"; Flags: ignoreversion
Source: "{#SourcePath}\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\app.ico"; WorkingDir: "{app}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\app.ico"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{#MyAppExeName}"; ValueType: string; ValueData: "{app}\{#MyAppExeName}"; Flags: uninsdeletekey
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{#MyAppExeName}"; ValueType: string; ValueName: "Path"; ValueData: "{app}"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\CountdownLock"; Flags: deletekey uninsdeletekey

[InstallDelete]
Type: files; Name: "{app}\uninstall.ps1"
Type: files; Name: "{userdesktop}\倒计时锁定.lnk"

[Run]
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\InstallTasks.ps1"""; WorkingDir: "{app}"; Flags: runhidden waituntilterminated; StatusMsg: "正在配置登录和远程解锁自动启动..."
Filename: "{app}\{#MyAppExeName}"; Description: "运行 {#MyAppName}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[UninstallRun]
Filename: "taskkill.exe"; Parameters: "/F /T /IM {#MyAppExeName}"; Flags: runhidden waituntilterminated; RunOnceId: "StopCountdownLock"
Filename: "schtasks.exe"; Parameters: "/Delete /TN CountdownLock /F"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveCountdownLockTask"

[UninstallDelete]
Type: files; Name: "{userappdata}\CountdownLock\config.dat"
Type: dirifempty; Name: "{userappdata}\CountdownLock"
Type: dirifempty; Name: "{app}\source"
Type: dirifempty; Name: "{app}"

[Code]
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
begin
  Exec('taskkill.exe', '/F /T /IM {#MyAppExeName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Result := True;
end;
