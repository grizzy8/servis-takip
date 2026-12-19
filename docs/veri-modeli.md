# Veri Modeli

Servis Takip'in PostgreSQL şeması: 14 tablo ve bir sequence. Kaynağı EF Core migration'larıdır; bu belge onların okunabilir özetidir. `B2`, `O7` gibi kimlikler [gereksinimler](./gereksinimler.md) belgesini gösterir.

Tablo ve alan adları Türkçe karakter içermez ve koddaki sınıf adlarıyla aynıdır.

## 1. İlişki Diyagramı

```mermaid
erDiagram
    Musteri ||--o{ Cihaz : "sahip"
    Cihaz ||--o{ IsEmri : "onarim"
    IsEmri |o--o{ IsEmri : "onceki"
    Kullanici ||--o{ IsEmri : "olusturan"
    Kullanici |o--o{ IsEmri : "teknisyen"
    ArizaKategorisi |o--o{ IsEmri : "onayli kategori"
    ArizaKategorisi |o--o{ IsEmri : "AI onerisi"
    ArizaKategorisi ||--o{ KategoriParcaEslemesi : "olasi parca turu"
    IsEmri ||--o{ IsEmriDurumGecmisi : "gecmis"
    IsEmri ||--o{ KapanisKilidiMudahalesi : "denetim"
    IsEmri ||--o{ KullanilanParca : "parca satiri"
    IsEmri ||--o{ IsEmriHizmeti : "hizmet satiri"
    IsEmri ||--o{ Odeme : "odeme"
    IsEmri |o--o{ StokHareketi : "kullanim"
    Parca ||--o{ KullanilanParca : "kullanilan"
    Parca ||--o{ StokHareketi : "hareket"
    HizmetKalemi ||--o{ IsEmriHizmeti : "uygulanan"
    Kullanici ||--o{ IsEmriDurumGecmisi : "degistiren"
    Kullanici ||--o{ KapanisKilidiMudahalesi : "yapan"
    Kullanici ||--o{ Odeme : "alan"
    Kullanici ||--o{ StokHareketi : "yapan"
```

## 2. Enum'lar

| Enum | Değerler |
| --- | --- |
| `Rol` | Resepsiyon, Teknisyen, Yonetici |
| `CihazTuru` | Telefon, Bilgisayar |
| `IsEmriDurumu` | Beklemede, Incelemede, OnayBekliyor, Onarimda, ParcaBekliyor, Hazir, TeslimEdildi, Onarilamadi, Iptal |
| `IsEmriSonucu` | Onarildi, Onarilamadi, Iptal |
| `OdemeTuru` | Kapora, Nihai, Iade |
| `OdemeYontemi` | Nakit, Kart, Havale |
| `StokHareketTuru` | Giris, IsEmriKullanim, IsEmriGeriAlma, Duzeltme |
| `AiSonucDurumu` | Cagrilmadi, Kapali, EminDegil, Onerildi |

Veritabanında metin olarak saklanırlar ve her sütunun izinli değerleri CHECK ile sınırlıdır. Bir değerin adı değişirse migration mevcut veriyi de güncellemelidir.

## 3. Tablolar

Ortak kurallar:

- Her tablonun birincil anahtarı `Id`'dir (otomatik artan `int`); tablolarda ayrıca yazılmadı.
- **Zorunlu** sütunu "evet" ise alan `NOT NULL`'dır.
- Tarih-saat alanları `timestamptz`'dir ve UTC saklanır (G11).
- Yabancı anahtarların hepsi `ON DELETE RESTRICT`'tir.
- `Surum` fiziksel bir sütun değildir; PostgreSQL'in sistem sütunu `xmin`'in eşlemesidir (B4).

### Kullanici

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| KullaniciAdi | varchar(64) | evet | benzersiz |
| ParolaHash | varchar(256) | evet | BCrypt özeti (K1) |
| AdSoyad | varchar(200) | evet | |
| Rol | varchar(32) | evet | `Rol` |
| Aktif | boolean | evet | silme yerine (K3) |
| Surum | xmin | evet | eşzamanlılık belirteci |

