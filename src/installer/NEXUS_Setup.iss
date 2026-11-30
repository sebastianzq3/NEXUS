; =============================================================================
; Script de Instalador Inno Setup (6 o 7) para NEXUS
; Autor: Sebastián Zubieta Quiroga
; =============================================================================

#define MyAppName "NEXUS"
#define MyAppVersion "2.0.0"
#define MyAppPublisher "Sebastián Zubieta Quiroga"
#define MyAppExeName "NEXUS.exe"

[Setup]
AppId={{8E9A3F42-5C21-4B8E-9D1A-6F3B2026NEXU}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
; Permite instalar solo para el usuario actual en equipos sin cuenta administradora.
PrivilegesRequiredOverridesAllowed=dialog commandline
; Pide cerrar el juego antes de actualizarlo (mismo nombre que en Program.cs).
AppMutex=NEXUS-Simulador
MinVersion=10.0
OutputDir=output
OutputBaseFilename=NEXUS_Setup_v{#MyAppVersion}
SetupIconFile=..\NEXUS.UI\Assets\nexus_icon.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName} {#MyAppVersion}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Assets\nexus_icon.ico"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\Assets\nexus_icon.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent