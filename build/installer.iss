[Setup]
AppId={{877B3CDD-5FEC-4845-AA9B-2BB2E5907060}
AppName=Local Translate
AppVersion={#Version}
AppVerName=Local Translate {#Version}
AppPublisher=rfazmn
VersionInfoVersion={#Version}
DefaultDirName={autopf}\Local Translate
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
DisableProgramGroupPage=yes
DisableReadyPage=yes
CloseApplications=force
RestartApplications=no
SetupIconFile=..\src\LocalTranslate.App\Assets\app.ico
UninstallDisplayIcon={app}\LocalTranslate.exe
UninstallDisplayName=Local Translate
WizardStyle=modern dynamic
Compression=lzma2/max
SolidCompression=yes
OutputDir={#Output}
OutputBaseFilename=LocalTranslate-{#Version}-setup

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[CustomMessages]
en.DeleteData=Do you also want to delete your downloaded models and voices, settings, history and words?%n%nChoose No if you may install Local Translate again.
tr.DeleteData=İndirdiğiniz modeller ve sesler, ayarlarınız, geçmişiniz ve kelimeleriniz de silinsin mi?%n%nLocal Translate uygulamasını yeniden kurabilirseniz Hayır'ı seçin.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\Local Translate"; Filename: "{app}\LocalTranslate.exe"
Name: "{autodesktop}\Local Translate"; Filename: "{app}\LocalTranslate.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\LocalTranslate.exe"; Description: "{cm:LaunchProgram,Local Translate}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  ForceShutdown = 1;

function RmStartSession(var Session: Cardinal; Flags: Cardinal; Key: String): Cardinal;
  external 'RmStartSession@rstrtmgr.dll stdcall uninstallonly';
function RmRegisterResources(Session, FileCount: Cardinal; Files: TArrayOfString; AppCount: Cardinal; Apps: TArrayOfString; ServiceCount: Cardinal; Services: TArrayOfString): Cardinal;
  external 'RmRegisterResources@rstrtmgr.dll stdcall uninstallonly';
function RmShutdown(Session, Flags: Cardinal; Progress: TArrayOfString): Cardinal;
  external 'RmShutdown@rstrtmgr.dll stdcall uninstallonly';
function RmEndSession(Session: Cardinal): Cardinal;
  external 'RmEndSession@rstrtmgr.dll stdcall uninstallonly';

procedure CloseApp;
var
  Session: Cardinal;
  Files, None: TArrayOfString;
begin
  if RmStartSession(Session, 0, StringOfChar(#0, 64)) <> 0 then
    Exit;

  SetArrayLength(Files, 1);
  Files[0] := ExpandConstant('{app}\LocalTranslate.exe');
  if RmRegisterResources(Session, 1, Files, 0, None, 0, None) = 0 then
    RmShutdown(Session, ForceShutdown, None);

  RmEndSession(Session);
end;

procedure RemoveAutostart;
var
  Command: String;
begin
  if RegQueryStringValue(HKCU, RunKey, 'LocalTranslate', Command) and (Pos(Lowercase(ExpandConstant('{app}\')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKCU, RunKey, 'LocalTranslate');
end;

procedure OfferToDeleteData;
var
  Folder: String;
begin
  Folder := ExpandConstant('{localappdata}\LocalTranslate');
  if DirExists(Folder) and (SuppressibleMsgBox(CustomMessage('DeleteData'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    DelTree(Folder, True, True, True);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseApp;
    RemoveAutostart;
  end
  else if CurUninstallStep = usPostUninstall then
    OfferToDeleteData;
end;