### Musteri

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| AdSoyad | varchar(200) | evet | |
| Telefon | varchar(40) | evet | kullanıcının yazdığı hâliyle |
| TelefonNorm | varchar(40) | evet | normalize hâli (§8); benzersiz değil, tekrarda uyarı verilir (M3) |
| AramaAdi | varchar(200) | evet | `AdSoyad`'ın arama hâli (§8) |
| Eposta | varchar(254) | hayır | |
| Not | varchar(2000) | hayır | |
| Aktif | boolean | evet | silme yerine (M4) |
| Surum | xmin | evet | eşzamanlılık belirteci |

### Cihaz

`Telefon` ve `Bilgisayar` sınıfları bu tek tabloda tutulur (TPH); `Tur` ayırt eder.

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| MusteriId | int | evet | → Musteri; sonradan değişmez (C5) |
| Tur | varchar(16) | evet | `CihazTuru` |
| Marka | varchar(100) | evet | |
| Model | varchar(100) | evet | |
| SeriNo | varchar(64) | hayır | normalize (§8) |
| Imei1 | varchar(20) | hayır | yalnızca Telefon; yalnızca rakam |
| Imei2 | varchar(20) | hayır | yalnızca Telefon (çift SIM) |
| DonanimNotu | varchar(1000) | hayır | yalnızca Bilgisayar |
| Aktif | boolean | evet | silme yerine (C4) |
| Surum | xmin | evet | eşzamanlılık belirteci |

### ArizaKategorisi

İlk açılışta altı kategori oluşturulur: Ekran, Batarya, Şarj soketi, Sıvı teması, Yazılım, Anakart.

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| Ad | varchar(100) | evet | benzersiz |
| TahminiSureSaat | int | evet | kategoriye bağlı tahmini süre (A1) |
| Aktif | boolean | evet | |

### KategoriParcaEslemesi

Onaylanan kategori için gösterilecek olası parça türleri (A1).

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| ArizaKategorisiId | int | evet | → ArizaKategorisi |
| ParcaTuru | varchar(64) | evet | `Parca.ParcaTuru` ile metin olarak eşleşir (§11) |

### Parca

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| Ad | varchar(200) | evet | |
| ParcaTuru | varchar(64) | evet | arayüzde listeden seçilir (P1) |
| UyumluModelNotu | varchar(500) | hayır | |
| StokMiktari | int | evet | yalnızca stok hareketiyle birlikte değişir (P1, P2) |
| BirimFiyat | numeric(12,2) | evet | güncel katalog fiyatı |
| KritikStokEsigi | int | evet | P5 |
| VarsayilanGarantiGun | int | evet | 0 = garanti dışı |
| Aktif | boolean | evet | silme yerine (P6) |
| Surum | xmin | evet | eşzamanlılık belirteci |

### StokHareketi

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| ParcaId | int | evet | → Parca |
| Miktar | int | evet | işaretli: giriş +, çıkış − (§7) |
| Tur | varchar(32) | evet | `StokHareketTuru` |
| IsEmriId | int | hayır | → IsEmri; **yalnızca iş emri hareketlerinde doludur** (§7) |
| KullaniciId | int | evet | → Kullanici |
| Tarih | timestamptz | evet | |
| Not | varchar(500) | hayır | |

### HizmetKalemi

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| Ad | varchar(200) | evet | |
| VarsayilanUcret | numeric(12,2) | evet | |
| VarsayilanGarantiGun | int | evet | 0 = garanti dışı |
| Aktif | boolean | evet | silme yerine (H3) |
| Surum | xmin | evet | eşzamanlılık belirteci |

### IsEmri

