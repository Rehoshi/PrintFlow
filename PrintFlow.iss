#define AppName "PrintFlow"
#define AppVersion "2.3.0"
#define AppExeName "PrintFlow.exe"

[Setup]
AppId={{8D1A8245-CF37-4AA8-9A62-F4989C1B5C0E}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=PrintFlow
DefaultDirName={localappdata}\Programs\PrintFlow
DefaultGroupName=PrintFlow
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=release
OutputBaseFilename=PrintFlow-{#AppVersion}-win-x64-Setup
SetupIconFile=assets\PrintFlow.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#AppExeName}
CloseApplications=yes
RestartApplications=no
SetupLogging=yes
InfoBeforeFile=release\PrintFlow-v{#AppVersion}-win-x64\使用说明.txt
VersionInfoVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoDescription=PrintFlow 批量打印助手安装程序

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: checkedonce

[Files]
Source: "release\PrintFlow-v{#AppVersion}-win-x64\PrintFlow.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "release\PrintFlow-v{#AppVersion}-win-x64\使用说明.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "release\PrintFlow-v{#AppVersion}-win-x64\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "third-party\*"; DestDir: "{app}\third-party"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\PrintFlow"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\PrintFlow"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch PrintFlow"; Flags: nowait postinstall skipifsilent
