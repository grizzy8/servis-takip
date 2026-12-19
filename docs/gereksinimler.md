# Gereksinimler

Servis Takip'in uyduğu kurallar ve her birinin uygulanma durumu. Kod yorumlarındaki `B2`, `O1` gibi kimlikler bu belgeyi gösterir.

İlgili belgeler: [alan sözlüğü](./alan-sozlugu.md) (terimler), [veri modeli](./veri-modeli.md) (tablolar ve kısıtlar), [proje anlatımı](./proje-anlatimi.md) (mimari, ekranlar, yetki matrisi).

## Nasıl okunur

Kimlik, **bölüm harfi + sıra numarasıdır**. Harf bölümün adından gelir:

| Harf | Bölüm | Harf | Bölüm |
| --- | --- | --- | --- |
| **K** | Kullanıcı ve yetki | **O** | Ödeme ve ücret |
| **M** | Müşteri | **GR** | Garanti |
| **C** | Cihaz | **B** | Bütünlük (veri bütünlüğü) |
| **I** | İş emri | **A** | AI (yapay zekâ) |
| **D** | Durum akışı | **R** | Raporlar |
| **P** | Parça ve stok | **G** | Genel ve teknik |
| **H** | Hizmet kalemleri | | |

Yeni kural ilgili bölümün sonuna, sıradaki numarayla eklenir. Kullanılmış bir numara başka bir kurala verilmez.

**Durum:** *Yapıldı*, *Kısmen* (eksik kalan yanı yazılır) ya da *Yapılmadı*.

## 1. Kullanıcı ve Yetki (K)

| No | Gereksinim | Durum |
| --- | --- | --- |
| K1 | Kullanıcı, kullanıcı adı ve parolayla giriş yapar. Parola düz metin saklanmaz (BCrypt özeti). Bilinmeyen kullanıcı ile yanlış parola aynı mesajı verir; pasif hesap doğru parolayla "pasif" mesajı alır. | Yapıldı |
| K2 | Üç sabit rol vardır: Resepsiyon, Teknisyen, Yönetici. Menüde yalnızca rolün sayfaları görünür. | Yapıldı |
| K3 | Yönetici kullanıcı ekler, rolünü değiştirir, parolasını sıfırlar, pasifleştirir. Açık iş emri olan teknisyen pasifleştirilemez ve rolü değiştirilemez. Son aktif yönetici pasifleştirilemez ve rolü düşürülemez; yönetici kendi hesabını pasifleştiremez. | Yapıldı |
| K4 | Rolünün yetkisi olmayan işlem engellenir ve anlaşılır mesaj verilir. | Kısmen |

**K4'ün sınırı:** iş emri işlemleri, yönetim, pasifleştirme ve raporlarda rol servis katmanında denetlenir. Müşteri ve cihaz **ekleme/düzenleme** ile iş emri **listesinde** ise kısıt sunum katmanındadır (menü ve presenter); bu servis metotları rol parametresi almaz.

## 2. Müşteri (M)

| No | Gereksinim | Durum |
| --- | --- | --- |
| M1 | Müşteri eklenir, düzenlenir ve ad ya da telefonla aranır. Ad araması Türkçe büyük/küçük harften ve şapkalı harften bağımsızdır ("IŞIK" ile "ışık" eşleşir). | Yapıldı |
| M2 | Müşteri kartında cihazları ve iş emri geçmişi görünür. | Yapıldı |
| M3 | Aynı telefonla ikinci kayıt açılırken uyarı verilir; kullanıcı onaylarsa kaydedilir. Telefon önce normalize edilir ("0532 123 45 67" ile "+90 532 123 45 67" aynı sayılır). | Yapıldı |
| M4 | Müşteri silinmez, pasifleştirilir. Açık iş emri varsa pasifleştirilemez. | Yapıldı |

## 3. Cihaz (C)

| No | Gereksinim | Durum |
| --- | --- | --- |
| C1 | Cihaz bir müşteriye bağlı olarak eklenir: tür (telefon/bilgisayar), marka, model, seri no. Tür sonradan değişmez. | Yapıldı |
| C2 | Türe özgü alanlar tutulur. Telefon: IMEI 1 ve isteğe bağlı IMEI 2 (ikisi aynı olamaz). Bilgisayar: donanım notu. | Yapıldı |
| C3 | Aynı IMEI ya da seri no ikinci kez girilirse uyarı verilir; kullanıcı onaylarsa kaydedilir. Denetim IMEI 1 ve IMEI 2'nin ikisine de bakar. | Yapıldı |
| C4 | Cihaz silinmez, pasifleştirilir. Açık iş emri varsa pasifleştirilemez. | Yapıldı |
| C5 | Cihazın sahibi değiştirilemez; yeni sahip için yeni cihaz kaydı açılır. Böylece eski iş emirleri başka müşteriye kaymaz. | Yapıldı |

## 4. İş Emri (I)

| No | Gereksinim | Durum |
| --- | --- | --- |
| I1 | Resepsiyon ya da Yönetici iş emri açar: cihaz, arıza şikâyeti (zorunlu), aksesuarlar, ön durum, kilit/hesap onayı, veri kaybı bilgilendirmesi, muayene ücreti ve alınıp alınmayacağı. Numara otomatik verilir: `2026-000123` (yıl Türkiye saatine göre). | Yapıldı |
| I2 | Teknisyeni Resepsiyon ya da Yönetici atar; Teslim Edildi'ye kadar değiştirebilir. Yalnızca aktif bir Teknisyen atanabilir. | Yapıldı |
| I3 | Teknisyen arıza tespitini ve tahmini ücreti girer. Tespit Beklemede'de girilemez. **Onay Bekliyor'a geçmek için ikisi de dolu olmalıdır** (0 ₺ geçerli); bu şarttan yalnızca tanımsız geçişi neden girerek yapan Yönetici muaftır. | Yapıldı |
| I4 | İş emirleri listelenir; duruma, teknisyene ("atanmamış" dahil) ve açılış tarihine göre süzülür; iş emri no, müşteri adı, IMEI ya da seri no ile aranır. | Yapıldı |
| I5 | Her durum değişikliği geçmişe yazılır: kim, ne zaman, hangi durumdan hangisine, yönetici müdahalesi mi, neden. Durum ve geçmiş aynı işlemde kaydedilir; açılışta eski durumu boş ilk satır oluşur. | Yapıldı |
| I6 | Tekrar gelen cihazda önceki iş emri seçilebilir. Seçilen kayıt aynı cihaza ait, daha önce açılmış ve Teslim Edildi olmalıdır. Seçim sırasında garanti kapsamı gösterilir (GR1). | Yapıldı |
| I7 | Kabulde yazdırılabilir kabul fişi üretilir; müşteri ve teslim alan için imza alanı taşır. | Yapıldı |
| I8 | Teslim Edildi'ye geçişte teslim tarihi ve sonuç yazılır: Hazır → Onarıldı, Onarılamadı → Onarılamadı, İptal → İptal. Yönetici başka bir durumdan teslim ederse sonucu kendisi seçer. | Yapıldı |

## 5. Durum Akışı (D)

| No | Gereksinim | Durum |
| --- | --- | --- |
| D1 | Dokuz durum vardır: Beklemede, İncelemede, Onay Bekliyor, Onarımda, Parça Bekliyor, Hazır, Teslim Edildi, Onarılamadı, İptal. | Yapıldı |
| D2 | Yalnızca aşağıdaki tabloda tanımlı geçişler yapılabilir; diğerleri anlaşılır mesajla reddedilir. | Yapıldı |
| D3 | **Yönetici müdahalesi:** Yönetici tanımsız bir geçişi neden girerek yapabilir; geçmişte işaretlenir. Teslim Edildi'den geri alınırsa sonuç ve teslim tarihi temizlenir. | Yapıldı |
| D4 | Bakiye sıfırdan farklıysa (fazla ödeme dahil) Resepsiyon teslim edemez; yalnızca Yönetici neden girerek edebilir. Bakiye, geçişten **sonraki** duruma göre ve iş emri kilitliyken hesaplanır. | Yapıldı |
| D5 | Her geçişi yapabilecek rol tabloda tanımlıdır. Teknisyen yalnızca **kendine atanan** iş emrini görür ve yalnızca onda işlem yapar. | Yapıldı |