Merkez tablo. Müşteri ayrıca tutulmaz, cihaz üzerinden bulunur.

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| IsEmriNo | varchar(32) | evet | benzersiz; `{yıl}-{sıra, 6 hane}`. Sıra `IsEmriNoSirasi` sequence'inden, yıl öneki uygulamadan gelir (I1) |
| CihazId | int | evet | → Cihaz |
| TeknisyenId | int | hayır | → Kullanici; atanmamışsa boş (I2) |
| OlusturanId | int | evet | → Kullanici |
| Durum | varchar(32) | evet | `IsEmriDurumu` |
| Sonuc | varchar(32) | hayır | `IsEmriSonucu`; yalnızca Teslim Edildi'de dolu (I8) |
| AcilisTarihi | timestamptz | evet | |
| TeslimTarihi | timestamptz | hayır | yalnızca Teslim Edildi'de dolu (I8) |
| ArizaSikayeti | varchar(2000) | evet | müşterinin anlattığı sorun; AI'nın girdisi |
| Aksesuarlar | varchar(1000) | hayır | |
| OnDurum | varchar(1000) | hayır | |
| KilitHesapOnayi | boolean | evet | |
| VeriKaybiOnayi | boolean | evet | |
| ArizaTespiti | varchar(2000) | hayır | teknisyenin bulgusu (I3) |
| TahminiUcret | numeric(12,2) | hayır | teklif; toplam hesabına girmez (I3) |
| MuayeneUcreti | numeric(12,2) | evet | |
| MuayeneUcretiAlinir | boolean | evet | onarımsız kapanışta toplamı belirler (O2) |
| OncekiIsEmriId | int | hayır | → IsEmri; aynı cihazın önceki işi (I6) |
| OnayliKategoriId | int | hayır | → ArizaKategorisi; kullanıcının onayladığı (A2) |
| AiOnerilenKategoriId | int | hayır | → ArizaKategorisi; modelin ilk önerisi (A2) |
| AiSonucDurumu | varchar(32) | evet | `AiSonucDurumu`; öneri yoksa nedenini gösterir |
| Surum | xmin | evet | eşzamanlılık belirteci |

### IsEmriDurumGecmisi

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| IsEmriId | int | evet | → IsEmri |
| EskiDurum | varchar(32) | hayır | yalnızca açılış satırında boş (I5) |
| YeniDurum | varchar(32) | evet | |
| KullaniciId | int | evet | → Kullanici |
| Tarih | timestamptz | evet | |
| YoneticiMudahalesi | boolean | evet | D3 |
| Neden | varchar(1000) | hayır | müdahalede zorunlu (§7) |

### KapanisKilidiMudahalesi

Yöneticinin kapanış kilidini aşarak yaptığı her değişikliğin denetim kaydı (B2).

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| IsEmriId | int | evet | → IsEmri |
| KullaniciId | int | evet | → Kullanici |
| Tarih | timestamptz | evet | |
| Islem | varchar(200) | evet | ne yapıldı, örn. "Parça eklendi" |
| Neden | varchar(1000) | evet | |

### KullanilanParca

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| IsEmriId | int | evet | → IsEmri |
| ParcaId | int | evet | → Parca |
| Adet | int | evet | |
| BirimFiyat | numeric(12,2) | evet | eklendiği andaki fiyat (B3) |
| GarantiGun | int | evet | eklendiği andaki süre (B3) |
| EklenmeTarihi | timestamptz | evet | |

### IsEmriHizmeti

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| IsEmriId | int | evet | → IsEmri |
| HizmetKalemiId | int | evet | → HizmetKalemi |
| Ucret | numeric(12,2) | evet | katalogdan gelir, iş emrinde değiştirilebilir (H2) |
| GarantiGun | int | evet | eklendiği andaki süre (B3) |
| EklenmeTarihi | timestamptz | evet | |

### Odeme

| Alan | Tip | Zorunlu | Not |
| --- | --- | --- | --- |
| IsEmriId | int | evet | → IsEmri |
| Tur | varchar(32) | evet | `OdemeTuru` |
| Yontem | varchar(32) | evet | `OdemeYontemi` |
| Tutar | numeric(12,2) | evet | her zaman pozitif; işaretini `Tur` belirler |
| Tarih | timestamptz | evet | |
| KullaniciId | int | evet | → Kullanici |
| Not | varchar(500) | hayır | |

**Saklanmayan değerler:** toplam ücret, net ödenen ve bakiye. Her seferinde O1–O4 formülüyle hesaplanır, böylece saklanan değerle kalemler birbirinden ayrışamaz.

