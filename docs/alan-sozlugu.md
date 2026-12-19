# Alan Sözlüğü: Telefon/Bilgisayar Servisi

> Bu sözlük genel bilgiye dayanır ve uluslararası kaynaklarla karşılaştırıldı ([kaynaklar.md](./kaynaklar.md)); Türkiye'deki bir servis sahibiyle doğrulanmadı. Terimler ve kurallar gerçek işleyişe göre değişebilir.

## Temel Kavramlar

| Terim | Anlamı |
| --- | --- |
| **Müşteri** | Cihazını onarıma getiren kişi. |
| **Cihaz** | Onarılacak telefon ya da bilgisayar. Marka, model ve seri no/IMEI ile tanımlanır. |
| **IMEI** | Telefonlara özgü 15 haneli cihaz kimlik numarası. Çift SIM'li telefonlarda iki IMEI bulunur (ikincisi isteğe bağlı alan). Bilgisayarda yerine seri no kullanılır. |
| **Aksesuar** | Cihazla birlikte teslim alınan şarj aleti, kılıf, SIM kart gibi parçalar; kabulde kaydedilir. |
| **Servis kabul (kabul formu)** | Cihazın servise alındığı an; müşteri, cihaz, arıza şikayeti, aksesuarlar ve ön durum kaydedilir. |
| **Arıza şikayeti** | Müşterinin anlattığı sorun ("şarj olmuyor"). |
| **Arıza tespiti** | Teknisyenin incelemeyle bulduğu gerçek sorun. Şikayetten farklı çıkabilir. |
| **İş emri** | Bir cihazın onarım sürecini baştan sona takip eden kayıt. |
| **Teklif / onay** | Tespit sonrası müşteriye bildirilen tahmini ücret ve müşterinin kabulü. |
| **Teknisyen** | Onarımı yapan kişi. |
| **Parça** | Onarımda kullanılan malzeme (ekran, batarya, SSD vb.). Orijinal ya da muadil olabilir. |
| **İşçilik / hizmet kalemi** | Parça dışındaki iş ücreti (ekran değişimi işçiliği, yazılım yükleme). |
| **Kapora / ön ödeme** | Onarım öncesi alınan kısmi ödeme. Zorunlu değil, servis politikasına bağlı; iş bitince nihai tutardan mahsup edilir. |
| **Muayene ücreti** | Cihazın incelenmesi için alınan ücret. Onarım yapılırsa ayrıca eklenmez (toplamdan düşmüş sayılır); onarılamayan ya da iptal edilen işte alınıp alınmayacağı servis politikasına bağlı, bu yüzden iş emrinde `MuayeneUcretiAlinir` alanıyla belirlenir. Formül: [gereksinimler.md](./gereksinimler.md), O1-O2. |
| **Tahmini / gerçek ücret** | Tespit sonrası verilen tahmin ve onarım bitince oluşan nihai tutar. |
| **Garanti** | Onarımdan sonra, değişen parça ya da işlem için verilen süre taahhüdü. Parça ve işçilik için ayrı süre tanımlanabilir; yazılım işlemleri garanti dışı bırakılabilir. |
| **İlişkili önceki iş emri** | Garanti kapsamındaki bir talepte yeni iş emri açılırken eski iş emrine verilen bağlantı. |
| **Cihaz kilidi / hesap durumu** | Cihazın hesap kilidinin (örn. "Find My") kapatılıp kapatılmadığı; kabulde onay kutusuyla kaydedilir. Şifre saklanmaz. |
| **Teslim** | Cihazın müşteriye geri verilmesi. Bakiyenin kapanmış olması beklenir; aksi halde yalnızca yönetici teslime geçirebilir. |
| **Veri kaybı onayı** | Onarım sırasında cihazdaki verinin silinebileceğine dair müşteri bilgilendirmesi. |

## İş Emri Durumları

| Durum | Anlamı |
| --- | --- |
| Beklemede | Cihaz kabul edildi, henüz incelenmedi. |
| İncelemede | Teknisyen arıza tespiti yapıyor. |
| Onay Bekliyor | Teklif verildi, müşteri cevabı bekleniyor. |
| Onarımda | Müşteri onayladı, onarım sürüyor. |
| Parça Bekliyor | Onarım için gereken parça temin edilene kadar bekleniyor. |
| Hazır | Onarım bitti, müşteri bekleniyor. |
| Teslim Edildi | Cihaz müşteriye geri verildi; kayıt salt okunurdur (ödeme eklemek hariç). Son durum. |
| Onarılamadı | Teknik nedenle onarım yapılamadı; muayene ücreti kuralı uygulanabilir. Cihaz müşteriye henüz geri verilmemiştir. |
| İptal | Müşteri onarımdan vazgeçti. Cihaz müşteriye henüz geri verilmemiştir. |