### Rol × Geçiş Tablosu

Yönetici bu geçişlerin hepsini yapabilir. Tablo, geçişi yapabilecek diğer rolü gösterir.

| Geçiş | Resepsiyon | Teknisyen |
| --- | --- | --- |
| Beklemede → İncelemede | | ✓ |
| Beklemede → İptal | ✓ | |
| İncelemede → Onay Bekliyor | | ✓ |
| İncelemede → Onarılamadı | | ✓ |
| İncelemede → İptal | ✓ | |
| Onay Bekliyor → Onarımda (müşteri onayı) | ✓ | |
| Onay Bekliyor → İptal | ✓ | |
| Onarımda → Hazır | | ✓ |
| Onarımda → Parça Bekliyor | | ✓ |
| Onarımda → Onay Bekliyor (ek arıza ya da ek ücret) | | ✓ |
| Onarımda → Onarılamadı | | ✓ |
| Onarımda → İptal | ✓ | |
| Parça Bekliyor → Onarımda | | ✓ |
| Parça Bekliyor → İptal | ✓ | |
| Hazır → Teslim Edildi | ✓ | |
| Onarılamadı → Teslim Edildi (cihaz iadesi) | ✓ | |
| İptal → Teslim Edildi (cihaz iadesi) | ✓ | |

Teslim Edildi son durumdur. Hazır → Onarımda (son kontrolde sorun çıkarsa) tanımlı değildir; yönetici müdahalesiyle yapılır.

## 6. Parça ve Stok (P)

Parça kartını ve stoğu yalnızca Yönetici yönetir. İş emrine parçayı Teknisyen (kendi iş emrinde) ya da Yönetici ekler.

| No | Gereksinim | Durum |
| --- | --- | --- |
| P1 | Parça kartı: ad, tür, uyumlu model notu, birim fiyat, kritik stok eşiği, garanti süresi. Tür listeden seçilir. **Stok kartta değiştirilemez**; yalnızca stok hareketiyle değişir. | Yapıldı |
| P2 | Stok girişi ve stok düzeltmesi (sayım farkı) yapılır. Her stok değişikliği hareket olarak kaydedilir; düzeltme stoğu sıfırın altına düşüremez. | Yapıldı |
| P3 | İş emrine parça eklenince stok düşer. Stok yetersizse engellenir ve Parça Bekliyor durumu önerilir. | Yapıldı |
| P4 | Parça kaldırılınca stok geri eklenir. Satır, stok ve hareket tek işlemde yazılır. Adet düzenlenemez; satır silinip yeni adetle eklenir. | Yapıldı |
| P5 | Stoğu kritik eşiğe **eşit ya da altında** olan parçalar işaretlenir ve süzülebilir. | Yapıldı |
| P6 | Parça silinmez, pasifleştirilir. | Yapıldı |
| P7 | İş emri İptal ya da Onarılamadı'ya geçerken üzerinde parça varsa stok **otomatik geri eklenmez**; kullanıcı uyarılır. Sağlam parça stok düzeltmesiyle geri alınır. | Yapıldı |

## 7. Hizmet Kalemleri (H)

| No | Gereksinim | Durum |
| --- | --- | --- |
| H1 | Yönetici hizmet kalemi tanımlar: ad, varsayılan ücret, garanti süresi. | Yapıldı |
| H2 | İş emrine hizmet eklenir; ücret katalogdan gelir ve iş emrinde değiştirilebilir. | Yapıldı |
| H3 | Hizmet kalemi silinmez, pasifleştirilir. | Yapıldı |

