# Neon (bulut veritabanı) ve kurulum paketi

Uygulama yalnızca tek bir bilgisayardaki veritabanına bağlı kalmasın diye PostgreSQL bulutta barındırılabilir (**Neon** ücretsiz plan). Kurulum paketiyle kurulan her bilgisayar aynı veriye bağlanır. Yerel Docker veritabanı da çalışmaya devam eder: aynı exe, yalnızca bağlantı farklıdır.

## Nasıl çalışır

- **`BaglantiDizesiCozucu`** (Infrastructure): Neon'un `postgresql://kullanici:parola@sunucu/veritabani?sslmode=require&channel_binding=require` adresini Npgsql biçimine çevirir; anahtar=değer biçimi aynen geçer. Uzak sunucuda boştaki bağlantı 30 sn sonra havuzdan atılır (Neon 5 dk boşta kalan sunucuyu uyutur), bağlantı zaman aşımı 30 sn.
- **`VeritabaniHazirlayici.SemayiGuncelleAsync`**: uygulama açılışında migration'lar uygulanır (boş veritabanında tüm tablolar kurulur; güncelse işlem yapmaz). Başka bilgisayarda `dotnet ef` gerekmez. `Program.Main` tohumlamadan önce çağırır.
- **`appsettings.local.json`**: exe'nin yanında varsa okunur (`ConnectionStrings:ServisTakip`). Yapılandırma önceliği: dosya < User Secrets < ortam değişkeni < komut satırı. Dosya `.gitignore`'dadır.
- Bağlantı adresi yalnızca User Secrets'ta (`Neon:BaglantiDizesi`) ya da ortam değişkenindedir; repoda yoktur.

## Neon üzerinde doğrulananlar

- Bağlantı: SSL + channel binding çalışıyor; sunucu **PostgreSQL 18** (yerel geliştirmede 16). Şema güncelleme, giriş, iş emri listesi/detayı ve `SELECT … FOR UPDATE` (doğrudan bağlantı, pooler yok) çalıştı.
- **Gecikme:** sorgu başına yaklaşık 100 ms; uyku sonrası ilk bağlantı yaklaşık 2 sn; liste yaklaşık 0,4 sn, detay yaklaşık 0,9 sn, giriş yaklaşık 1,1 sn, açılışta şema denetimi yaklaşık 4,5 sn. Kullanılabilir ama yerel veritabanından yavaştır.
- Yerelde 1392 test PostgreSQL 16 ile geçiyor.

## Doğrulanmayanlar

- Eşzamanlılık ve son parça gibi **yazma** senaryoları Neon'da çalıştırılmadı (veriyi bozmamak için); PostgreSQL 18'de ayrıca denenmeli.
- Neon'un hareketsiz projeleri silip silmediği doğrulanmadı; planlar sayfasından teyit edin.
- Demo veriyi sıfırlamak için yedekten yeniden yükleme ya da Neon branch (panelden) kullanılır.

## Kurulum paketi (`setup.exe`)

**Üretim:** `installer/derle.ps1` (PowerShell). Self-contained `dotnet publish` (win-x64, Release, yalnızca `en` uydu kaynakları) → Inno Setup (`installer/ServisTakip.iss`) → kurulum dosyası. Çıktı varsayılan olarak git'in yok saydığı `artifacts/kurulum` altına yazılır.

| Kullanım | Sonuç |
| --- | --- |
| `derle.ps1` | User Secrets'taki `Neon:BaglantiDizesi` değeri pakete `appsettings.local.json` olarak gömülür. |
| `derle.ps1 -Genel` | Bağlantı **gömülmez**; kurulum sihirbazı bağlantı adresini ve ilk yöneticiyi sorar (sessiz kurulumda `/BAGLANTI=`, `/YONETICI=`, `/YONETICIPAROLA=`). |
| `-CiktiKlasoru <yol>` | Kurulum dosyasının yazılacağı klasör (`-Genel` ile `genel` alt klasörü). |
| `-AiAnahtariniGom` | `Ai:Gemini:ApiKey` da pakete konur (varsayılan kapalı; anahtar paketten okunabilir). |

DevExpress deneme sürümünün lisans şartları dağıtıma izin vermediği için **hazır kurulum dosyası depoda ya da sürüm olarak yayımlanmaz**; kurulum dosyasını kendi bilgisayarınızda derlersiniz.

**Kurulum:** yönetici hakkı gerekmez (`PrivilegesRequired=lowest`, varsayılan klasör `%LOCALAPPDATA%\Programs\ServisTakip`; "yönetici olarak" seçilirse Program Files). Türkçe sihirbaz, kurulum öncesi `KurulumBilgisi.txt`, isteğe bağlı masaüstü kısayolu, Başlat menüsü, kaldırıcı ve kurulum sonunda başlatma seçeneği vardır.

**Doğrulama:** sessiz kurulum (`/VERYSILENT /DIR`) beklenen dosyaları ve `appsettings.local.json`'u yerine koyar; kurulu exe, User Secrets olmadan bağlantıyı dosyadan okur, Neon'a bağlanır, şema denetimi geçer ve giriş penceresi açılır. Kaldırma temizdir (dosya kalmaz).

## Güvenlik ve sınırlar

- **Bağlantı parolası pakette düz metindir** (`appsettings.local.json`); paketi alan okuyabilir. Bu yüzden bağlantı gömülü paket yalnızca güvenilen kişilere verilmeli, içindeki veritabanı sahte veri içermeli ve işi bitince Neon panelinden parola yenilenmelidir (Reset password); eski paket geçersiz kalır.
- Demo hesaplarında kolay bir parola seçildiyse, internet üzerindeki bir veritabanında bağlantı bilgisine sahip olan herkes giriş yapabilir. Gerçek veri girmeyin.
- AI özelliği paketlerde varsayılan olarak kapalıdır; `-AiAnahtariniGom` ile açılırsa anahtar paketten okunabilir olur ve sonra yenilenmelidir.
- Kurulu uygulama Neon'da servis katmanı düzeyinde doğrulandı; farklı bir temiz Windows kurulumunda (özellikle DevExpress deneme/lisans davranışı) ayrıca denenmelidir.
- DevExpress deneme sürümü **16 Ocak 2027**'de bitiyor; sonrasında paket çalışmayabilir ya da uyarı sertleşebilir.
