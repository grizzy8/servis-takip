using ServisTakip.Application.Raporlar;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application.Raporlar;

/// <summary>Rapor verisinin ekranda ve çıktıda aynı görünen tabloya çevrilmesi.</summary>
public class RaporTablolariTests
{
    private static readonly DateOnly Bas = new(2026, 10, 1);
    private static readonly DateOnly Bit = new(2026, 12, 31);

    [Fact]
    public void AylikGelir_formatsMonthNamesInTurkishAndMoney_withTotalSummary()
    {
        var rapor = new AylikGelirRaporu(Bas, Bit,
            [new(2026, 10, 1000m, 100m, 900m), new(2026, 12, 500m, 0m, 500m)], 1400m);

        var tablo = RaporTablolari.AylikGelir(rapor);

        Assert.Equal("Aylık Gelir", tablo.Baslik);
        Assert.Equal("01.10.2026 – 31.12.2026", tablo.AraBaslik);
        Assert.Equal(["Ay", "Alınan (Kapora + Nihai)", "İade", "Net tahsilat"], tablo.Kolonlar);
        Assert.Equal(["Ekim 2026", "1.000,00 ₺", "100,00 ₺", "900,00 ₺"], tablo.Satirlar[0]);
        Assert.Equal(["Aralık 2026", "500,00 ₺", "0,00 ₺", "500,00 ₺"], tablo.Satirlar[1]);
        Assert.Equal(["Toplam net tahsilat: 1.400,00 ₺"], tablo.Ozet);
    }

    [Fact]
    public void AcikIsEmirleri_listsStatusNamesAndCounts_withTotal()
    {
        var rapor = new AcikIsEmriRaporu(Bas, Bit, [new(IsEmriDurumu.Beklemede, 3), new(IsEmriDurumu.ParcaBekliyor, 2)], 5);

        var tablo = RaporTablolari.AcikIsEmirleri(rapor);

        Assert.Equal("Açık İş Emirleri", tablo.Baslik);
        Assert.Equal(["Durum", "Adet"], tablo.Kolonlar);
        Assert.Equal(["Beklemede", "3"], tablo.Satirlar[0]);
        Assert.Equal(["Parça Bekliyor", "2"], tablo.Satirlar[1]);
        Assert.Equal(["Toplam açık iş emri: 5"], tablo.Ozet);
    }

    [Fact]
    public void ParcaKullanimi_numbersRows_andExplainsEmptyResult()
    {
        var dolu = RaporTablolari.ParcaKullanimi(new ParcaKullanimRaporu(Bas, Bit, [new(1, "Ekran", 7, 5), new(2, "Pil", 4, 4)]));
        var bos = RaporTablolari.ParcaKullanimi(new ParcaKullanimRaporu(Bas, Bit, []));

        Assert.Equal("En Çok Kullanılan Parçalar", dolu.Baslik);
        Assert.Equal(["Sıra", "Parça", "Toplam adet", "İş emri sayısı"], dolu.Kolonlar);
        Assert.Equal(["1", "Ekran", "7", "5"], dolu.Satirlar[0]);
        Assert.Equal(["2", "Pil", "4", "4"], dolu.Satirlar[1]);
        Assert.Empty(bos.Satirlar);
        Assert.Equal(["Bu aralıkta onarılarak teslim edilmiş iş emrinde parça kullanımı yok."], bos.Ozet);
        Assert.Contains(dolu.Ozet, o => o.Contains("onarılarak teslim edilmiş"));
    }
}