## 4. Bütünlük Kuralları

Veritabanının koruduğu kurallar §7'dedir. Aşağıdakiler birden fazla satıra ya da role baktığı için uygulama kodundadır:

| Kural | Nerede | Gereksinim |
| --- | --- | --- |
| Durum geçişleri ve rolleri | `IsEmriDurum` türevleri | D2, D5 |
| Kapanış kilidi ve denetim kaydı | `IsEmri.KapanisKilidiniUygula` | B2 |
| Onay Bekliyor'dan önce tespit ve tahmini ücret | `IsEmri.DurumDegistir` | I3 |
| Önceki iş emri daha erken açılmış ve teslim edilmiş olmalı | `IsEmriAcmaServisi` | I6 |
| İade net ödemeyi, nihai ödeme bakiyeyi aşamaz | `Odeme`, `OdemeServisi` | O3, O8 |
| Pasif kayıt yeni iş emrinde kullanılamaz | `IsEmriAcmaServisi`, `KullanilanParca`, `IsEmriHizmeti` | B1 |
| Açık iş emri olan kayıt pasifleştirilemez | `KayitDurumServisi`, `KullaniciYonetimServisi` | K3, M4, C4 |
| Üst sınırlar (para, garanti, stok) ve en az uzunluklar | `AlanSinirlari`, `Guard` | G7 |

Satırı gerçekten silinebilen iki tablo vardır: `KullanilanParca` ve `IsEmriHizmeti` (iş emrinden kaldırma). Parça kaldırmanın izi `StokHareketi`'nde kalır.

## 5. Durum Yapısı

Veritabanında `Durum` yalnızca metindir; geçiş mantığı koddadır. Soyut `IsEmriDurum` sınıfından türeyen dokuz sınıf vardır (`BeklemedeDurumu`, `OnarimdaDurumu` …). Her sınıf kendi izinli geçişlerini, geçişi yapabilecek rolü ve kapanış kilidi olup olmadığını bilir.

Alternatif, tek bir geçiş sözlüğüydü: daha az kod, ama duruma özgü davranış (örneğin kilit) ayrı `if`'lere dağılırdı. İki yaklaşımda da şema aynıdır. Geçiş tablosu: [gereksinimler, bölüm 5](./gereksinimler.md).

## 6. Tasarım Kararları

