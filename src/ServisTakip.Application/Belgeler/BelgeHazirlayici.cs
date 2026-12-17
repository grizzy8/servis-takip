using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Belgeler;

/// <summary>Kabul fişi (I7) ve ödeme makbuzu (O5) içeriğini iş emri detayından üretir.</summary>
public static class BelgeHazirlayici
{
    private const string Yok = "Yok";

    public static BelgeVerisi KabulFisi(IsEmriDetayi d)
    {
        ArgumentNullException.ThrowIfNull(d);

        var cihaz = new List<BelgeSatiri>
        {
            new("Cihaz", $"{Gosterim.CihazTuruAdi(d.CihazTuru)} — {d.CihazMarka} {d.CihazModel}"),
        };
        Ekle(cihaz, "IMEI 1", d.Imei1);
        Ekle(cihaz, "IMEI 2", d.Imei2);
        Ekle(cihaz, "Seri no", d.SeriNo);

        return new BelgeVerisi(
            "Kabul Fişi",
            d.IsEmriNo,
            Gosterim.Tarih(d.AcilisTarihi),
            [
                new("Müşteri", [new("Ad soyad", d.MusteriAdSoyad), new("Telefon", d.MusteriTelefon)]),
                new("Cihaz", cihaz),
                new("Arıza ve teslim alınan",
                [
                    new("Arıza şikayeti", d.ArizaSikayeti),
                    new("Aksesuarlar", Dolu(d.Aksesuarlar)),
                    new("Cihazın ön durumu", Dolu(d.OnDurum)),
                ]),
                new("Ücret",
                [
                    new("Muayene ücreti", d.MuayeneUcretiAlinir
                        ? $"{Gosterim.Para(d.MuayeneUcreti)} (onarım yapılırsa toplam ücretten düşülür; onarım yapılmazsa alınır)"
                        : "Alınmaz"),
                    new("Tahmini ücret", d.TahminiUcret is { } t ? Gosterim.Para(t) : "Henüz belirlenmedi"),
                ]),
                new("Onaylar",
                [
                    new("Cihaz kilidi / hesap bilgisi", Onay(d.KilitHesapOnayi)),
                    new("Veri kaybı bilgilendirmesi", Onay(d.VeriKaybiOnayi)),
                ]),
            ],
            [
                "Veri kaybı bilgilendirmesi: onarım sırasında cihazdaki veriler silinebilir ya da kaybolabilir; yedekleme müşterinin sorumluluğundadır.",
                "Bu fiş cihazın teslim alındığını gösterir; cihaz teslimi sırasında ibraz edilmelidir.",
            ],
            ["Müşteri imzası", $"Teslim alan ({d.OlusturanAdSoyad})"]);
    }

    public static BelgeVerisi Makbuz(IsEmriDetayi d, int odemeId)
    {
        ArgumentNullException.ThrowIfNull(d);

        var sirali = d.Odemeler.OrderBy(o => o.Tarih).ThenBy(o => o.Id).ToList();
        var sira = sirali.FindIndex(o => o.Id == odemeId);
        if (sira < 0)
        {
            throw new DomainKuraliException("Ödeme bulunamadı.");
        }

        var odeme = sirali[sira];
        var oAnaKadar = sirali.Take(sira + 1);
        var netOdenen = oAnaKadar.Where(o => o.Tur != OdemeTuru.Iade).Sum(o => o.Tutar) - oAnaKadar.Where(o => o.Tur == OdemeTuru.Iade).Sum(o => o.Tutar);

        return new BelgeVerisi(
            "Ödeme Makbuzu",
            $"{d.IsEmriNo}/{sira + 1}",
            Gosterim.Tarih(odeme.Tarih),
            [
                new("Ödeme",
                [
                    new("İş emri", d.IsEmriNo),
                    new("Ödeyen", d.MusteriAdSoyad),
                    new("Tür", Gosterim.OdemeTuruAdi(odeme.Tur)),
                    new("Yöntem", Gosterim.OdemeYontemiAdi(odeme.Yontem)),
                    new("Tutar", Gosterim.Para(odeme.Tutar)),
                    new("Tahsil eden", odeme.KullaniciAdSoyad),
                ]),
                new("Hesap",
                [
                    new("Toplam ücret", Gosterim.Para(d.Toplam)),
                    new("Bu ödemeye kadar net ödenen", Gosterim.Para(netOdenen)),
                    new("Kalan", Gosterim.Para(d.Toplam - netOdenen)),
                ]),
            ],
            ["Kalan tutar, makbuzun düzenlendiği andaki toplam ücrete göre hesaplanmıştır."],
            ["Ödeyen imzası", $"Tahsil eden ({odeme.KullaniciAdSoyad})"]);
    }

    private static void Ekle(List<BelgeSatiri> satirlar, string etiket, string? deger)
    {
        if (!string.IsNullOrWhiteSpace(deger))
        {
            satirlar.Add(new BelgeSatiri(etiket, deger));
        }
    }

    private static string Dolu(string? metin) => string.IsNullOrWhiteSpace(metin) ? Yok : metin;

    private static string Onay(bool onayli) => onayli ? "Müşteri onayladı" : "Onaylanmadı";
}