## 8. Ödeme ve Ücret (O)

| No | Gereksinim | Durum |
| --- | --- | --- |
| O1 | **Toplam (normal):** parça satırları (adet × birim fiyat) + hizmet satırları. Muayene ücreti ayrıca eklenmez. | Yapıldı |
| O2 | **Toplam (onarımsız kapanış):** durumu ya da sonucu Onarılamadı/İptal olan iş emrinde toplam, alınacaksa muayene ücretidir, değilse 0'dır. Ücret ve "alınır" seçimi, bu durumlara geçerken değiştirilebilir. | Yapıldı |
| O3 | Ödemeyi Resepsiyon ya da Yönetici ekler: tür (Kapora, Nihai, İade), yöntem (Nakit, Kart, Havale), tutar. İade, alınmış net ödemeyi aşamaz. | Yapıldı |
| O4 | **Bakiye** = toplam − net ödenen; net ödenen = (Kapora + Nihai) − İade. | Yapıldı |
| O5 | Seçilen ödeme için makbuz üretilir. | Yapıldı |
| O6 | Tutarlar `decimal` ile hesaplanır. Toplam ve bakiye saklanmaz, her seferinde tek formülle hesaplanır. | Yapıldı |
| O7 | Kaydedilen ödeme değiştirilemez ve silinemez; hata ters kayıtla (İade) düzeltilir. | Yapıldı |
| O8 | **Nihai** ödeme güncel bakiyeyi aşamaz. Kapora serbesttir, çünkü toplam henüz belli olmayabilir. Tanımsız ödeme türü ya da yöntemi reddedilir. | Yapıldı |

## 9. Garanti (GR)

| No | Gereksinim | Durum |
| --- | --- | --- |
| GR1 | Onarılarak teslim edilmiş iş emrinde her parça ve hizmetin garanti bitişi gösterilir: teslim tarihi + garanti günü. Bitiş anı kapsama dahildir; 0 gün "garanti dışı" demektir. | Yapıldı |
| GR2 | Garanti süreleri koda gömülmez; parça ve hizmet kartında tanımlanır. | Yapıldı |

## 10. Bütünlük (B)

| No | Gereksinim | Durum |
| --- | --- | --- |
| B1 | İş emri silinmez. Müşteri, cihaz, parça, hizmet ve kullanıcı pasifleştirilir; pasif kayıt yeni iş emrinde seçilemez ama geçmişte görünür. | Yapıldı |
| B2 | **Kapanış kilidi:** İptal, Onarılamadı ve Teslim Edildi'de parça, hizmet, tespit ve tahmini ücret değiştirilemez. Yönetici neden girerek değiştirebilir; denetim kaydı yazılır. Ödeme kilide takılmaz. Teslim Edildi'de teknisyen ataması ile arıza kategorisi de değişmez (Yönetici dahil). | Yapıldı |
| B3 | **Anlık kayıt:** satır, eklendiği andaki birim fiyatı ve garanti süresini saklar; katalog değişikliği eski iş emrini etkilemez. | Yapıldı |
| B4 | **Eşzamanlılık:** kaydı başkası değiştirdiyse eski veriyle yapılan güncelleme reddedilir ve sade bir uyarı gösterilir. Müşteri ve cihaz formu açıldığı andaki sürümü taşır; diğer ekranlar yalnızca aynı anda yapılan yazmayı yakalar. | Yapıldı |
| B5 | Parça, hizmet, ödeme ve durum işlemleri tek transaction'dır ve iş emri satırını kilitleyerek başlar. Kilit sırası her yerde aynıdır: önce iş emri, sonra parça. | Yapıldı |
| B6 | `DbContext` işlem başına kısa ömürlüdür; form açık kaldığı sürece tutulmaz. | Yapıldı |
| B7 | Durum geçmişi ve kilit müdahalesi kayıtlarını yalnızca iş emri oluşturur; dışarıdan değiştirilemez. Bir hizmet satırı başka iş emri üzerinden değiştirilemez. | Yapıldı |

