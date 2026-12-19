# Servis Takip

> Telefon ve bilgisayar servisleri için iş emri takip uygulaması: cihaz kabulünden teslimine kadar arıza, fiyat, parça, ödeme ve garanti kayıtlarını tek yerde tutar.

Windows Forms masaüstü uygulamasıdır. Tüm akışı izler: arıza tespiti, fiyat teklifi, müşteri onayı, parça ve işçilik, ödeme, garanti, raporlar. Arıza şikayetini yapay zekâ ile sınıflandırır (öneri üretir, kararı insan verir).

## Ekran görüntüleri

Uydurma demo verisiyle:

![İş emri listesi](docs/ekran/is-emri-listesi.png)

![İş emri detayı](docs/ekran/is-emri-detayi.png)

## Özellikler

- **Müşteri ve cihaz kartları:** telefon numarası normalleştirme ve tekrar uyarısı, IMEI/seri no, `Telefon` ve `Bilgisayar` cihaz türleri.
- **İş emri akışı:** kabul (kilit/hesap ve veri kaybı onayı, muayene ücreti), teknisyen atama, durum makinesi (Beklemede → İncelemede → Onay Bekliyor → Onarımda → Parça Bekliyor → Hazır → Teslim Edildi; Onarılamadı ve İptal), her geçişin geçmişi, Yönetici müdahalesi (neden zorunlu).
- **Kalemler ve ücret:** parça (stoktan atomik düşüm), hizmet, kapora/nihai/iade ödemeleri; toplam ve bakiye saklanmaz, formülle hesaplanır. Teslimden sonra kayıt kilitlenir.
- **Garanti:** parça ve hizmet bazında bitiş tarihi (onarılarak teslim edilmiş iş emrinde).
- **Yapay zekâ:** arıza metninden kategori önerisi (Google Gemini). Kişisel veriler maskelenir, model yalnızca tanımlı kategorilerden birini ya da "emin değilim" diyebilir; öneri onaylanır ya da düzeltilir. Anahtar yoksa AI kapalıdır ve uygulama normal çalışır.
- **Yönetim:** parça ve stok (giriş, düzeltme, kritik stok), hizmet kalemleri, kullanıcılar ve roller. Silme yoktur, pasifleştirme vardır.
- **Belgeler ve raporlar:** kabul fişi (imza alanlı) ve ödeme makbuzu; aylık gelir, açık iş emirleri, en çok kullanılan parçalar (tarih aralıklı, DevExpress önizleme/yazdırma).
- **Roller:** Resepsiyon, Teknisyen (yalnızca kendi iş emirleri), Yönetici. İş emri işlemleri, yönetim ve raporlarda yetki servis katmanında da denetlenir; müşteri ve cihaz ekleme/düzenleme ile iş emri listesini menü ve ekran mantığı kısıtlar.

## Teknolojiler

C# / .NET 10, Windows Forms + DevExpress (WinForms ve Reporting), PostgreSQL 16 (yerelde Docker; bulutta Neon gibi bir PostgreSQL de olur), Entity Framework Core, xUnit, Serilog, BCrypt.

## Mimari

