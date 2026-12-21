; =============================================================================
;  Yapay Zekâ Destekli Model Eğitim Asistanı - Windows kurulum programı
;  Inno Setup 6 betiği (https://jrsoftware.org/isinfo.php)
;
;  Kurulum programını üretmek için (proje kök klasöründen):
;    1) Self-contained yayın:
;         dotnet publish ModelEgitimAsistani\ModelEgitimAsistani.csproj -c Release -r win-x64 --self-contained true -o dagitim\yayin
;    2) Derleme:
;         "<Inno Setup klasörü>\ISCC.exe" kurulum\ModelEgitimAsistani.iss
;    Çıktı: dagitim\ModelEgitimAsistani-v1.0-Kurulum.exe  (dagitim\ klasörü git'e girmez)
;
;  Tasarım kararları:
;  - Kullanıcı başına kurulum (PrivilegesRequired=lowest): yönetici izni istemez; uygulama
;    %LOCALAPPDATA%\Programs altına kurulur. Uygulama veritabanını kendi klasörüne (Veri\)
;    yazdığı için "Program Files" (yazma izni yok) yerine bu konum seçildi.
;  - Paket self-contained'dir: hedef bilgisayarda .NET veya DevExpress kurulu olması gerekmez.
;  - Kaldırma: programla birlikte çalışırken oluşan Veri\ klasörü (veritabanı) de silinir.
; =============================================================================

#define UygulamaAdi     "Model Eğitim Asistanı"
#define UygulamaSurumu  "1.0.0"
#define UygulamaExe     "ModelEgitimAsistani.exe"
#define Yayinci         "YMH 219 Nesne Tabanlı Programlama Dönem Projesi"
#define ProjeAdresi     "https://github.com/cansudesayin/YMH219-ModelEgitimAsistani"
; Self-contained yayın klasörü ve örnek veriler (bu betiğe göre göreli yollar)
#define YayinKlasoru    "..\dagitim\yayin"
#define OrnekVeriler    "..\ornek-veriler"

[Setup]
; AppId kurulumu tanımlar: güncelleme ve kaldırma bu kimliği kullanır, DEĞİŞTİRİLMEMELİ.
AppId={{6C1F7E2A-3B5D-4E8A-9F21-7D4C2B9A5E13}
AppName={#UygulamaAdi}
AppVersion={#UygulamaSurumu}
AppVerName={#UygulamaAdi} {#UygulamaSurumu}
AppPublisher={#Yayinci}
AppPublisherURL={#ProjeAdresi}
AppSupportURL={#ProjeAdresi}
VersionInfoVersion=1.0.0.0
VersionInfoDescription={#UygulamaAdi} Kurulumu

; Kullanıcı başına kurulum: {autopf} = %LOCALAPPDATA%\Programs
PrivilegesRequired=lowest
DefaultDirName={autopf}\ModelEgitimAsistani
DefaultGroupName={#UygulamaAdi}
DisableProgramGroupPage=yes
; Hoş geldiniz sayfası gösterilsin (Inno Setup 6 varsayılan olarak gizler)
DisableWelcomePage=no
; Yalnızca 64 bit Windows (paket win-x64)
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

; Görünüm: modern sihirbaz, uygulama simgesi ve logodan üretilen görseller (100% ve 250% ölçek)
WizardStyle=modern
SetupIconFile=..\ModelEgitimAsistani\Resources\Images\uygulama.ico
WizardImageFile=sihirbaz-buyuk.bmp,sihirbaz-buyuk-250.bmp
WizardSmallImageFile=sihirbaz-kucuk.bmp,sihirbaz-kucuk-250.bmp
UninstallDisplayIcon={app}\{#UygulamaExe}
UninstallDisplayName={#UygulamaAdi}

; Çıktı ve sıkıştırma
OutputDir=..\dagitim
OutputBaseFilename=ModelEgitimAsistani-v1.0-Kurulum
Compression=lzma2/max
SolidCompression=yes

; Çalışan uygulama kurulum/kaldırma sırasında kapatılır
CloseApplications=yes

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Uygulama (self-contained yayın; .NET çalışma ortamı ve DevExpress kütüphaneleri dahil)
Source: "{#YayinKlasoru}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "Veri\*"
; Örnek veri setleri
Source: "{#OrnekVeriler}\*"; DestDir: "{app}\Örnek Veriler"; Flags: ignoreversion
; Kısa kullanım kılavuzu
Source: "NASIL-CALISTIRILIR.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; Başlat menüsü
Name: "{group}\{#UygulamaAdi}"; Filename: "{app}\{#UygulamaExe}"; Comment: "Veri setinize uygun Qwen modelini ve LoRA ayarlarını önerir"
Name: "{group}\Örnek Veriler"; Filename: "{app}\Örnek Veriler"
Name: "{group}\Nasıl Çalıştırılır"; Filename: "{app}\NASIL-CALISTIRILIR.txt"
Name: "{group}\{cm:UninstallProgram,{#UygulamaAdi}}"; Filename: "{uninstallexe}"
; Masaüstü (isteğe bağlı görev)
Name: "{autodesktop}\{#UygulamaAdi}"; Filename: "{app}\{#UygulamaExe}"; Tasks: masaustu

[Run]
Filename: "{app}\{#UygulamaExe}"; Description: "{cm:LaunchProgram,{#UygulamaAdi}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Uygulamanın çalışırken oluşturduğu veritabanı klasörü
Type: filesandordirs; Name: "{app}\Veri"
