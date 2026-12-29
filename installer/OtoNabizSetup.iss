; ============================================================
; OtoNabız - Inno Setup Kurulum Scripti
; Oto servis yönetim sistemi için Windows kurulum dosyası
; ============================================================

#define MyAppName "OtoNabız"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "Selim Yağbasan (250541111)"
#define MyAppURL "https://github.com/selimyagbasan/Oto_Nabiz"
#define MyAppExeName "OtoNabiz.exe"

[Setup]
; Uygulama bilgileri
AppId={{B5E3A2D1-9F47-4C8E-A6B2-7D3F1E5A8C09}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}

; Kurulum dizini
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes

; Çıktı ayarları
OutputDir=..\installer\output
OutputBaseFilename=OtoNabizKurulum_v{#MyAppVersion}
SetupIconFile=..\assets\otonabiz.ico
UninstallDisplayIcon={app}\launcher\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes

; Görsel ayarlar
WizardStyle=modern
WizardSizePercent=110

; Yönetici hakları (Windows servisi kaydı ve LocalDB erişimi için)
PrivilegesRequired=admin

; Minimum Windows sürümü
MinVersion=10.0

; Kurulum tamamlandıktan sonra uygulamayı başlat seçeneği
AllowNoIcons=yes

; Mimari
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Ek görevler:"; Flags: unchecked
Name: "quicklaunchicon"; Description: "Hızlı Başlatma çubuğuna kısayol oluştur"; GroupDescription: "Ek görevler:"; Flags: unchecked; OnlyBelowVersion: 6.1; Check: not IsAdminInstallMode

[Files]
; Launcher (ana başlatıcı)
Source: "..\artifacts\launcher\*"; DestDir: "{app}\launcher"; Flags: ignoreversion recursesubdirs createallsubdirs

; API Sunucusu
Source: "..\artifacts\server\*"; DestDir: "{app}\server"; Flags: ignoreversion recursesubdirs createallsubdirs

; Masaüstü Uygulaması
Source: "..\artifacts\desktop\*"; DestDir: "{app}\desktop"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\launcher\{#MyAppExeName}"; Comment: "OtoNabız Oto Servis Yönetim Sistemi"
Name: "{group}\{#MyAppName} Kaldır"; Filename: "{uninstallexe}"; Comment: "OtoNabız'ı kaldır"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\launcher\{#MyAppExeName}"; Tasks: desktopicon; Comment: "OtoNabız Oto Servis Yönetim Sistemi"

[Run]
; Kurulum sonrası uygulamayı başlat
Filename: "{app}\launcher\{#MyAppExeName}"; Description: "OtoNabız'ı şimdi başlat"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Çalışma zamanı oluşturulan log dosyalarını temizle
Type: filesandordirs; Name: "{app}\logs"
Type: filesandordirs; Name: "{app}\server\logs"

[Code]
// Önceki sürüm kontrolü
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
  UninstallStr: String;
begin
  Result := True;
  // Önceki kurulumu kontrol et
  if RegQueryStringValue(HKLM, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#SetupSetting("AppId")}_is1',
    'UninstallString', UninstallStr) then
  begin
    if MsgBox('OtoNabız zaten kurulu. Önce mevcut sürümü kaldırmak ister misiniz?',
      mbConfirmation, MB_YESNO) = IDYES then
    begin
      Exec(RemoveQuotes(UninstallStr), '/SILENT', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    end;
  end;
end;

// Veritabanı bağlantısını sunucunun yanına yazar. Var olan ayar dosyasına dokunmaz.
procedure WriteConnectionSettings();
var
  Path, Connection: String;
begin
  Path := ExpandConstant('{app}\server\appsettings.local.json');
  if FileExists(Path) then Exit;
  Connection := 'Data Source=(localdb)\\MSSQLLocalDB;' + 'Initial Catalog=OtoNabizDemo;' +
    'Integrated Security=true;' + 'TrustServerCertificate=true';
  if not SaveStringToFile(Path, '{"ConnectionStrings":{"OtoNabiz":"' + Connection + '"}}', False) then
    MsgBox('Veritabanı ayarı yazılamadı: ' + Path, mbError, MB_OK);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then WriteConnectionSettings();
end;

// Kaldırma öncesi çalışan sunucuyu durdur
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    // Çalışan OtoNabız işlemlerini kapat
    Exec('taskkill', '/F /IM OtoNabiz.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Exec('taskkill', '/F /IM OtoNabiz.Api.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Exec('taskkill', '/F /IM OtoNabiz.Desktop.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end;
end;
