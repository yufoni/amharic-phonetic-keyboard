; Inno Setup Script for Amharic Phonetic Keyboard
; Published by yefoni

#define MyAppName "Amharic Phonetic Keyboard"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "yefoni"
#define MyAppExeName "AmharicKeyboard.exe"
#define MyAppManualName "AmharicKeyboard_User_Manual.pdf"

[Setup]
AppId={{8C9E5A1F-4B27-4E6D-9B31-7A4D5F8E2C10}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\yefoni\Amharic Phonetic Keyboard
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=installer_output
OutputBaseFilename=AmharicKeyboard_Setup
SetupIconFile=src\AmharicKeyboard.App\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
AppMutex=Local\AmharicPhoneticKeyboard_SingleInstance_Mutex
CloseApplications=yes
DisableProgramGroupPage=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "startupicon"; Description: "Start {#MyAppName} automatically when Windows starts"; GroupDescription: "Startup:"; Flags: unchecked

[Files]
Source: "publish-net48\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish-net48\AmharicKeyboard.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish-net48\{#MyAppExeName}.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#MyAppManualName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\User Manual (PDF)"; Filename: "{app}\{#MyAppManualName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AmharicPhoneticKeyboard"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue; Tasks: startupicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\{#MyAppManualName}"; Description: "Open User Manual (PDF)"; Flags: shellexec postinstall skipifsilent