## 11. Yapay Zekâ (A)

| No | Gereksinim | Durum |
| --- | --- | --- |
| A1 | Arıza şikâyetinden kategori önerilir. Model yalnızca tanımlı kategorilerden birini ya da "emin değilim" seçebilir. Tahmini süre ve olası parça türü modelden değil, kategoriye bağlı tablolardan gelir. | Yapıldı |
| A2 | Öneriyi kullanıcı onaylar ya da düzeltir. Modelin ilk önerisi ve onaylanan kategori ayrı saklanır; kesin bir sonuç varsa model tekrar çağrılmaz. | Yapıldı |
| A3 | Teknisyen notu yapay zekâyla düzenlenir; orijinal not korunur. | Yapılmadı |
| A4 | A3'te model, notta olmayan bilgiyi eklemez. | Yapılmadı |
| A5 | Yapay zekâ kapalıyken (anahtar yok, bağlantı yok) uygulama normal çalışır; kategori elle seçilir. | Yapıldı |
| A6 | Modele giden şikâyet metninde e-posta ile 7 ve üzeri haneli rakam dizileri (telefon, IMEI) maskelenir. Müşteri adı, IMEI ve seri no alanları gönderilmez. Kabul formu ve AI sekmesi kişisel bilgi yazılmamasını hatırlatır. | Yapıldı |
| A7 | Geçersiz model çıktısı (bozuk JSON, listede olmayan kategori) gösterilmez; sade mesaj verilir. | Yapıldı |

**A6'nın sınırı:** şikâyet metnine yazılan ad-soyad maskelenmez. Güvenli tarafta kalındığı için tarih gibi uzun rakam dizileri de maskelenebilir.

## 12. Raporlar (R)

Raporları yalnızca Yönetici görür. Aralık en çok 5 yıldır; gün ve ay sınırları Türkiye saatine göredir.

| No | Gereksinim | Durum |
| --- | --- | --- |
| R1 | **Aylık gelir:** ödeme tarihine göre alınan, iade ve net tahsilat. | Yapıldı |
| R2 | **Açık iş emirleri:** aralıkta açılmış, Teslim Edildi dışındaki iş emirlerinin duruma göre sayısı. | Yapıldı |
| R3 | **Teknisyen performansı:** Hazır'a geçirilen iş sayısı ve ortalama süre. | Yapılmadı |
| R4 | **En çok kullanılan parçalar** (ilk 10): yalnızca onarılarak teslim edilmiş iş emirleri; aralık parçanın eklenme tarihine göredir. | Yapıldı |
| R5 | Raporlar önizlenir ve yazdırılır. Liste ve raporlarda satır başına ek sorgu yapılmaz. | Yapıldı |
| R6 | Excel/PDF dışa aktarma. | Kısmen: ayrı düğme yok, DevExpress önizleme penceresinin "Dışa Aktar" menüsü kullanılır |
| R7 | Stok tutarlılık kontrolü ekranı (stok = hareket toplamı). | Yapılmadı |

## 13. Genel ve Teknik (G)

