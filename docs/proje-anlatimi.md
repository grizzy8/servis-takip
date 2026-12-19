# Proje Anlatımı: Servis İş Emri Takibi

Bu dosya projeyi baştan sona anlatır: kodun özeti, rollerin yetkileri, arayüzden yapılabilen işlemler ve sınırlar. Bilgiler gerçek koddan çıkarıldı (rol kuralları `Domain/Durumlar` ve `Application` servislerinden, menü kuralı `AnaMenuKurali`'ndan).

## 1. Proje tek paragrafta

Telefon ve bilgisayar tamir servisleri için Windows Forms masaüstü uygulaması. Cihaz kabulünden teslimine kadar bir **iş emrini** takip eder: müşteri ve cihaz kaydı, arıza tespiti, fiyat teklifi, onarımda kullanılan parça (stoktan düşer) ve işçilik, kapora/ödeme/iade, kabul fişi ve makbuz, garanti süreleri, yönetici raporları. Arıza şikâyet metninden **yapay zekâ (Google Gemini)** arıza kategorisi önerir; öneriyi insan onaylar. Teknolojiler: C# / .NET 10, Windows Forms + DevExpress 26.1 (deneme sürümü), PostgreSQL 16 (Docker), Entity Framework Core 10, xUnit.

## 2. Rakamlarla

| Katman | Dosya | Satır (yaklaşık) | Ne işe yarar |
| --- | --- | --- | --- |
| `ServisTakip.Domain` | 44 | 1.900 | Varlıklar, durum deseni, hesaplama, normalizasyon. Hiçbir şeye bağlı değil. |
| `ServisTakip.Application` | 99 | 5.100 | Servisler (iş mantığı), arayüz sözleşmeleri, **presenter'lar** (ekran mantığı), AI servisleri. |
| `ServisTakip.Infrastructure` | 39 | 1.750 | EF Core, PostgreSQL, 4 migration, BCrypt, Gemini istemcisi, seed. |
| `ServisTakip.UI` | 29 | 4.950 | WinForms/DevExpress formları. Yalnızca çizer, karar vermez. |
| `ServisTakip.Tests` | 94 | 16.550 | **1.392 test** (birim + gerçek PostgreSQL entegrasyon). |
| `tools/DemoVeri` | 3 | 440 | Demo verisi yükleyici (geliştirici aracı). |

Sayılar EF Core'un ürettiği migration dosyalarını içermez.

Veritabanı: 14 tablo (Musteri, Cihaz, IsEmri, IsEmriDurumGecmisi, Parca, StokHareketi, KullanilanParca, HizmetKalemi, IsEmriHizmeti, Odeme, Kullanici, ArizaKategorisi, KategoriParcaEslemesi, KapanisKilidiMudahalesi). Depo: github.com/grizzy8/servis-takip.

## 3. Mimari: kod nasıl katmanlı

```
Domain  ←  Application  ←  Infrastructure
                ↑                 ↑
                └──────── UI ─────┘ (UI hepsini birleştirir, Program.cs)
```

- **Bağımlılık tek yönlü:** Domain kimseyi bilmez; Application yalnızca Domain'i bilir ve veritabanını **arayüz** (`IRepository<T>`, `IIsEmriDeposu`...) üzerinden görür; Infrastructure bu arayüzleri EF Core ile gerçekler. Veritabanı değişse iş mantığı değişmez.
- **MVP (Model-View-Presenter):** Ekranın "ne yapacağı" `Application/Sunum` içindeki presenter'larda (`IsEmriListePresenter`, `IsEmriDetayPresenter`, `MusteriSayfasiPresenter`...). Form yalnızca `IXxxGorunumu` arayüzünü gerçekler: alanı okur, mesajı gösterir. Bu yüzden ekran mantığı **form açmadan** birim testle sınanır.
- **Bağımlılık enjeksiyonu:** `Program.cs` içinde `Host` ile servisler kaydedilir; formlar servisleri kurucudan alır.
- **Ayar ve sırlar:** bağlantı dizesi ve Gemini anahtarı repoda değil, User Secrets'ta ya da ortam değişkenindedir (`ConnectionStrings__ServisTakip`, `Ai__Gemini__ApiKey`).

### Nesne tabanlı tasarım

| Kavram | Projede nerede |
| --- | --- |
| **Kalıtım + soyut sınıf** | `Cihaz` (abstract) → `Telefon`, `Bilgisayar`. EF Core'da tek tabloda (TPH). Telefon IMEI'leri, bilgisayar donanım notunu ekler; marka, model ve seri no ortaktır. |
| **Durum deseni (State)** | `IsEmriDurum` (abstract) + 9 sealed durum sınıfı (`BeklemedeDurumu`, `IncelemedeDurumu` ... `IptalDurumu`). Her durum kendi izinli geçişlerini ve hangi rolün yapabileceğini bilir. `Karar(hedef, rol)` sonucu `GecisKarari` enum'ı: `Izinli`, `YoneticiMudahalesiGerekli`, `RolYetkisiYok`, `Gecersiz`. Yeni durum, yeni bir sınıf ve `IsEmriDurum` içindeki listeye kaydıyla eklenir. |
| **Interface / çok biçimlilik** | `IAiService` (Gemini ya da kapalı mod `KapaliAiService`), `IRepository<T>` / `EfRepository<T>`, `IParolaOzetleyici` / `BCryptParolaOzetleyici`, `IKilitliIsEmriCalistirici`, `ISayfaUreticisi`. |
| **Kapsülleme** | Zengin domain: varlıklarda `private set`, değişiklik yalnızca davranış metotlarıyla (`IsEmri.DurumDegistir`, parça/hizmet ekleme). Kural ihlali `DomainKuraliException` fırlatır. |
| **Generic** | `IRepository<T>`, `EfRepository<T>`. |
| **Soyutlama / sorumluluk ayrımı** | Hesap yalnızca `Ucretlendirme`'de; tarih yalnızca `TurkiyeZamani`'nda; normalizasyon yalnızca `Normalizer`'da. |
| **Immutable değerler** | `Oturum`, `IslemYapan`, `MuayeneDegisikligi`, çoğu `record` (model/sonuç). |

### Önemli sınıflar (hızlı harita)

- **Domain:** `IsEmri` (merkez varlık), `Ucretlendirme` (toplam/ödenen/bakiye formülü), `Normalizer` (telefon, IMEI, seri no, arama adı), `TurkiyeZamani`, `Garanti`, `Guard`.
- **Application:** `GirisServisi`, `MusteriServisi`, `CihazServisi`, `IsEmriAcmaServisi`, `IsEmriIslemServisi` (durum + atama + tespit), `ParcaKullanimServisi`, `HizmetKullanimServisi`, `OdemeServisi`, `IsEmriSorguServisi` (liste/detay), `KatalogServisi`, `KullaniciYonetimServisi`, `KayitDurumServisi`, `RaporServisi`, `BelgeHazirlayici`, `ArizaSiniflandirmaServisi`, `AiOneriServisi`, `KisiselVeriMaskeleyici`, `HataCevirici`.
- **Infrastructure:** `ServisTakipDbContext` + eşlemeler, `EfKilitliIsEmriCalistirici` (`SELECT … FOR UPDATE`), `EfIsEmriSorguDeposu`, `GeminiAiService` (HttpClient ile REST), `VeriTohumlayici` (ilk yönetici, 6 arıza kategorisi).
- **UI:** `Program`, `AnaPencere`, `GirisFormu`, `IsEmriListeSayfasi`, `IsEmriKabulFormu`, `IsEmriDetayFormu` (+ `IsEmriKalemPaneli`, `IsEmriAiPaneli`, `IsEmriBelgePaneli`), `MusteriSayfasi`, `ParcaSayfasi`, `HizmetSayfasi`, `KullaniciSayfasi`, `RaporSayfasi`, `BelgeRaporu` (kabul fişi/makbuz), `Olay` (async olay sarmalayıcı), `HataGosterici`.

### Önemli teknik kararlar

1. **Eşzamanlılık:** İş emrine yazan her işlem (parça, hizmet, ödeme, durum) tek transaction'da, iş emri satırı `SELECT … FOR UPDATE` ile kilitlenerek yapılır. Kilit sırası: önce iş emri, sonra parça. Stok düşümü atomik koşullu güncellemedir (stok eksiye inemez). 10 iş emri 4 adet stoğa saldırınca tam 4'ü başarılı olur (gerçek PostgreSQL testi). Kayıp güncellemeyi PostgreSQL `xmin` sürüm belirteci yakalar.
2. **Toplamlar saklanmaz:** toplam, ödenen, bakiye her seferinde `Ucretlendirme` formülüyle hesaplanır. Para `decimal`. Kapora ve iade ayrı ödeme türüdür; ödeme eklendikten sonra değiştirilemez/silinemez.
3. **Anlık fiyat kaydı:** parça/hizmet iş emrine eklendiği andaki birim fiyat ve garanti süresiyle saklanır; katalog sonradan değişse eski kayıt değişmez.
4. **Zaman:** veritabanında UTC, ekranda Türkiye saati; ay/yıl sınırı ve iş emri numarası yılı Türkiye saatine göre.
5. **Silme yok, pasifleştirme var:** müşteri, cihaz, parça, hizmet, kullanıcı pasifleştirilir; geçmiş kayıt bozulmaz.
6. **Parola:** BCrypt (maliyet 12, "enhanced" mod). Yanlış parola ile bilinmeyen kullanıcı aynı mesajı verir.
7. **Hata yönetimi:** kural hatası kullanıcıya olduğu gibi, beklenmeyen hata sabit mesajla gösterilir; ayrıntı `%LOCALAPPDATA%\ServisTakip\logs` altına (Serilog, 14 gün) yazılır, parola/anahtar yazılmaz.
8. **Katmanlı test:** domain kuralları, servisler, presenter'lar ve gerçek PostgreSQL (kilit, CHECK, `xmin`, bileşik FK) test edilir. Kritik testlerin gerçekten bir şey sınadığı, koddaki korumayı geçici bozup testin kırıldığını görerek doğrulandı (mutasyon denemesi).

## 4. Yapay zekâ nasıl çalışır

- **Ne yapar:** iş emri detayında "Kategori (AI)" sekmesinde **AI Önerisi Al** düğmesi, arıza şikâyetini okuyup altı sabit kategoriden birini önerir: Ekran, Batarya, Şarj soketi, Sıvı teması, Yazılım, Anakart. Emin değilse "emin değilim" der; yeni kategori icat edemez.
- **Ne yapmaz:** fiyat belirlemez, durum değiştirmez, stok/ödeme yazmaz, müşteriye mesaj atmaz. Tahmini süre ve olası parça türü modelden değil, onaylanan kategoriye bağlı tablolardan gelir. Öneriyi kullanıcı **onaylar ya da düzeltir**; ilk öneri raporlama için saklı kalır.
- **Gizlilik:** AI'ya giden metinde telefon, e-posta ve IMEI kalıpları maskelenir; müşteri adı hiç gönderilmez. Serbest metindeki ad-soyad yakalanmaz (bilinen sınır); formda "kişisel bilgi yazmayın" uyarısı vardır. Gemini ücretsiz katmanında gönderilen metin Google tarafından ürün geliştirmede kullanılabilir: gerçek müşteri bilgisi yazılmamalıdır.
- **Dayanıklılık:** AI kapalıyken (anahtar yok, internet yok) uygulama aynen çalışır; düğme gizlenir, kategori elle seçilir. Geçici 429/5xx hatasında bir kez yeniden denenir. Çıktı JSON şemasıyla doğrulanır; geçersizse öneri gösterilmez.
- **Sağlayıcı değiştirilebilir:** `IAiService` arkasında; model adı `Ai:Gemini:Model` ayarıyla değişir.
- **Geliştirme sürecinde AI:** kod yazımında Claude Code yardımcı olarak kullanıldı. Yapay zekâ bu projede iki ayrı yönüyle vardır: uygulamanın içindeki özellik (yukarıdaki arıza sınıflandırma) ve geliştirme aracı.

## 5. Roller: kim ne yapabilir, ne yapamaz

Üç sabit rol vardır. **İş emri işlemleri, yönetim, pasifleştirme ve raporlarda yetki servis katmanında da denetlenir**: ekran atlatılsa bile servis reddeder. Müşteri ve cihaz ekleme/düzenleme ile iş emri listesinde kısıt menü ve ekran mantığındadır (presenter).

### 5.1 Hangi rol hangi sayfayı görür

| Sayfa | Resepsiyon | Teknisyen | Yönetici |
| --- | --- | --- | --- |
| Müşteriler ve Cihazlar | ✔ | ✘ | ✔ |
| İş Emirleri (Teknisyen'de "İş Emirlerim") | ✔ hepsini görür | ✔ yalnızca **kendine atananları** | ✔ hepsini görür |
| Parça ve Stok | ✘ | ✘ | ✔ |
| Hizmet Kalemleri | ✘ | ✘ | ✔ |
| Kullanıcılar | ✘ | ✘ | ✔ |
| Raporlar | ✘ | ✘ | ✔ |

### 5.2 Yetki matrisi

| İşlem | Resepsiyon | Teknisyen | Yönetici |
| --- | --- | --- | --- |
| Müşteri ekleme / düzenleme / pasifleştirme | ✔ | ✘ (sayfayı göremez) | ✔ |
| Cihaz ekleme / düzenleme / pasifleştirme | ✔ | ✘ | ✔ |
| **Yeni iş emri açma (kabul)** | ✔ | ✘ | ✔ |
| Teknisyen atama | ✔ | ✘ | ✔ |
| Arıza tespiti + tahmini ücret girme | ✘ | ✔ yalnızca kendi iş emri | ✔ her iş emri |
| Parça ekleme / kaldırma | ✘ | ✔ yalnızca kendi, açık iş emri | ✔ |
| Hizmet ekleme / ücret değiştirme / kaldırma | ✘ | ✔ yalnızca kendi, açık iş emri | ✔ |
| Ödeme alma (kapora / nihai / **iade**) | ✔ | ✘ | ✔ |
| Kabul fişi ve makbuz önizleme/yazdırma | ✔ | ✔ (detayı açabildiği iş emrinde) | ✔ |
| AI önerisi alma ve kategori onaylama | ✔ | ✔ yalnızca kendi iş emri | ✔ |
| Durum geçişleri | tablo 5.3 | tablo 5.3 | **hepsi** |
| **Yönetici müdahalesi** (tanımsız geçiş, neden zorunlu) | ✘ | ✘ | ✔ |
| Bakiyesi sıfır olmayan iş emrini teslim etme | ✘ | ✘ | ✔ (neden zorunlu) |
| Kapanmış (Teslim/İptal/Onarılamadı) iş emrinde parça, hizmet, tespit değiştirme | ✘ | ✘ | ✔ (neden zorunlu, denetim kaydı) |
| Parça/hizmet kataloğu, stok girişi ve düzeltme | ✘ | ✘ | ✔ |
| Kullanıcı ekleme, rol değiştirme, parola sıfırlama, pasifleştirme | ✘ | ✘ | ✔ |
| Raporlar | ✘ | ✘ | ✔ |

### 5.3 Durum geçişlerini kim yapar

Yönetici her geçişi yapabilir (tanımsız olanı "müdahale" olarak, neden girerek). Diğer roller yalnızca tanımlı geçişleri:

| Şu durumdan | Şu duruma | Kim |
| --- | --- | --- |
| Beklemede | İncelemede | Teknisyen |
| Beklemede | İptal | Resepsiyon |
| İncelemede | Onay Bekliyor (tespit + tahmini ücret şart) | Teknisyen |
| İncelemede | Onarılamadı | Teknisyen |
| İncelemede | İptal | Resepsiyon |
| Onay Bekliyor | Onarımda (müşteri onayı) | **Resepsiyon** |
| Onay Bekliyor | İptal | Resepsiyon |
| Onarımda | Hazır / Parça Bekliyor / Onay Bekliyor (ek ücret) / Onarılamadı | Teknisyen |
| Onarımda | İptal | Resepsiyon |
| Parça Bekliyor | Onarımda | Teknisyen |
| Parça Bekliyor | İptal | Resepsiyon |
| Hazır | Teslim Edildi | Resepsiyon |
| Onarılamadı | Teslim Edildi (cihaz iade) | Resepsiyon |
| İptal | Teslim Edildi (cihaz iade) | Resepsiyon |
| Teslim Edildi | (son durum, çıkış yok) | yalnızca Yönetici müdahalesi |

Mantık: **teknik işi teknisyen, müşteri ve para işini resepsiyon yapar.** Teknisyen iptal edemez, müşteri onayını yazamaz, teslim edemez. Resepsiyon inceleme/onarım ilerletemez.

### 5.4 Her rolün tipik günü

- **Resepsiyon:** müşteri gelir → müşteri/cihaz kaydı → yeni iş emri (şikâyet, aksesuar, ön durum, kilit ve veri kaybı onayı, muayene ücreti) → teknisyen atar → fiyat teklifi gelince müşteriye iletir, onayı alınca Onarımda'ya geçirir → kapora alır → cihaz Hazır olunca kalan ödemeyi alır → Teslim Edildi → makbuz.
- **Teknisyen:** "İş Emirlerim" listesinde atanan işi açar → İncelemede → arıza tespiti + tahmini ücret → Onay Bekliyor → (onaydan sonra) parça/hizmet ekler, stok düşer → Hazır. Parça yoksa Parça Bekliyor.
- **Yönetici:** her şeyi görür; stok ve kataloğu yönetir, kullanıcı açar, raporlara bakar; hata düzeltmek gerekirse neden girerek müdahale eder.

## 6. Arayüzden yapılabilecek işlemler

### Giriş ve ana pencere
- Kullanıcı adı + parola ile giriş. Yanlış parola ve bilinmeyen kullanıcı aynı mesajı verir; pasif hesap doğru parolayla "pasif" der.
- Ana pencere: solda role göre menü, üstte "Ad Soyad (Rol)", sağ üstte **Çıkış** (onay sorar). Pencere ve görev çubuğunda uygulama simgesi.

### Müşteriler ve Cihazlar (Resepsiyon, Yönetici)
- Ad ya da telefonla arama (Türkçe harf duyarsız: "ışık" = "IŞIK"; "0532", "+90 532…" ve kısmi numara bulunur), "Pasif kayıtları da göster".
- **Yeni Müşteri**, müşteri kartı: bilgi, **Düzenle**, **Pasifleştir/Aktifleştir**.
- Kart sekmeleri: **Cihazlar** (Yeni Cihaz, Düzenle, Pasifleştir; telefon ya da bilgisayar) ve **İş Emri Geçmişi**.
- Aynı telefon/IMEI/seri no daha önce varsa uyarı çıkar; onaylarsanız kaydeder.
- Açık iş emri olan müşteri/cihaz pasifleştirilemez (mesajda sayısı yazar). Cihazın sahibi sonradan değişmez, türü (telefon/bilgisayar) değişmez.

### İş Emirleri listesi
- Süzgeçler: **durum** (çoklu), **teknisyen** ("atanmamış" dahil), **açılış tarihi aralığı**; arama kutusu: iş emri no, müşteri adı, IMEI, seri no. **Süzgeçleri temizle**, **Yenile**, ‹ Önceki / Sonraki › (sayfa 50 kayıt).
- **Yeni İş Emri** (yalnızca Resepsiyon/Yönetici): müşteri ara/seç → cihaz seç (tek cihaz varsa otomatik; formdan yeni müşteri/cihaz eklenebilir) → isteğe bağlı **önceki iş emri** (aynı cihazın teslim edilmiş işi; garanti özeti hemen görünür) → arıza şikâyeti (zorunlu), aksesuar, ön durum, kilit/hesap onayı, veri kaybı bilgilendirmesi, muayene ücreti ve "alınır" kutusu → **İş Emri Aç**. Numara otomatik: `2026-000001` biçimi.
- Satıra **çift tık / Enter**: detay penceresi.

### İş emri detayı
- Üstte: müşteri, cihaz, IMEI, şikâyet, onaylar, tahmini ücret, **toplam – ödenen – bakiye**, kategori ve AI önerisi satırı.
- **Durumu Değiştir** (rol ve duruma göre yalnızca geçerli hedefler listelenir; müdahale seçilirse neden alanı açılır; Teslim Edildi'de sonuç ve bakiye kuralı; İptal/Onarılamadı'da muayene ücretini değiştirme), **Teknisyeni Ata**, **Tespiti Kaydet** (arıza tespiti + tahmini ücret).
- Sekmeler: **Parçalar** (Parça Ekle, Seçili Parçayı Kaldır), **Hizmetler** (Hizmet Ekle, Seçili Ücreti Değiştir, Seçiliyi Kaldır), **Ödemeler** (Ödemeyi Kaydet: kapora / nihai / iade; yöntem Nakit, Kart ya da Havale), **Durum geçmişi** (kim, ne zaman, hangi geçiş, müdahale işareti), **Kategori (AI)** (AI Önerisi Al, Kategoriyi Onayla, süre ve parça türü bilgisi), **Belgeler** (Kabul Fişini Önizle/Yazdır, Seçili Ödemenin Makbuzu).
- Teslim edilmiş + onarılmış işte **garanti bitiş tarihleri** (teslim tarihi + kalemin garanti günü) görünür.

### Parça ve Stok (Yönetici)
- Liste: stok, kritik eşik, birim fiyat, garanti günü, aktif. **Kritik stok** (stok ≤ eşik) kırmızı, pasif gri; "Yalnızca kritik stok" süzgeci.
- **Yeni Parça**, **Düzenle**, **Stok Girişi**, **Stok Düzeltme** (sayım farkı ±, sıfırın altına inemez), **Pasif / Aktif**. Stok kartta elle yazılmaz; yalnızca giriş/düzeltme ve iş emri kullanımıyla değişir, her değişiklik `StokHareketi` olarak kaydedilir.

### Hizmet Kalemleri (Yönetici)
- **Yeni Hizmet**, **Düzenle** (ad, varsayılan ücret, garanti günü), **Pasif / Aktif**. İş emrinde hizmet ücreti düzenlenebilir.

### Kullanıcılar (Yönetici)
- **Yeni Kullanıcı** (ad soyad, kullanıcı adı, parola ≥ 8 karakter, rol), **Rol Değiştir**, **Parola Sıfırla**, **Pasif / Aktif**.
- Korumalar: açık iş emri olan teknisyen pasifleştirilemez ve rolü değiştirilemez; son aktif yönetici pasifleştirilemez/rolü düşürülemez; yönetici kendini pasifleştiremez.

### Raporlar (Yönetici)
- Tarih aralığı + **Raporla**; sekmeler: **Aylık Gelir** (alınan, iade, net), **Açık İş Emirleri** (duruma göre adet), **En Çok Kullanılan Parçalar** (ilk 10, yalnızca onarılmış işler). **Önizle / Yazdır**: önizleme penceresinden PDF'e aktarılabilir.

## 7. İş kuralları (kısa liste)

- **Muayene ücreti:** kabulde belirlenir; onarım yapılırsa ayrıca eklenmez; İptal/Onarılamadı'da alınıp alınmayacağı geçiş sırasında değiştirilebilir.
- **Bakiye ve teslim:** bakiye = toplam − net ödenen. Bakiye ≠ 0 iken yalnızca Yönetici (neden girerek) teslim edebilir; fazla ödeme de ≠ 0 sayılır.
- **Nihai ödeme** güncel bakiyeyi aşamaz; **kapora** serbesttir; **iade**, net ödenenden fazla olamaz.
- **Kapanış kilidi:** İptal, Onarılamadı ve Teslim Edildi'de parça/hizmet/tespit değiştirilemez; yalnızca Yönetici neden girerek değiştirebilir ve bu ayrı tabloya denetim kaydı olarak yazılır. Ödeme (iade için) kapanmış iş emrine de eklenebilir.
- **Garanti:** parça ve işçilik için ayrı gün; yalnızca Teslim Edildi + Onarıldı işlerde gösterilir; 0 gün = garanti dışı. Süreler koda gömülü değil, kartlarda tanımlıdır.
- **Önceki iş emri (tekrar gelen cihaz):** aynı cihazın daha önce açılmış, teslim edilmiş işi seçilebilir.
- **Normalizasyon:** telefon (`+90 0532…` → `5321234567`, en az 7 rakam), IMEI (14–16 hane, Imei1 ≠ Imei2), seri no, arama adı (şapkalı harf, büyük/küçük harf farkı yok) kayıttan önce sadeleştirilir.
- **Stok:** parça eklenince stoktan düşer, kaldırılınca geri döner. Yetersiz stokta "Parça Bekliyor" durumu önerilir. İptal/Onarılamadı'da stok otomatik dönmez, uyarı verilir (elle düzeltme).

## 8. Sınırlar ve yapılmayanlar

**Kapsam dışı / yapılmadı**
- **A3/A4: teknisyen notunun AI ile düzenlenmesi** (isteğe bağlı kapsamdı, yapılmadı).
- **R3: teknisyen performans raporu** (R1, R2, R4 yapıldı).
- **Alt iş emri** (iş emrinin içinde ek iş): değerlendirildi, bilerek yapılmadı. Onarım sırasında ek arıza çıkarsa aynı iş emri yeni tespit ve ücretle yeniden Onay Bekliyor'a alınır.
- Yapılmayan diğer özellikler: SMS/e-posta bildirimi, müşteri sorgulama bağlantısı, garanti takip ekranı, terk/teslim alınmadı durumu, kalite kontrol adımı, dış servis, parça sipariş takibi, Kanban, ek AI özellikleri, e-fatura. Raporlar için ayrı Excel/PDF düğmesi yoktur; önizleme penceresinin Dışa Aktar menüsü kullanılır.
- Müşteri telefon şifresi gibi hassas bilgi saklanmaz (kabulde yalnızca "kilit kapatıldı mı" onayı).
- **Kurulum paketi:** Inno Setup ile self-contained bir `setup.exe` üretilebilir (`installer/derle.ps1`); DevExpress deneme şartları nedeniyle hazır dosya dağıtılmaz, kendiniz derlersiniz. Ayrıntı: [neon-ve-kurulum.md](./neon-ve-kurulum.md).

**Bilinen sınırlar**
- Alan kuralları **uluslararası kaynaklara** dayanır, Türkiye'de bir servisle doğrulanmadı; mevzuat kuralları (garanti süresi, azami tamir süresi) koda sabit yazılmadı.
- AI: serbest metindeki ad-soyad maskelenmez; Gemini ücretsiz katmanında içerik Google tarafından kullanılabilir; kota dolarsa "AI kullanılamıyor" der; kalite ölçümü yapılmadı (küçük canlı örnek).
- Yazdırma/önizleme penceresi otomatik testle sınanmadı (elle denenir). Kabul fişindeki veri kaybı metni genel bir metindir, hukuki bağlayıcılığı yoktur.
- Eşzamanlılık: iş emri işlemleri satır kilidiyle, her kayıt güncellemesi `xmin` ile eşzamanlı yazmayı yakalar. Müşteri ve cihaz düzenleme formları ayrıca açıldıkları andaki sürümü taşır; form açıkken başkası kaydı değiştirmişse kayıt reddedilir. Parça ve hizmet düzenleme pencereleri ile rol değişimi liste satırından açıldığı için yalnızca eşzamanlı yazmayı yakalar (iki yöneticinin aynı anda düzenlemesi beklenmez). Kalan sınırlar: **yeni iş emri açma ile pasifleştirme arasında çok dar bir yarış** ve iki yöneticinin birbirini aynı anda pasifleştirmesi (veri bozulmaz, görünür tutarsızlık olabilir).
- Aynı parça iş emrine iki ayrı satır olarak eklenebilir (birleştirme uyarısı yok). `IsEmriNo` numaraları sequence'ten gelir: boşluk olabilir, yıllık sıfırlanmaz.
- Girdi penceresinde hatalı alan işaretlenmez; hata mesaj kutusunda gösterilir, değerler yeniden girilir.
- Detay penceresi sabit boyutlu; küçük ekranda taşabilir.
- **DevExpress deneme sürümü:** filigran ve zaman zaman "About DevExpress" penceresi çıkar (deneme ~16 Ocak 2027'de biter). Gerçek kullanım için lisans gerekir.

## 9. Nasıl çalıştırılır

Ayrıntı: [README](../README.md).

- Veritabanı (geliştirme): `docker compose up -d` (PostgreSQL 16), migration: `dotnet ef database update`. Kurulum paketi ise bulutta Neon'a (PostgreSQL 18) bağlanabilir; açılışta şema otomatik güncellenir ([neon-ve-kurulum.md](./neon-ve-kurulum.md)).
- Demo verisi: `tools/DemoVeri`, boş bir veritabanına uydurma kayıtlar ile `resepsiyon1`, `teknisyen1` ve `teknisyen2` hesaplarını verdiğiniz parolayla ekler. Yönetici hesabı User Secrets'taki ayardan oluşur.
- Test: `dotnet test` (1.392 test; Docker açık olmalı).
- Sırlar (bağlantı parolası, Gemini anahtarı, yönetici parolası) User Secrets'ta; repoda yok.
