# Kaynaklar ve Alan Araştırması

Alan sözlüğündeki ([alan-sozlugu.md](./alan-sozlugu.md)) kavram ve kuralların dayandığı kaynaklar. Kaynak bağlantıları ayrıca doğrulanmadı.

**Sınır:** Kaynakların çoğu ABD/İngiltere merkezli yazılım dokümanları ve servis formları. Türkiye'deki küçük servislerin fiili işleyişine dair somut veri yok. Bulgular yerel bir servis sahibiyle doğrulanmalı.

## Bulgular ve Kararlar

| Konu | Bulgu | Projedeki karşılığı |
| --- | --- | --- |
| Durum listesi | "Onay Bekliyor" ve "Parça Bekliyor" çoğu sistemde ayrı durum. Onarımda → Onay Bekliyor (ek arıza) geçişi pratikle uyumlu. | Mevcut liste korundu |
| Geçiş matrisi | Katı bir sektör standardı yok; araçlar durumları serbest ve özelleştirilebilir sunuyor. | Matris tasarım tercihi; yönetici override eklendi |
| İptal / onarılamayan cihaz | Üç model: muayene ücreti iade edilmez ama onarımda düşülür; ücret yalnızca belirli durumlarda alınır; "çözemezsek ücret yok". | Muayene ücreti iş emrinde yapılandırılabilir alan |
| Kapora | Zorunlu değil; sabit ya da yüzde olabilir; nihai tutardan mahsup edilir; iade edilebilir. | `Odeme` türü (kapora/nihai/iade); iade ters kayıt olarak |
| Garanti | Parça ve işçilik ayrı süreler; bazı servislerde yazılım işlemi garanti dışı; garanti talebinde yeni bilet. | Ayrı garanti süre alanları; önceki iş emri bağlantısı |
| Müşteri bilgilendirme | Durum değişiminde otomatik SMS/e-posta; müşteri sorgu bağlantısı/portalı; dahili ve herkese açık not ayrımı. | Yapılmadı |
| Teslim alınmayan cihaz | Servisler 7, 30 ya da 60 gün gibi farklı terk politikaları uyguluyor. | Yapılmadı |
| Son kontrol | Bazı araçlar onarım öncesi/sonrası cihaz kontrolünü zorunlu kılma seçeneği sunuyor. | Yapılmadı |
| Cihaz kilidi | Bazı servisler hesap kilidi kapatılmadan tanılama/onarım yapmıyor. | Kabulde onay kutusu; şifre saklanmaz |

## Türkiye Mevzuatı (doğrulanmadı)

Araştırma şunları aktarıyor: garanti süresi dışında servis tarafından değiştirilen ve garanti belgesiyle satılması zorunlu olmayan parça için en az 6 ay garanti, yönetmelik listesindeki mallar için azami tamir süresi 20 iş günü, fatura içeriğinin garanti belgesi yerine geçebilmesi (**bu iddia çelişkili**: aynı bulgunun kaynak listesindeki Memurlar.net başlığı "fatura garanti belgesi yerine geçmeyecek" diyor; kaynak açılıp okunmadan güvenilmemeli). Bunların **bağımsız bir telefon/bilgisayar servisi için geçerli olup olmadığı doğrulanmadı**; yönetmeliğin kapsamında telefon ve bilgisayarın olup olmadığı da kontrol edilmedi. Bu nedenle uygulamaya sabit kural olarak yazılmaz, garanti süresi yapılandırılabilir kalır. Gerçek ürün için hukuki danışmanlık gerekir.

## Kaynaklar