| No | Gereksinim | Durum |
| --- | --- | --- |
| G1 | Tüm girişler doğrulanır; hata, kullanıcının düzeltebileceği bir mesajla gösterilir. | Yapıldı |
| G2 | Beklenmeyen hatada kullanıcı sade mesaj görür; ayrıntı günlük dosyasına yazılır. Parola ve anahtar günlüğe yazılmaz. | Yapıldı |
| G3 | Arayüz, iş mantığı ve veri erişimi ayrı katmanlardır. Ekran mantığı presenter'dadır ve form açmadan test edilir. | Yapıldı |
| G4 | PostgreSQL ve EF Core kullanılır. Şema migration ile yönetilir ve uygulama açılışında güncellenir. | Yapıldı |
| G5 | Arayüz DevExpress WinForms bileşenleriyle kurulur. | Yapıldı |
| G6 | İş emri durumları sınıf olarak modellenir (durum deseni); `Telefon` ve `Bilgisayar`, `Cihaz`'dan türer; yapay zekâ sağlayıcısı bir arayüzün arkasındadır. | Yapıldı |
| G7 | Girişler aşağıdaki **giriş sınırlarına** uyar. | Yapıldı |
| G8 | API anahtarı, parola, bağlantı dizesi ve DevExpress anahtarı depoya girmez. | Yapıldı |
| G9 | Veritabanı da kuralları korur: CHECK, benzersizlik ve bileşik yabancı anahtar ([veri modeli §7](./veri-modeli.md)). | Yapıldı |
| G10 | Telefon, IMEI, seri no, arama adı ve kullanıcı adı kayıttan önce normalize edilir ([veri modeli §8](./veri-modeli.md)). | Yapıldı |
| G11 | Tarih-saat UTC saklanır, ekranda Türkiye saatiyle gösterilir. Gün, ay ve yıl hesapları Türkiye saatine göredir. | Yapıldı |
| G12 | Migration için ayrı, uygulama için yalnızca veri yetkili ayrı veritabanı hesabı. | Yapılmadı |

### Giriş sınırları (G7)

| Girdi | Sınır |
| --- | --- |
| Telefon | Normalize edilmiş hâli en az 7 rakam |
| IMEI | 14–16 rakam |
| Kullanıcı adı | 3–64 karakter; küçük ASCII harf, rakam, `.` ve `_`; en az bir harf ya da rakam |
| Parola | En az 8 karakter |
| Para tutarı | 0 – 10.000.000 ₺, en çok 2 ondalık basamak (ödeme tutarı 0'dan büyük) |
| Garanti süresi | 0 – 3650 gün |
| Stok | 0 – 1.000.000 adet (üst sınır stok girişi ve düzeltmesinde denetlenir) |
| Metin alanları | Sütun uzunlukları: [veri modeli §3](./veri-modeli.md) |

## 14. Ekranlar

Ekranların ayrıntılı kullanımı [proje anlatımının](./proje-anlatimi.md) 6. bölümündedir.

| Ekran | Kim görür | İlgili gereksinimler |
| --- | --- | --- |
| Giriş | Herkes | K1 |
| Müşteriler ve Cihazlar | Resepsiyon, Yönetici | M1–M4, C1–C5 |
| İş Emirleri listesi | Herkes (Teknisyen yalnızca kendininkini) | I4, D5 |
| Yeni iş emri (kabul) | Resepsiyon, Yönetici | I1, I6 |
| İş emri detayı | Herkes (Teknisyen yalnızca kendininkini) | I2, I3, I5, I8, D1–D5 |
| ↳ Parçalar, Hizmetler, Ödemeler sekmeleri | Herkes; düzenleme role göre | P3, P4, H2, O1–O8, GR1 |
| ↳ Kategori (AI) sekmesi | Herkes | A1, A2, A5–A7 |
| ↳ Belgeler sekmesi | Herkes | I7, O5 |
| Parça ve Stok | Yönetici | P1, P2, P5, P6 |
| Hizmet Kalemleri | Yönetici | H1, H3 |
| Kullanıcılar | Yönetici | K3 |
| Raporlar | Yönetici | R1, R2, R4, R5 |

## 15. Yapılmayanlar

Tam uygulanmayan gereksinimler: **A3, A4, R3, R7, G12** yapılmadı; **K4, R6** kısmen yapıldı. Kapsam dışı bırakılan diğer özellikler ve bilinen sınırlar [proje anlatımının](./proje-anlatimi.md) 8. bölümündedir.
