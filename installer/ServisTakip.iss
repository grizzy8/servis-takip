; Servis İş Emri Takibi kurulum betiği (Inno Setup 6). Sır içermez: bağlantı dosyası (appsettings.local.json)
; derleme sırasında repo dışındaki yayın klasörüne yazılır; bkz. derle.ps1.
#ifndef YayinKlasoru
  #error YayinKlasoru tanımlı değil. derle.ps1 ile derleyin.
#endif
#ifndef CiktiKlasoru
  #define CiktiKlasoru "."
#endif
#define UygulamaAdi "Servis İş Emri Takibi"
#define Surum "1.0.0"

[Setup]
AppId={{6D3B1E7A-4C21-4F0B-9A5E-5B2F8C1D7E90}
AppName={#UygulamaAdi}
AppVersion={#Surum}
AppPublisher=grizzy8
DefaultDirName={autopf}\ServisTakip
DefaultGroupName={#UygulamaAdi}
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir={#CiktiKlasoru}
OutputBaseFilename=ServisTakip-Kurulum
SetupIconFile=..\src\ServisTakip.UI\Kaynaklar\app.ico
UninstallDisplayIcon={app}\ServisTakip.UI.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
InfoBeforeFile=KurulumBilgisi.txt
DisableProgramGroupPage=yes

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Ek kısayollar:"

[Files]
Source: "{#YayinKlasoru}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\{#UygulamaAdi}"; Filename: "{app}\ServisTakip.UI.exe"
Name: "{group}\Kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#UygulamaAdi}"; Filename: "{app}\ServisTakip.UI.exe"; Tasks: masaustu

[Run]
Filename: "{app}\ServisTakip.UI.exe"; Description: "{#UygulamaAdi} uygulamasını şimdi başlat"; Flags: nowait postinstall skipifsilent