- [Enterprise Service Management Status (Alaska)](https://service.alaska.edu/TDClient/36/Portal/KB/Article/1324/Enterprise-Service-Management-Status)
- [RO Statuses – Shop Manager](https://support.shopmanager.identifix.com/support/solutions/articles/43000747348-ro-statuses)
- [Repair Status – Decisiv](https://support.dsmp.decisiv.net/hc/en-us/articles/30776305587735-Repair-Status)
- [Work Orders: Visual control for repair shops – Jestor](https://blog.jestor.com/work-orders-visual-control-for-repair-shops/)
- [How Ticket Statuses Change – Syncro](https://docs.syncromsp.com/tickets/how-ticket-statuses-change)
- [How to manage ticket status – RepairDesk](https://help.repairdesk.co/portal/en/kb/articles/how-to-manage-ticket-status)
- [Deposits / Bench Fees – RepairDesk](https://help.repairdesk.co/portal/en/kb/articles/deposits-bench-fees)
- [Deposits functionality – RepairDesk](https://help.repairdesk.co/knowledgebase/articles/1957063-deposits-functionality-in-repairdesk)
- [How RepairDesk solves the checkout problem](https://blog.repairdesk.co/2026/04/24/how-repairdesk-solves-the-checkout-problem-for-repair-shops/)
- [How to set warranty for a repair service – RepairDesk](https://help.repairdesk.co/portal/en/kb/articles/how-to-set-warranty-for-a-repair-service)
- [Warranty claim for repair parts – RepairDesk](https://help.repairdesk.co/portal/en/kb/articles/how-can-i-process-warranty-claim-for-repair-parts)
- [Repair module configuration – RepairDesk](https://help.repairdesk.co/portal/en/kb/articles/repair-module-configuration-28-1-2025)
- [Real-time repair status updates – RepairDesk](https://blog.repairdesk.co/2026/06/12/why-customers-need-real-time-repair-status-updates/)
- [Ticket communications – RepairShopr](https://www.repairshopr.com/?p=6039)
- [ThePhoneLab: no cure, no pay](https://thephonelab.nl/en/no-cure-no-pay/)
- [Etex MDR Terms of Service](https://www.etex.net/wp-content/uploads/2019/11/Etex_MDR_Terms_of_Service_2019.pdf)
- [Electronic Partners: minimum charge](https://us.electronic.partners/faq/payment/what-is-the-minimum-charge/)
- [Tech Bench Advisor terms](https://form.jotform.com/203356547801152)
- [Kairos Techtronics repair terms](https://tally.so/r/ZjloN5)
- [Skyview Computers repair form](https://form.jotform.com/240077335120243)
- [Sure Handset Repair T&C](https://trial.sure.com/assets/Uploads/terms-conditions/Jersey/Mobile/Sure-Handset-Repair-TCs-Jersey-August-2022.pdf.pdf)
- [Bilsoft Bulut Teknik Servis Programı](https://bilsoft.com/en/urunler/bulut-teknik-servis-programi)
- [Teknik servis yazılımı haberi (SMS onay modülü)](https://www.habergazetesi.com.tr/belediye-calisani-gelistirdigi-yazilim-ile-teknik-servislere-buyuk-kolaylik-sagladi)
- [Sanayi Mallarının Satış Sonrası Hizmetleri Yönetmeliği – Lexpera](https://www.lexpera.com.tr/mevzuat/yonetmelikler/sanayi-mallarinin-satis-sonrasi-hizmetleri-hakkinda-yonetmelik-1)
- [Tüketicileri Bilgilendirme SSS – Alomaliye](https://www.alomaliye.com/2022/08/11/tuketicileri-bilgilendirme-sikca-sorulan-sorular/)
- [Fatura garanti belgesi yerine geçmeyecek – Memurlar.net](https://www.memurlar.net/haber/194250/faturanin-garanti-belgesi-yerine-gecmeyecegi-resmilesti.html?amp=1)
- [Satış Sonrası Hizmetler Sorumluluğu – Lexpera](https://www.lexpera.com.tr/literatur/kitaplar/3-1-3-2-satis-sonrasi-hizmetler-sorumlulugu-pagebreak-978-625-7598-35-4)