| Proje | Görevi |
| --- | --- |
| `ServisTakip.Domain` | Varlıklar, enum'lar, **durum deseni** (iş emri durumları), `Cihaz` kalıtımı (`Telefon`, `Bilgisayar`), ücret ve garanti hesapları |
| `ServisTakip.Application` | Servisler (iş kuralları), depo arayüzleri, `IAiService`, **sunum mantığı** (`Sunum/`: presenter'lar ve görünüm arayüzleri) |
| `ServisTakip.Infrastructure` | EF Core eşlemeleri ve migration'lar, depolar, Gemini sağlayıcısı, başlangıç verisi |
| `ServisTakip.UI` | Windows Forms ekranları (yalnızca çizim ve olay iletimi) |
| `ServisTakip.Tests` | xUnit: birim testleri ve gerçek PostgreSQL üzerinde entegrasyon testleri |
| `tools/DemoVeri` | Geliştirici aracı: uydurma demo verisi yükler |

Ekranlar MVP düzenindedir: karar veren kod presenter'dadır ve sahte görünümle test edilir, form yalnızca gösterir. Önemli kurallar: alt kayıt yazan işlemler tek transaction'da `IsEmri` satırını kilitleyerek başlar, stok düşümü atomik koşullu güncellemedir, tarih-saat UTC saklanır ve ekranda Türkiye saatiyle gösterilir, para `decimal`'dir.

## Belgeler

| Belge | İçerik |
| --- | --- |
| [Proje anlatımı](docs/proje-anlatimi.md) | Mimari, roller ve yetkiler, ekranlar, iş kuralları, sınırlar |
| [Gereksinimler](docs/gereksinimler.md) | Kurallar ve uygulanma durumları; kod yorumlarındaki `B2`, `O1` gibi kimlikler buradadır |
| [Veri modeli](docs/veri-modeli.md) | Tablolar, kısıtlar, indeksler, eşzamanlılık |
| [Alan sözlüğü](docs/alan-sozlugu.md) | Terimler ve iş emri durumları |
| [Neon ve kurulum](docs/neon-ve-kurulum.md) | Bulut veritabanı ve kurulum paketi üretimi |
| [Kaynaklar](docs/kaynaklar.md) | Alan araştırmasının kaynakları |

## Çalıştırma

Gereksinimler: Windows, .NET SDK 10, Docker Desktop, DevExpress WinForms 26.1 (30 günlük deneme yeterlidir; lisans ya da deneme kurulumu ve NuGet kaynağı DevExpress hesabınızdan yapılır, repoda yoktur).

```powershell
# 1. Veritabanı kapsayıcısı (parolayı değiştirin; .env repoya girmez)
Copy-Item .env.example .env
docker compose up -d

# 2. Tabloları oluştur (isteğe bağlı: uygulama açılışta şemayı kendisi de günceller)
# Bağlantı dizesini kendi değerlerinizle yazın
$env:SERVISTAKIP_DB = "Host=localhost;Port=5432;Database=servis_takip;Username=<kullanici>;Password=<parola>"
dotnet tool restore
dotnet ef database update --project src/ServisTakip.Infrastructure

# 3. Uygulama ayarları (User Secrets; repoya yazılmaz)
cd src/ServisTakip.UI
dotnet user-secrets set "ConnectionStrings:ServisTakip" $env:SERVISTAKIP_DB
dotnet user-secrets set "Seed:YoneticiKullaniciAdi" "<yonetici-kullanici-adi>"
dotnet user-secrets set "Seed:YoneticiParola" "<en-az-8-karakter>"
# İsteğe bağlı: yapay zekâ (yoksa AI kapalı çalışır)
dotnet user-secrets set "Ai:Gemini:ApiKey" "<gemini-anahtari>"
cd ../..

# 4. Çalıştır
dotnet run --project src/ServisTakip.UI
```

İlk açılışta arıza kategorileri ve yukarıdaki yönetici hesabı oluşturulur. Günlük dosyaları `%LOCALAPPDATA%\ServisTakip\logs` altındadır.

### Bulut veritabanıyla (Neon vb.)

Docker ve `dotnet ef` adımları gerekmez. Sağlayıcının verdiği `postgresql://kullanici:parola@sunucu/veritabani?sslmode=require` adresi `ConnectionStrings:ServisTakip` değeri olarak doğrudan verilebilir (User Secrets, ortam değişkeni ya da exe'nin yanındaki `appsettings.local.json`). Uygulama adresi kendisi çözer ve açılışta şemayı kurar ya da günceller.

### Demo verisiyle

Boş bir veritabanına uydurma müşteri, cihaz ve her durumda iş emri yüklemek için (1. ve 3. adımdan sonra):

```powershell
dotnet run --project tools/DemoVeri -- --db servis_takip_demo --parola <demo-parolasi>
```

Araç `resepsiyon1`, `teknisyen1` ve `teknisyen2` hesaplarını verdiğiniz parolayla oluşturur; boş olmayan veritabanına yazmaz. Gerçek yapay zekâ çağrısı yapmaz.

## Kurulum paketi

Hazır kurulum dosyası dağıtılmaz: DevExpress bileşenlerinin lisans şartları deneme sürümüyle dağıtıma izin vermez. Kendi lisansınız ya da denemenizle kurulum dosyasını üretmek için Inno Setup 6 kuruluyken `installer/derle.ps1 -Genel` çalıştırın (çıktı: `artifacts/kurulum/genel`); kurulum sırasında PostgreSQL bağlantı adresi sorulur.

## Test

```powershell
dotnet test
```

Entegrasyon testleri Docker'daki PostgreSQL'e bağlanır (her test kendi geçici veritabanını açar). Domain, uygulama, sunum, eşleme ve veritabanı davranışları test edilir.

## Bilinen sınırlar

- Alan kuralları uluslararası kaynaklarla karşılaştırıldı, Türkiye'deki bir servisle doğrulanmadı. Garanti süreleri gibi değerler koda gömülü değildir, kartlarda tanımlanır.
- Yapay zekâya giden şikâyet metninde telefon, e-posta ve IMEI maskelenir; serbest metindeki ad-soyad maskelenmez. Gemini ücretsiz katmanında gönderilen metin Google tarafından ürün geliştirmede kullanılabilir; gerçek müşteri bilgisi girilmemelidir.
- Teknisyen notunun AI ile düzenlenmesi ve teknisyen performans raporu yapılmadı.
- Kabul fişindeki veri kaybı metni genel bir metindir; gerçek kullanımda işletmenin metni konmalıdır.
