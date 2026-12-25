#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif

[Setup]
AppId={{8E9F4E2B-7B1A-4E6B-9E3A-1D0E4C8A1002}
AppName=PC Optimizer
AppVersion={#AppVersion}
AppPublisher=DevSparks India
AppPublisherURL=https://github.com/nkdhawan76/pc-optimizer
AppSupportURL=https://github.com/nkdhawan76/pc-optimizer/issues
AppUpdatesURL=https://github.com/nkdhawan76/pc-optimizer/releases
LicenseFile=LICENSE-EULA.txt
SetupIconFile=..\src\PCOptimizer.UI\Assets\app.ico
DefaultDirName={autopf}\PC Optimizer
DefaultGroupName=PC Optimizer
DisableProgramGroupPage=yes
MinVersion=6.1sp1
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=output
OutputBaseFilename=PC-Optimizer-Setup-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\PCOptimizer.exe
#ifdef SignToolName
SignTool={#SignToolName}
SignedUninstaller=yes
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\src\PCOptimizer.UI\bin\x64\Release\PCOptimizer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\src\PCOptimizer.UI\bin\x64\Release\PCOptimizer.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\src\PCOptimizer.UI\bin\x64\Release\PCOptimizer.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\src\PCOptimizer.UI\bin\x64\Release\PCOptimizer.System.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\src\PCOptimizer.UI\bin\x64\Release\PCOptimizer.Infrastructure.dll"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\PC Optimizer"; Filename: "{app}\PCOptimizer.exe"
Name: "{group}\Uninstall PC Optimizer"; Filename: "{uninstallexe}"
Name: "{autodesktop}\PC Optimizer"; Filename: "{app}\PCOptimizer.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\PCOptimizer.exe"; Description: "{cm:LaunchProgram,PC Optimizer}"; Flags: nowait postinstall skipifsilent
