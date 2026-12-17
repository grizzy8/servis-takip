using ServisTakip.Application.Belgeler;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application.Belgeler;

/// <summary>Kabul fişi (I7) ve ödeme makbuzu (O5) içeriği; yazdırma görünümü bu veriyi çizer.</summary>
public class BelgeHazirlayiciTests
{
    private static readonly DateTime Acilis = new(2026, 12, 17, 9, 30, 0, DateTimeKind.Utc); // Türkiye 12:30

    private static IsEmriDetayi Detay(
        bool kilit = true, bool veriKaybi = true, bool muayene = true, decimal muayeneTutari = 150m,
        string? imei = "356938035643809", string? seri = null, string? aksesuar = "Kılıf, şarj aleti",
        decimal? tahmini = 1200m, IReadOnlyList<OdemeSatiri>? odemeler = null, decimal toplam = 1000m) =>
        new(
            Id: 7, IsEmriNo: "2026-000007", Durum: IsEmriDurumu.Beklemede, Sonuc: null, AcilisTarihi: Acilis, TeslimTarihi: null,
            MusteriId: 3, MusteriAdSoyad: "Ayşe Yılmaz", MusteriTelefon: "5321234567",
            CihazId: 4, CihazTuru: CihazTuru.Telefon, CihazMarka: "Apple", CihazModel: "iPhone 13", Imei1: imei, Imei2: null, SeriNo: seri,
            TeknisyenId: null, TeknisyenAdSoyad: null, OlusturanAdSoyad: "Resepsiyon Kişisi",
            ArizaSikayeti: "Ekran kırık, dokunmatik çalışmıyor", Aksesuarlar: aksesuar, OnDurum: "Arka cam çizik",
            KilitHesapOnayi: kilit, VeriKaybiOnayi: veriKaybi, ArizaTespiti: null, TahminiUcret: tahmini,
            MuayeneUcretiAlinir: muayene, MuayeneUcreti: muayeneTutari, OncekiIsEmriId: null, OncekiIsEmriNo: null,
            Toplam: toplam, NetOdenen: 0m, Bakiye: toplam,
            Parcalar: [], Hizmetler: [], Odemeler: odemeler ?? [], GarantiGosterilir: false, DurumGecmisi: [],
            AiDurum: AiSonucDurumu.Cagrilmadi, AiOnerilenKategoriId: null, OnayliKategoriId: null);

    private static string Deger(BelgeVerisi v, string bolum, string etiket) =>
        v.Bolumler.Single(b => b.Baslik == bolum).Satirlar.Single(s => s.Etiket == etiket).Deger;

    [Fact]
    public void KabulFisi_headerShowsOrderNumberAndLocalOpeningTime()
    {
        var fis = BelgeHazirlayici.KabulFisi(Detay());

        Assert.Equal("Kabul Fişi", fis.Baslik);
        Assert.Equal("2026-000007", fis.BelgeNo);
        Assert.Equal("17.12.2026 12:30", fis.Tarih); // UTC 09:30 → Türkiye 12:30
    }

    [Fact]
    public void KabulFisi_customerAndDeviceSections_carryIdentifyingDetails()
    {
        var fis = BelgeHazirlayici.KabulFisi(Detay());

        Assert.Equal("Ayşe Yılmaz", Deger(fis, "Müşteri", "Ad soyad"));
        Assert.Equal("5321234567", Deger(fis, "Müşteri", "Telefon"));
        Assert.Equal("Telefon — Apple iPhone 13", Deger(fis, "Cihaz", "Cihaz"));
        Assert.Equal("356938035643809", Deger(fis, "Cihaz", "IMEI 1"));
        Assert.Equal("Ekran kırık, dokunmatik çalışmıyor", Deger(fis, "Arıza ve teslim alınan", "Arıza şikayeti"));
        Assert.Equal("Kılıf, şarj aleti", Deger(fis, "Arıza ve teslim alınan", "Aksesuarlar"));
        Assert.Equal("Arka cam çizik", Deger(fis, "Arıza ve teslim alınan", "Cihazın ön durumu"));
    }

