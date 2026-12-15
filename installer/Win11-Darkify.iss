#ifndef SourceDir
  #define SourceDir "..\publish\win-x64"
#endif

[Setup]
AppId={{A7B2D3E4-91C6-4F70-8A21-5D3C9E6B1024}
AppName=Win11 Darkify
AppVersion=1.0.0
AppPublisher=Win11 Darkify Project
DefaultDirName={localappdata}\Programs\Win11 Darkify
DefaultGroupName=Win11 Darkify
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\artifacts
OutputBaseFilename=Win11-Darkify-Setup-1.0.0
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=Win11 Darkify

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Win11 Darkify"; Filename: "{app}\Darkify.exe"

[Run]
Filename: "{app}\Darkify.exe"; Description: "Launch Win11 Darkify"; Flags: postinstall nowait skipifsilent
