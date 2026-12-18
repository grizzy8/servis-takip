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
; BaglantiSor tanımlıysa (derle.ps1 -Genel): pakete bağlantı gömülmez, sihirbaz bağlantı adresini ve ilk yöneticiyi sorar.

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
#ifdef BaglantiSor
OutputBaseFilename=ServisTakip-Kurulum-Genel
#else
OutputBaseFilename=ServisTakip-Kurulum
#endif
SetupIconFile=..\src\ServisTakip.UI\Kaynaklar\app.ico
UninstallDisplayIcon={app}\ServisTakip.UI.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#ifdef BaglantiSor
InfoBeforeFile=KurulumBilgisiGenel.txt
#else
InfoBeforeFile=KurulumBilgisi.txt
#endif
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

#ifdef BaglantiSor
[UninstallDelete]
Type: files; Name: "{app}\appsettings.local.json"

[Code]
var
  BaglantiSayfasi: TInputQueryWizardPage;

function JsonKacis(const Metin: String): String;
var
  I: Integer;
  K: String;
begin
  Result := '';
  for I := 1 to Length(Metin) do
  begin
    K := Copy(Metin, I, 1);
    if (K = '\') or (K = '"') then
      Result := Result + '\' + K
    else
      Result := Result + K;
  end;
end;

procedure InitializeWizard;
begin
  BaglantiSayfasi := CreateInputQueryPage(wpSelectDir,
    'Veritabanı bağlantısı',
    'Uygulamanın bağlanacağı PostgreSQL veritabanı',
    'Bağlantı adresini girin (örn. postgresql://kullanici:parola@sunucu/veritabani?sslmode=require). ' +
    'Veritabanı boşsa ilk yönetici hesabını da yazın; dolu bir veritabanında bu iki alanı boş bırakın. ' +
    'Bilgiler kurulum klasöründeki appsettings.local.json dosyasına yazılır; ilk açılıştan sonra yönetici parolasını bu dosyadan silebilirsiniz.');
  BaglantiSayfasi.Add('Bağlantı adresi:', False);
  BaglantiSayfasi.Add('İlk yönetici kullanıcı adı (yalnızca boş veritabanı için):', False);
  BaglantiSayfasi.Add('İlk yönetici parolası (en az 8 karakter):', True);
  BaglantiSayfasi.Values[0] := ExpandConstant('{param:BAGLANTI|}');
  BaglantiSayfasi.Values[1] := ExpandConstant('{param:YONETICI|}');
  BaglantiSayfasi.Values[2] := ExpandConstant('{param:YONETICIPAROLA|}');
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = BaglantiSayfasi.ID then
  begin
    if (Trim(BaglantiSayfasi.Values[1]) <> '') and (Length(BaglantiSayfasi.Values[2]) < 8) then
    begin
      MsgBox('Yönetici parolası en az 8 karakter olmalıdır.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Adres, Yonetici, Parola, Icerik: String;
begin
  if CurStep = ssPostInstall then
  begin
    Adres := Trim(BaglantiSayfasi.Values[0]);
    Yonetici := Trim(BaglantiSayfasi.Values[1]);
    Parola := BaglantiSayfasi.Values[2];
    if (Adres = '') and (Yonetici = '') then
      Exit;
    Icerik := '{';
    if Adres <> '' then
      Icerik := Icerik + '"ConnectionStrings":{"ServisTakip":"' + JsonKacis(Adres) + '"}';
    if Yonetici <> '' then
    begin
      if Adres <> '' then
        Icerik := Icerik + ',';
      Icerik := Icerik + '"Seed":{"YoneticiKullaniciAdi":"' + JsonKacis(Yonetici) + '","YoneticiParola":"' + JsonKacis(Parola) + '"}';
    end;
    Icerik := Icerik + '}';
    SaveStringToFile(ExpandConstant('{app}\appsettings.local.json'), Icerik, False);
  end;
end;
#endif