## Geçiş Kuralları

| Şu durumdan | Şu duruma geçebilir |
| --- | --- |
| Beklemede | İncelemede, İptal |
| İncelemede | Onay Bekliyor, Onarılamadı, İptal |
| Onay Bekliyor | Onarımda, İptal |
| Onarımda | Hazır, Parça Bekliyor, Onay Bekliyor (ek arıza/ek ücret çıkarsa), Onarılamadı, İptal |
| Parça Bekliyor | Onarımda, İptal |
| Hazır | Teslim Edildi |
| Teslim Edildi | (son durum; garanti için yeni iş emri açılır) |
| Onarılamadı | Teslim Edildi (cihaz müşteriye iade edilir) |
| İptal | Teslim Edildi (cihaz müşteriye iade edilir) |

Hazır → Onarımda (son kontrolde sorun çıkarsa) tanımlı geçiş değildir; yönetici override ile yapılır. Rol yetkileri: [gereksinimler.md](./gereksinimler.md), Rol × Geçiş Tablosu.

## Kullanıcı Rolleri

Tam yetki matrisi ve durum geçişlerini kimin yaptığı: [proje-anlatimi.md](./proje-anlatimi.md) bölüm 5.

| Rol | Yetkisi |
| --- | --- |
| Resepsiyon | Müşteri ve cihaz kaydı (ekleme, düzenleme, pasifleştirme), iş emri açma, teknisyen atama, **müşteri onayı (Onay Bekliyor → Onarımda)**, iptal, teslim, ödeme (kapora, nihai, iade), makbuz ve kabul fişi, AI kategori önerisi ve onayı. Tüm iş emirlerini görür. **Yapamaz:** arıza tespiti girme, parça/hizmet ekleme, teknik durum ilerletme, bakiyeli teslim. |
| Teknisyen | **Yalnızca kendine atanan** iş emrinde: İncelemede/Onay Bekliyor/Onarımda/Parça Bekliyor/Hazır/Onarılamadı geçişleri, arıza tespiti + tahmini ücret, parça ve hizmet ekleme/kaldırma, AI kategori önerisi ve onayı. **Yapamaz:** iptal, teslim, ödeme, atama, başkasının işini görme, müşteri/katalog/rapor sayfaları. |
| Yönetici | Her şey: tüm geçişler (tanımsız olanı neden girerek "müdahale" olarak), bakiyeli teslim, kapanmış iş emrinde kalem/tespit değişikliği (neden + denetim kaydı), parça-hizmet kataloğu, stok girişi/düzeltme, kullanıcı yönetimi, raporlar |

## Doğrulama Durumu

Aşağıdaki sorular uluslararası kaynaklarla incelendi ([kaynaklar.md](./kaynaklar.md)); Türkiye'deki bir serviste fiili uygulama bilinmiyor.

| Soru | Kaynaklardan çıkan | Yerelde doğrulandı mı? |
| --- | --- | --- |
| "Parça Bekliyor" ayrı durum mu? | Evet, çoğu sistemde ayrı durum | Hayır |
| Geçiş kuralları standart mı? | Hayır; araçlar durumları serbest bırakıyor, bu yüzden yönetici override var | Hayır |
| İptal/onarılamayan cihaz, ücret? | Tek model yok; muayene ücreti alanı yapılandırılabilir | Hayır |
| Kapora ve ödeme? | İsteğe bağlı; nihai tutardan mahsup edilir | Hayır |
| Garanti süresi? | Parça ve işçilik ayrı; talepte yeni iş emri | Hayır |
| Müşteri bilgilendirme? | Durum değişiminde otomatik SMS/e-posta | Hayır |

Yerelde bilinmeyen iki konu daha var: teslim alınmayan cihazların ne kadar bekletildiği (uygulamada böyle bir durum yok) ve bağımsız servisler için geçerli garanti süreleri (koda yazılmaz, kartlarda tanımlanır).
