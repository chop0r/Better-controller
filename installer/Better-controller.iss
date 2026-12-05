#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\bin\installer-app"
#endif
[Setup]
AppId={{1A0BDE3E-660B-43F8-8866-21EEBDC676AB}
AppName=Better-controller
AppVersion={#AppVersion}
AppPublisher=chop0r
AppPublisherURL=https://github.com/chop0r/Better-controller
AppSupportURL=https://github.com/chop0r/Better-controller/issues
DefaultDirName={localappdata}\Programs\Better-controller
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
DisableProgramGroupPage=yes
AppMutex=Local\Better-controller
SetupIconFile=..\Assets\Better-controller.ico
UninstallDisplayIcon={app}\Better-controller.exe
OutputDir=..\bin\installer
OutputBaseFilename=Better-controller-{#AppVersion}-win-x64-Setup
WizardStyle=modern
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Better-controller"; Filename: "{app}\Better-controller.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Better-controller"; Filename: "{app}\Better-controller.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\Better-controller.exe"; Description: "{cm:LaunchProgram,better-controller}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent unchecked

[Code]
procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  RunKey, Current: String;
begin
  RunKey := 'Software\Microsoft\Windows\CurrentVersion\Run';
  if (Step = usUninstall) and RegQueryStringValue(HKCU, RunKey, 'Better-controller', Current) then
    if CompareText(Current, '"' + ExpandConstant('{app}\Better-controller.exe') + '" --minimized') = 0 then
      RegDeleteValue(HKCU, RunKey, 'Better-controller');
end;