    [Fact]
    public void KabulFisi_omitsEmptyOptionalDeviceIdentifiers_andShowsSerialWhenGiven()
    {
        var fis = BelgeHazirlayici.KabulFisi(Detay(imei: null, seri: "C02XYZ"));

        var cihaz = fis.Bolumler.Single(b => b.Baslik == "Cihaz").Satirlar.Select(s => s.Etiket).ToList();
        Assert.DoesNotContain("IMEI 1", cihaz);
        Assert.DoesNotContain("IMEI 2", cihaz);
        Assert.Equal("C02XYZ", Deger(fis, "Cihaz", "Seri no"));
    }

    [Fact]
    public void KabulFisi_blankAccessoriesAndCondition_areWrittenAsNone()
    {
        var fis = BelgeHazirlayici.KabulFisi(Detay(aksesuar: null));

        Assert.Equal("Yok", Deger(fis, "Arıza ve teslim alınan", "Aksesuarlar"));
    }

    [Fact]
    public void KabulFisi_feeSection_explainsInspectionFeeAndEstimate()
    {
        var alinir = BelgeHazirlayici.KabulFisi(Detay(muayene: true, muayeneTutari: 150m, tahmini: 1200m));
        var alinmaz = BelgeHazirlayici.KabulFisi(Detay(muayene: false, tahmini: null));

        Assert.Contains("150,00 ₺", Deger(alinir, "Ücret", "Muayene ücreti"));
        Assert.Contains("onarım yapılırsa", Deger(alinir, "Ücret", "Muayene ücreti"));
        Assert.Equal("1.200,00 ₺", Deger(alinir, "Ücret", "Tahmini ücret"));
        Assert.Equal("Alınmaz", Deger(alinmaz, "Ücret", "Muayene ücreti"));
        Assert.Equal("Henüz belirlenmedi", Deger(alinmaz, "Ücret", "Tahmini ücret"));
    }

