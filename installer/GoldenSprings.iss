; Inno Setup script. The version is passed in by the build: ISCC /DAppVersion=0.1
#ifndef AppVersion
  #define AppVersion "0.0"
#endif

[Setup]
AppId={{6F0B2C54-3D1A-4E7B-9C58-2A7E41D0B9A3}
AppName=Golden Springs
AppVersion={#AppVersion}
AppPublisher=LittleBird319
DefaultDirName={autopf}\Golden Springs
DefaultGroupName=Golden Springs
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=GoldenSprings-Setup
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\GoldenSprings.exe

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Golden Springs"; Filename: "{app}\GoldenSprings.exe"
Name: "{autodesktop}\Golden Springs"; Filename: "{app}\GoldenSprings.exe"

[Run]
; Normal install: offer to start the game at the end.
Filename: "{app}\GoldenSprings.exe"; Description: "Start Golden Springs"; Flags: nowait postinstall skipifsilent
; Silent install (the in-game update): reopen the game by itself when finished.
Filename: "{app}\GoldenSprings.exe"; Flags: nowait runasoriginaluser; Check: WizardSilent