| Karar | Gerekçe |
| --- | --- |
| İş emrinde `MusteriId` yok | Müşteri cihazdan bulunur; iki alanın çelişme ihtimali kalmaz (C5) |
| Cihazlar tek tabloda (TPH) | İki tür yalnızca üç sütunda ayrışır; listeleme birleştirme gerektirmez |
| `StokMiktari` hem sütun hem hareket toplamı | Stok denetimi tek satırda, atomik yapılır; ikisi aynı işlemde yazılır |
| `ParcaTuru` ayrı tablo değil, metin | Tür sayısı az; arayüz listeden seçtirir (bedeli §11'de) |
| Enum'lar metin | Tablo doğrudan okunabilir; CHECK hatalı değeri engeller |
| AI önerisi ile onaylı kategori ayrı | Modelin ne sıklıkta doğru bildiği sonradan ölçülebilir |
| Eşzamanlılık için `xmin` | Ek sütun ve elle artırma gerekmez |

Geliştirme ortamı PostgreSQL 16'dır. Şema PostgreSQL 18'de (Neon) de kurulup çalıştırıldı.

## 7. Ek Kısıtlar

**CHECK kısıtları**

| Kısıt | Kural |
| --- | --- |
| `CK_IsEmri_TeslimTutarliligi` | `Durum` Teslim Edildi ise `Sonuc` ve `TeslimTarihi` dolu, değilse ikisi de boş |
| `CK_IsEmri_KendisiOncekiOlamaz` | `OncekiIsEmriId` kendi `Id`'si olamaz |
| `CK_IsEmri_AiOneriTutarliligi` | `AiOnerilenKategoriId` yalnızca `AiSonucDurumu` Onerildi iken dolu |
| `CK_IsEmri_MuayeneUcreti`, `CK_IsEmri_TahminiUcret` | ≥ 0 |
| `CK_IsEmriDurumGecmisi_DurumFarkli` | eski ve yeni durum aynı olamaz |
| `CK_IsEmriDurumGecmisi_MudahaleNedeni` | yönetici müdahalesinde `Neden` dolu |
| `CK_Cihaz_TureOzguAlanlar` | Telefon'da `DonanimNotu`, Bilgisayar'da `Imei1` ve `Imei2` boş |
| `CK_StokHareketi_MiktarIsareti` | Giris ve IsEmriGeriAlma > 0, IsEmriKullanim < 0, Duzeltme ≠ 0 |
| `CK_StokHareketi_IsEmriTutarliligi` | `IsEmriId` yalnızca IsEmriKullanim ve IsEmriGeriAlma'da dolu |
| `CK_Parca_StokMiktari`, `CK_Parca_KritikStokEsigi`, `CK_Parca_BirimFiyat`, `CK_Parca_VarsayilanGarantiGun` | ≥ 0 |
| `CK_HizmetKalemi_VarsayilanUcret`, `CK_HizmetKalemi_VarsayilanGarantiGun` | ≥ 0 |
| `CK_IsEmriHizmeti_Ucret`, `CK_IsEmriHizmeti_GarantiGun` | ≥ 0 |
| `CK_KullanilanParca_BirimFiyat`, `CK_KullanilanParca_GarantiGun` | ≥ 0 |
| `CK_KullanilanParca_Adet`, `CK_Odeme_Tutar`, `CK_ArizaKategorisi_TahminiSureSaat` | > 0 |
| `CK_Kullanici_Rol`, `CK_Cihaz_Tur`, `CK_IsEmri_Durum`, `CK_IsEmri_Sonuc`, `CK_IsEmri_AiSonucDurumu`, `CK_IsEmriDurumGecmisi_EskiDurum`, `CK_IsEmriDurumGecmisi_YeniDurum`, `CK_Odeme_Tur`, `CK_Odeme_Yontem`, `CK_StokHareketi_Tur` | yalnızca §2'deki enum değerleri |

**Benzersizlik:** `Kullanici.KullaniciAdi`, `IsEmri.IsEmriNo`, `ArizaKategorisi.Ad`, `KategoriParcaEslemesi (ArizaKategorisiId, ParcaTuru)`.

**Bileşik yabancı anahtar:** `IsEmri (OncekiIsEmriId, CihazId)` → `IsEmri (Id, CihazId)`. Önceki iş emrinin aynı cihaza ait olmasını veritabanı da garanti eder. Hedefi `AK_IsEmri_Id_CihazId` benzersiz anahtarıdır.

## 8. Normalizasyon

Kurallar tek yerdedir (`Normalizer`) ve kayıttan önce uygulanır; veritabanı collation'ına ya da `ILIKE`'a güvenilmez.

| Alan | Kural | Örnek |
| --- | --- | --- |
| Telefon → `TelefonNorm` | Rakam dışı atılır. Baştaki `00` atılır. Sonra 12 haneli `90…`, 13 haneli `900…` ve 11 haneli `0…` önekleri kaldırılır. Diğer numaralar (yabancı) olduğu gibi kalır. | `0532 123 45 67`, `+90 532 123 45 67`, `+90 0532 123 45 67`, `0090 532 123 45 67` → `5321234567` |
| IMEI | Yalnızca rakam; rakam yoksa boş | `35-209900-176148-1` → `352099001761481` |
| Seri no | Kırpılır, büyük harf | ` abc12 ` → `ABC12` |
| `AdSoyad` → `AramaAdi` | Küçük harf; `ı`, `İ`, `I` → `i`; ş, ğ, ü, ö, ç ve şapkalı harfler sade harfe iner | `Hâlil IŞIK` → `halil isik` |
| Kullanıcı adı | Kırpılır, küçük harf | `Admin` → `admin` |

`TelefonNorm` ve `AramaAdi` türetilmiş alanlardır: yalnızca `Musteri` sınıfı, kaynak alanla birlikte yeniden hesaplar.

## 9. İşlem ve Eşzamanlılık

- **İş emrine yazan her işlem satırı kilitler.** Parça, hizmet, ödeme, tespit, atama ve durum işlemleri tek transaction'da çalışır ve `SELECT … FOR UPDATE` ile `IsEmri` satırını kilitleyerek başlar. Kapanış kilidi, bakiye ve iade sınırı bundan sonra denetlenir. `Surum` tek başına yetmez: alt kayıt eklemek `IsEmri` satırını değiştirmez.
- **Kilit sırası her yerde aynıdır:** önce `IsEmri`, sonra `Parca`. Farklı sırada kilit alan iki işlem birbirini sonsuza dek bekleyebilir (deadlock). Stok girişi ve düzeltmesi yalnızca `Parca`'yı kilitler.
- **Stok düşümü atomiktir:** `UPDATE "Parca" SET "StokMiktari" = "StokMiktari" - @n WHERE "Id" = @id AND "StokMiktari" >= @n`. Etkilenen satır yoksa stok yetersizdir ve tüm işlem geri alınır. `StokHareketi` aynı transaction'dadır.
- **Bayat güncelleme reddedilir.** `Surum` altı tabloda vardır: `IsEmri`, `Parca`, `Musteri`, `Cihaz`, `HizmetKalemi`, `Kullanici`.
- **AI çağrısı kilit dışındadır.** Şikâyet kısa bir kilitle okunur, model kilitsiz çağrılır, sonuç ikinci bir kısa kilitle yazılır.
- **`DbContext` işlem başına kısa ömürlüdür** (`IDbContextFactory`).
- **Toplam ve bakiye formülü tek yerdedir** (`Ucretlendirme`). Liste sorgusu yalnızca ham toplamları getirir; formül SQL'e kopyalanmaz, satır başına ek sorgu yapılmaz.
- **Şema uygulama açılışında güncellenir** (`VeritabaniHazirlayici`); güncelse işlem yapmaz.

## 10. İndeksler

Benzersizlik kısıtlarının ve yabancı anahtarların indekslerine ek olarak:

| İndeks | Amaç |
| --- | --- |
| `IsEmri (Durum, AcilisTarihi)`, `IsEmri (TeknisyenId, Durum)` | iş emri listesi ve süzgeçleri (I4) |
| `Musteri (TelefonNorm)`, `Musteri (AramaAdi)` | tekrar uyarısı ve arama (M1, M3) |
| `Cihaz (Imei1)`, `Cihaz (Imei2)`, `Cihaz (SeriNo)` | tekrar uyarısı (C3) |
| `Odeme (Tarih)` | aylık gelir (R1) |
| `IsEmriDurumGecmisi (IsEmriId, Tarih)`, `IsEmriDurumGecmisi (YeniDurum, Tarih)` | durum geçmişi; duruma göre süre sorguları |
| `KapanisKilidiMudahalesi (IsEmriId, Tarih)` | denetim kayıtları |
| `StokHareketi (ParcaId, Tarih)` | stok geçmişi |

## 11. Bilinen Sınırlar

- **Parça türü eşlemesinde yabancı anahtar yok.** `KategoriParcaEslemesi.ParcaTuru`, `Parca.ParcaTuru` ile metin olarak eşleşir; farklı yazılırsa öneri sessizce boş gelir.
- **Numaralarda boşluk olabilir.** Sequence geri alınan işlemde tüketilmiş sayılır. Sıra yıl başında sıfırlanmaz; yalnızca yıl öneki değişir.
- **Stok ile hareket toplamı**, veritabanına elle müdahale edilirse ayrışabilir. Denetleyen bir ekran yok (R7).
- **Üst sınırlar yalnızca uygulamadadır.** Veritabanı eksi değeri engeller, ama 3650 günlük garanti gibi üst sınırları bilmez.
- **Dar bir yarış:** pasifleştirme ile aynı anda yeni iş emri açılırsa, pasif kayda bağlı açık iş emri oluşabilir. İki yönetici aynı anda birbirini pasifleştirebilir.
- **Ad araması** içerik araması olduğu için indeksten tam yararlanamaz; küçük veri hacminde sorun değildir.
