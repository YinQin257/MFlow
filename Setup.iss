[Setup]
AppId=M78Flow.Desktop
AppName=MFlow
AppVersion=5.1.0
DefaultDirName={autopf}\MFlow
DefaultGroupName=MFlow
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline
SetupIconFile=Flow.ico
UninstallDisplayIcon={app}\MFlow.exe
OutputDir=dist
OutputBaseFilename=MFlow-5.1.0-Setup-x64
WizardStyle=modern
Compression=lzma2/fast
SolidCompression=yes
[Languages]
Name: "zh"; MessagesFile: "ChineseSimplified.isl"
[Tasks]
Name: desktop; Description: "创建桌面快捷方式"
[Files]
Source: "build\MFlow.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "build\verge-mihomo.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "rules.yaml"; DestDir: "{app}"; Flags: onlyifdoesntexist
Source: "Codex-CLI.cmd"; DestDir: "{app}"
Source: "Mihomo-LICENSE.txt"; DestDir: "{app}"
Source: "README.md"; DestDir: "{app}"
[Icons]
Name: "{group}\MFlow"; Filename: "{app}\MFlow.exe"
Name: "{autodesktop}\MFlow"; Filename: "{app}\MFlow.exe"; Tasks: desktop
[Run]
Filename: "{app}\MFlow.exe"; Description: "启动 MFlow（请先退出旧版）"; Flags: postinstall nowait skipifsilent unchecked


