; Установщик Nardy Engine для Windows (Inno Setup 6, спека 24).
;
; Собирается в CI на windows-latest: см. .github/workflows/release.yml, шаг «Установщик (Windows)».
; Внутрь кладётся вся публикация win-x64 и каталог models — игра ставится сразу с моделями
; wildbg (short-wildbg*.onnx), без ручного скачивания файлов.
;
; Определения передаются из workflow:
;   MyVersion  — версия в списке установленных программ;
;   MySuffix   — суффикс имени файла: «-v0.2-preview.6»;
;   SourceDir  — каталог публикации приложения;
;   ModelsDir  — каталог с файлами моделей.

#ifndef MyVersion
  #define MyVersion "0.2.0"
#endif

#ifndef MySuffix
  #define MySuffix ""
#endif

#ifndef SourceDir
  #define SourceDir "..\publish\win-x64"
#endif

#ifndef ModelsDir
  #define ModelsDir "..\publish\win-x64\models"
#endif

#define MyAppName "Nardy Engine"
#define MyAppExeName "Nardy.App.Desktop.exe"
#define MyAppPublisher "Nardy Engine"

[Setup]
; AppId — постоянный идентификатор приложения: по нему Windows понимает, что это обновление,
; а не вторая копия, поэтому его нельзя менять между версиями.
AppId={{3A8E0C62-7B4F-4D9E-A1C5-2F6D9E8B7C43}
AppName={#MyAppName}
AppVersion={#MyVersion}
AppVerName={#MyAppName} {#MyVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist-installer
OutputBaseFilename=NardyEngine-Setup{#MySuffix}
SetupIconFile=..\src\Nardy.App\Assets\nardy.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
; Ставим в профиль пользователя и без запроса прав администратора; кому нужно — выберет
; «для всех пользователей» в начале установки.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
WizardStyle=modern
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Приложение целиком: exe, библиотеки Avalonia, SkiaSharp, ONNX Runtime и прочее.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Модели нейросети — в подкаталог models: приложение ищет их рядом с собой.
Source: "{#ModelsDir}\*.onnx"; DestDir: "{app}\models"; Flags: ignoreversion
Source: "{#ModelsDir}\README.md"; DestDir: "{app}\models"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