    [Fact]
    public void KabulFisi_recordsLockAndDataLossConsent_withSignatureArea()
    {
        var onayli = BelgeHazirlayici.KabulFisi(Detay(kilit: true, veriKaybi: true));
        var onaysiz = BelgeHazirlayici.KabulFisi(Detay(kilit: false, veriKaybi: false));

        Assert.Equal("Müşteri onayladı", Deger(onayli, "Onaylar", "Cihaz kilidi / hesap bilgisi"));
        Assert.Equal("Müşteri onayladı", Deger(onayli, "Onaylar", "Veri kaybı bilgilendirmesi"));
        Assert.Equal("Onaylanmadı", Deger(onaysiz, "Onaylar", "Cihaz kilidi / hesap bilgisi"));
        Assert.Equal("Onaylanmadı", Deger(onaysiz, "Onaylar", "Veri kaybı bilgilendirmesi"));
        Assert.Contains(onayli.Notlar, n => n.Contains("veri kaybı", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(["Müşteri imzası", "Teslim alan (Resepsiyon Kişisi)"], onayli.ImzaAlanlari);
    }

    private static readonly DateTime OdemeZamani = new(2026, 12, 18, 7, 0, 0, DateTimeKind.Utc); // Türkiye 10:00

    private static OdemeSatiri Odeme(int id, OdemeTuru tur, decimal tutar, int gun = 0, OdemeYontemi yontem = OdemeYontemi.Nakit) =>
        new(id, tur, yontem, tutar, OdemeZamani.AddDays(gun), "Resepsiyon Kişisi", null);

    [Fact]
    public void Makbuz_describesThePaymentAndRunningBalance()
    {
        var detay = Detay(toplam: 1000m, odemeler: [Odeme(1, OdemeTuru.Kapora, 300m), Odeme(2, OdemeTuru.Nihai, 700m, gun: 1, yontem: OdemeYontemi.Kart)]);

        var makbuz = BelgeHazirlayici.Makbuz(detay, odemeId: 2);

        Assert.Equal("Ödeme Makbuzu", makbuz.Baslik);
        Assert.Equal("2026-000007/2", makbuz.BelgeNo); // iş emri no / iş emrindeki ödeme sırası
        Assert.Equal("19.12.2026 10:00", makbuz.Tarih);
        Assert.Equal("Nihai ödeme", Deger(makbuz, "Ödeme", "Tür"));
        Assert.Equal("Kart", Deger(makbuz, "Ödeme", "Yöntem"));
        Assert.Equal("700,00 ₺", Deger(makbuz, "Ödeme", "Tutar"));
        Assert.Equal("1.000,00 ₺", Deger(makbuz, "Hesap", "Toplam ücret"));
        Assert.Equal("1.000,00 ₺", Deger(makbuz, "Hesap", "Bu ödemeye kadar net ödenen"));
        Assert.Equal("0,00 ₺", Deger(makbuz, "Hesap", "Kalan"));
        Assert.Equal("Ayşe Yılmaz", Deger(makbuz, "Ödeme", "Ödeyen"));
        Assert.Equal("Resepsiyon Kişisi", Deger(makbuz, "Ödeme", "Tahsil eden"));
    }

    [Fact]
    public void Makbuz_runningBalanceIgnoresLaterPayments_andCountsRefundsAsNegative()
    {
        var detay = Detay(toplam: 1000m, odemeler:
        [
            Odeme(1, OdemeTuru.Kapora, 300m),
            Odeme(2, OdemeTuru.Nihai, 700m, gun: 1),
            Odeme(3, OdemeTuru.Iade, 100m, gun: 2),
        ]);

        var ilk = BelgeHazirlayici.Makbuz(detay, 1);
        var iade = BelgeHazirlayici.Makbuz(detay, 3);

        Assert.Equal("300,00 ₺", Deger(ilk, "Hesap", "Bu ödemeye kadar net ödenen"));
        Assert.Equal("700,00 ₺", Deger(ilk, "Hesap", "Kalan"));
        Assert.Equal("İade", Deger(iade, "Ödeme", "Tür"));
        Assert.Equal("900,00 ₺", Deger(iade, "Hesap", "Bu ödemeye kadar net ödenen"));
        Assert.Equal("100,00 ₺", Deger(iade, "Hesap", "Kalan"));
        Assert.Equal("3", iade.BelgeNo.Split('/')[1]);
    }

    [Fact]
    public void Makbuz_orderingFollowsPaymentTimeFirstThenId_notListOrder()
    {
        // En erken ödeme en büyük kimliğe sahip (9); 5 ve 6 aynı anda (kimliğe göre 5, 6).
        var detay = Detay(toplam: 1000m, odemeler:
        [
            Odeme(6, OdemeTuru.Kapora, 200m, gun: 1),
            Odeme(5, OdemeTuru.Kapora, 100m, gun: 1),
            Odeme(9, OdemeTuru.Kapora, 400m, gun: 0),
        ]);

        var enErken = BelgeHazirlayici.Makbuz(detay, 9);
        var ortada = BelgeHazirlayici.Makbuz(detay, 5);
        var sonda = BelgeHazirlayici.Makbuz(detay, 6);

        Assert.Equal(["2026-000007/1", "2026-000007/2", "2026-000007/3"], [enErken.BelgeNo, ortada.BelgeNo, sonda.BelgeNo]);
        Assert.Equal("500,00 ₺", Deger(ortada, "Hesap", "Bu ödemeye kadar net ödenen"));
        Assert.Equal("700,00 ₺", Deger(sonda, "Hesap", "Bu ödemeye kadar net ödenen"));
    }

    [Fact]
    public void Makbuz_unknownPayment_isRefused()
    {
        var detay = Detay(odemeler: [Odeme(1, OdemeTuru.Kapora, 300m)]);

        var hata = Assert.Throws<DomainKuraliException>(() => BelgeHazirlayici.Makbuz(detay, 99));

        Assert.Equal("Ödeme bulunamadı.", hata.Message);
    }

    [Fact]
    public void Makbuz_hasReceiverAndPayerSignatureAreas_andNoDataLossText()
    {
        var detay = Detay(odemeler: [Odeme(1, OdemeTuru.Kapora, 300m)]);

        var makbuz = BelgeHazirlayici.Makbuz(detay, 1);

        Assert.Equal(["Ödeyen imzası", "Tahsil eden (Resepsiyon Kişisi)"], makbuz.ImzaAlanlari);
        Assert.DoesNotContain(makbuz.Bolumler, b => b.Baslik == "Onaylar");
    }
}
