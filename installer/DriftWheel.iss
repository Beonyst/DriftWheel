[Setup]
AppId=Beonyst.DriftWheel
AppName=DriftWheel
AppVersion=1.0.2
VersionInfoVersion=1.0.2.0
AppPublisher=Beonyst
AppPublisherURL=https://github.com/Beonyst/DriftWheel
AppSupportURL=https://github.com/Beonyst/DriftWheel/issues
DefaultDirName={localappdata}\Programs\DriftWheel
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0
WizardStyle=modern
WizardSizePercent=112
DisableDirPage=no
DisableProgramGroupPage=yes
AllowNoIcons=yes
AllowUNCPath=no
AllowRootDirectory=no
LicenseFile=Privacy.txt
OutputDir=..\dist\setup
OutputBaseFilename=DriftWheel-Setup-x64
SetupIconFile=..\Windows\DriftWheel.ico
Compression=lzma2/fast
SolidCompression=yes
UninstallDisplayIcon={app}\DriftWheel.exe
SetupMutex=Beonyst.DriftWheel.Setup
RestartApplications=no

[Languages]
Name: russian; MessagesFile: "compiler:Languages\Russian.isl"
Name: english; MessagesFile: "compiler:Default.isl"

[Messages]
russian.WizardLicense=Политика конфиденциальности
russian.LicenseLabel=Плавная прокрутка для Windows 10/11 x64
russian.LicenseLabel3=Ознакомьтесь с политикой конфиденциальности и изменениями в Windows.
russian.FinishedLabel=DriftWheel установлен. Дважды щёлкните значок в области уведомлений, чтобы настроить прокрутку. Ctrl+Alt+P включает и выключает паузу.
english.WizardLicense=Privacy policy
english.LicenseLabel3=Review the privacy policy and changes to Windows.
english.FinishedLabel=Double-click the DriftWheel tray icon to edit scrolling settings. Press Ctrl+Alt+P to pause or resume.

[CustomMessages]
russian.StartAtLogin=Запускать DriftWheel при входе в Windows
english.StartAtLogin=Start DriftWheel when I sign in to Windows

[Tasks]
Name: autostart; Description: "{cm:StartAtLogin}"
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "..\dist\setup\payload\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "..\LICENSE.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "Privacy.txt"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
Type: files; Name: "{userstartup}\DriftWheel.lnk"; Tasks: not autostart

[Icons]
Name: "{userstartup}\DriftWheel"; Filename: "{app}\DriftWheel.exe"; WorkingDir: "{app}"; Tasks: autostart
Name: "{userprograms}\DriftWheel"; Filename: "{app}\DriftWheel.exe"
Name: "{userdesktop}\DriftWheel"; Filename: "{app}\DriftWheel.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\DriftWheel.exe"; Description: "{cm:LaunchProgram,DriftWheel}"; Flags: nowait postinstall skipifsilent
