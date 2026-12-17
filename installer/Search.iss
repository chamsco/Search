; Inno Setup script for Search for Windows. Built by CI (.github/workflows/windows.yml).
; Per-user install: no administrator prompt, as the Mac app needs none.
#define AppName "Search"
#ifndef AppVersion
  #define AppVersion "1.0.19"
#endif
#ifndef SourceDir
  #define SourceDir "..\out\win-x64"
#endif

[Setup]
AppId={{6C1F3E0B-6E5B-4C8D-9F43-5B2B7D8C1A19}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Search for Windows contributors
DefaultDirName={localappdata}\Programs\Search
DefaultGroupName=Search
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputBaseFilename=Search-Setup-{#AppVersion}-x64
OutputDir=..\out
SetupIconFile=..\src\Search.App\Assets\Search.ico
UninstallDisplayIcon={app}\Search.exe
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
VersionInfoVersion={#AppVersion}
; An update run by Search itself (/VERYSILENT) closes the running copy first.
CloseApplications=force
RestartApplications=no
; search-cli (docs/CLI.md) goes on this user's PATH, so an agent can run it from any terminal.
ChangesEnvironment=yes

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Search"; Filename: "{app}\Search.exe"
Name: "{autodesktop}\Search"; Filename: "{app}\Search.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

; Registers Search as a browser Windows can offer under Settings > Apps > Default apps.
[Registry]
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search"; ValueType: string; ValueName: ""; ValueData: "Search"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Search.exe,0"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Search.exe"""
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Search"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "A browser with nothing in the way."
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\Capabilities\URLAssociations"; ValueType: string; ValueName: "http"; ValueData: "SearchHTML"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\Capabilities\URLAssociations"; ValueType: string; ValueName: "https"; ValueData: "SearchHTML"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\Capabilities\FileAssociations"; ValueType: string; ValueName: ".html"; ValueData: "SearchHTML"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\Capabilities\FileAssociations"; ValueType: string; ValueName: ".htm"; ValueData: "SearchHTML"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Search\Capabilities\FileAssociations"; ValueType: string; ValueName: ".pdf"; ValueData: "SearchHTML"
Root: HKCU; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "Search"; ValueData: "Software\Clients\StartMenuInternet\Search\Capabilities"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Classes\SearchHTML"; ValueType: string; ValueName: ""; ValueData: "Search Document"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\SearchHTML\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Search.exe,0"
Root: HKCU; Subkey: "Environment"; ValueType: expandsz; ValueName: "Path"; ValueData: "{olddata};{app}"; Check: NeedsAddPath(ExpandConstant('{app}'))
Root: HKCU; Subkey: "Software\Classes\SearchHTML\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Search.exe"" ""%1"""

[Run]
Filename: "{app}\Search.exe"; Description: "Open Search"; Flags: nowait postinstall skipifsilent
; After an in-app update, Search opens again by itself.
Filename: "{app}\Search.exe"; Flags: nowait runasoriginaluser; Check: WizardSilent

[Code]
// search-cli: the install folder on the user's PATH once, and off it again on uninstall.
function NeedsAddPath(Dir: string): Boolean;
var
  Paths: string;
begin
  if not RegQueryStringValue(HKEY_CURRENT_USER, 'Environment', 'Path', Paths) then
  begin
    Result := True;
    exit;
  end;
  Result := Pos(';' + Uppercase(Dir) + ';', ';' + Uppercase(Paths) + ';') = 0;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Paths, Dir: string;
  P: Integer;
begin
  if CurUninstallStep <> usPostUninstall then exit;
  if not RegQueryStringValue(HKEY_CURRENT_USER, 'Environment', 'Path', Paths) then exit;
  Dir := ExpandConstant('{app}');
  P := Pos(';' + Uppercase(Dir) + ';', ';' + Uppercase(Paths) + ';');
  if P = 0 then exit;
  // P counts from the ';' added in front: the folder starts at P in Paths, with its ';' before it (or after, when first).
  if P = 1 then Delete(Paths, 1, Length(Dir) + 1) else Delete(Paths, P - 1, Length(Dir) + 1);
  RegWriteExpandStringValue(HKEY_CURRENT_USER, 'Environment', 'Path', Paths);
end;
