; SATW 2.0 - Kich ban Inno Setup dong goi bo cai dat x64
#ifndef SourceDir
  #define SourceDir "..\dist\SATW-2.0-win-x64"
#endif

[Setup]
AppId={{8F3B6D4E-4A2C-4F1D-9E7A-2B5C8D1F2026}
AppName=SATW 2.0 - Trợ lý tự động hóa máy tính
AppVersion=2.0.0
AppPublisher=SATW Project
DefaultDirName={autopf}\SATW 2.0
DefaultGroupName=SATW 2.0 - Trợ lý tự động hóa máy tính
AllowNoIcons=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist\installer
OutputBaseFilename=SATW-2.0-Setup-win-x64
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Tạo biểu tượng trên màn hình Desktop"; GroupDescription: "Biểu tượng bổ sung:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\Automation.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\Automation.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\database\*"; DestDir: "{app}\database"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\SATW 2.0 - Trợ lý tự động hóa máy tính"; Filename: "{app}\Automation.exe"
Name: "{autodesktop}\SATW 2.0 - Trợ lý tự động hóa máy tính"; Filename: "{app}\Automation.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Automation.exe"; Description: "Khởi chạy SATW 2.0 - Trợ lý tự động hóa máy tính"; Flags: nowait postinstall skipifsilent
