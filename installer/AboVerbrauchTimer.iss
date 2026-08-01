; ---------------------------------------------------------------------------
;  Setup fuer "Abo Verbrauch Timer"
;
;  Bewusst schlank gehalten: Das Programm ist eine einzelne EXE ohne
;  Abhaengigkeiten. Das Setup legt sie ab, macht einen Startmenue-Eintrag und
;  traegt sich sauber in die Windows-Deinstallation ein. Mehr braucht es nicht.
;
;  Es wird OHNE Administratorrechte in das Benutzerprofil installiert. Das
;  erspart die Rueckfrage der Benutzerkontensteuerung und ist fuer ein Werkzeug
;  dieser Groesse angemessen.
;
;  Bauen:  release.ps1 uebernimmt das, oder von Hand:
;    "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" installer\AboVerbrauchTimer.iss
; ---------------------------------------------------------------------------

#define AppName        "Abo Verbrauch Timer"
#define AppVersion     "1.0.0"
#define AppPublisher   "Let's Do. - Inh. Peter Seidl"
#define AppURL         "https://lets-do.media"
#define AppExe         "AboVerbrauchTimer.exe"

[Setup]
AppId={{A7F3C1E2-5B94-4D6A-9C31-8E2D4F7B0A15}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
AppUpdatesURL={#AppURL}
VersionInfoVersion={#AppVersion}
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} Setup
VersionInfoCopyright=Copyright (c) 2026 {#AppPublisher}

; Ohne Administratorrechte ins Benutzerprofil - keine UAC-Rueckfrage
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
AllowNoIcons=yes

OutputDir=..\release
OutputBaseFilename=AboVerbrauchTimer-{#AppVersion}-Setup
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}

Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=

; Laeuft das Widget noch, wird es vor dem Ersetzen der Datei beendet.
CloseApplications=yes
RestartApplications=no

LicenseFile=..\LICENSE

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
de.AutostartTask=Beim Anmelden an Windows automatisch starten
en.AutostartTask=Start automatically when you sign in to Windows
ru.AutostartTask=Запускать автоматически при входе в Windows
es.AutostartTask=Iniciar automáticamente al iniciar sesión en Windows

de.LaunchApp=%1 jetzt starten
en.LaunchApp=Launch %1
ru.LaunchApp=Запустить %1
es.LaunchApp=Iniciar %1

de.RemoveSettings=Einstellungen ebenfalls entfernen
en.RemoveSettings=Remove settings as well
ru.RemoveSettings=Также удалить настройки
es.RemoveSettings=Eliminar también la configuración

de.RemoveSettingsPrompt=Sollen die gespeicherten Einstellungen (Zyklus, Puffer, Fensterposition) ebenfalls geloescht werden?
en.RemoveSettingsPrompt=Should the saved settings (cycle, buffer, window position) be deleted as well?
ru.RemoveSettingsPrompt=Удалить также сохранённые настройки (цикл, резерв, положение окна)?
es.RemoveSettingsPrompt=¿Eliminar también la configuración guardada (ciclo, reserva, posición de la ventana)?

[Tasks]
Name: "autostart"; Description: "{cm:AutostartTask}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\AboVerbrauchTimer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE";              DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\TRADEMARK.md";         DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md";            DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{userstartup}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchApp,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{userstartup}\{#AppName}.lnk"

[Code]
// Der Autostart laesst sich auch im Programm selbst umschalten; der dort
// gesetzte Registrierungswert wird bei der Deinstallation mit entfernt.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Dir: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    RegDeleteValue(HKEY_CURRENT_USER,
      'Software\Microsoft\Windows\CurrentVersion\Run', 'AboVerbrauchTimer');

    Dir := ExpandConstant('{userappdata}\AboVerbrauchTimer');
    if DirExists(Dir) then
    begin
      if SuppressibleMsgBox(ExpandConstant('{cm:RemoveSettingsPrompt}'),
                            mbConfirmation, MB_YESNO, IDNO) = IDYES then
        DelTree(Dir, True, True, True);
    end;
  end;
end;
