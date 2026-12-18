using ServisTakip.Application.Ai;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Sunum;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application.Sunum;

public class GosterimTests
{
    [Theory]
    [InlineData(IsEmriDurumu.Beklemede, "Beklemede")]
    [InlineData(IsEmriDurumu.Incelemede, "İncelemede")]
    [InlineData(IsEmriDurumu.OnayBekliyor, "Onay Bekliyor")]
    [InlineData(IsEmriDurumu.Onarimda, "Onarımda")]
    [InlineData(IsEmriDurumu.ParcaBekliyor, "Parça Bekliyor")]
    [InlineData(IsEmriDurumu.Hazir, "Hazır")]
    [InlineData(IsEmriDurumu.TeslimEdildi, "Teslim Edildi")]
    [InlineData(IsEmriDurumu.Onarilamadi, "Onarılamadı")]
    [InlineData(IsEmriDurumu.Iptal, "İptal")]
    public void DurumAdi_usesTurkishNamesFromGlossary(IsEmriDurumu durum, string beklenen) =>
        Assert.Equal(beklenen, Gosterim.DurumAdi(durum));

    [Theory]
    [InlineData(Rol.Resepsiyon, "Resepsiyon")]
    [InlineData(Rol.Teknisyen, "Teknisyen")]
    [InlineData(Rol.Yonetici, "Yönetici")]
    public void RolAdi_usesTurkishNames(Rol rol, string beklenen) =>
        Assert.Equal(beklenen, Gosterim.RolAdi(rol));

    [Theory]
    [InlineData(OdemeTuru.Kapora, "Kapora")]
    [InlineData(OdemeTuru.Nihai, "Nihai ödeme")]
    [InlineData(OdemeTuru.Iade, "İade")]
    public void OdemeTuruAdi_usesTurkishNames(OdemeTuru tur, string beklenen) =>
        Assert.Equal(beklenen, Gosterim.OdemeTuruAdi(tur));

    [Theory]
    [InlineData(OdemeYontemi.Nakit, "Nakit")]
    [InlineData(OdemeYontemi.Kart, "Kart")]
    [InlineData(OdemeYontemi.Havale, "Havale")]
    public void OdemeYontemiAdi_usesTurkishNames(OdemeYontemi yontem, string beklenen) =>
        Assert.Equal(beklenen, Gosterim.OdemeYontemiAdi(yontem));

    [Fact]
    public void GarantiBitisi_notShown_isDash()
    {
        Assert.Equal("-", Gosterim.GarantiBitisi(false, null));
        Assert.Equal("-", Gosterim.GarantiBitisi(false, new DateTime(2027, 3, 5, 12, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void GarantiBitisi_shownWithoutEnd_isOutOfWarranty() =>
        Assert.Equal("garanti dışı", Gosterim.GarantiBitisi(true, null));

    [Fact]
    public void GarantiBitisi_shownWithEnd_isTurkeyLocalDate() =>
        // 5 Mart 22:30 UTC = 6 Mart 01:30 Türkiye saati
        Assert.Equal("06.03.2027", Gosterim.GarantiBitisi(true, new DateTime(2027, 3, 5, 22, 30, 0, DateTimeKind.Utc)));

    [Theory]
    [InlineData(AiSonucDurumu.Cagrilmadi, null, "AI önerisi henüz alınmadı.")]
    [InlineData(AiSonucDurumu.Kapali, null, "AI önerisi alınamadı; yeniden deneyebilir ya da kategoriyi elle seçebilirsiniz.")]
    [InlineData(AiSonucDurumu.EminDegil, null, "AI emin değil; kategoriyi elle seçin.")]
    [InlineData(AiSonucDurumu.Onerildi, "Ekran", "AI önerisi: Ekran")]
    public void AiDurumMetni_describesEachOutcomeInPlainTurkish(AiSonucDurumu durum, string? kategori, string beklenen) =>
        Assert.Equal(beklenen, Gosterim.AiDurumMetni(durum, kategori));

    [Fact]
    public void KategoriOzeti_noApprovedCategory_saysSo() =>
        Assert.Equal("Onaylı kategori yok.", Gosterim.KategoriOzeti(null));

    [Fact]
    public void KategoriOzeti_showsHoursAndPartTypesFromTheCategoryTable() =>
        Assert.Equal(
            "Onaylı kategori: Ekran · Tahmini süre: 3 saat · Olası parça türleri: Cam, LCD",
            Gosterim.KategoriOzeti(new KategoriBilgisi(1, "Ekran", 3, ["Cam", "LCD"], true)));

    [Fact]
    public void KategoriOzeti_unconfirmedSuggestion_showsHoursAndPartTypesButSaysNotConfirmed() =>
        Assert.Equal(
            "Onaylanmamış kategori: Ekran · Tahmini süre: 3 saat · Olası parça türleri: Cam, LCD",
            Gosterim.KategoriOzeti(new KategoriBilgisi(1, "Ekran", 3, ["Cam", "LCD"], true), onayli: false));

    [Fact]
    public void KategoriOzeti_withoutPartTypes_showsDash() =>
        Assert.Equal(
            "Onaylı kategori: Yazılım · Tahmini süre: 1 saat · Olası parça türleri: -",
            Gosterim.KategoriOzeti(new KategoriBilgisi(2, "Yazılım", 1, [], true)));

    [Fact]
    public void DurumAdi_coversEveryEnumValueWithDistinctNames()
    {
        var adlar = Enum.GetValues<IsEmriDurumu>().Select(Gosterim.DurumAdi).ToList();

        Assert.Equal(adlar.Count, adlar.Distinct().Count());
        Assert.All(adlar, a => Assert.False(string.IsNullOrWhiteSpace(a)));
    }

    [Theory]
    [InlineData(CihazTuru.Telefon, "Telefon")]
    [InlineData(CihazTuru.Bilgisayar, "Bilgisayar")]
    public void CihazTuruAdi_isTurkish(CihazTuru tur, string beklenen) => Assert.Equal(beklenen, Gosterim.CihazTuruAdi(tur));

    [Theory]
    [InlineData("1234.5", "1.234,50 ₺")]
    [InlineData("0", "0,00 ₺")]
    [InlineData("-15.255", "-15,26 ₺")]
    public void Para_usesTurkishFormatRegardlessOfCurrentCulture(string tutar, string beklenen)
    {
        var onceki = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Assert.Equal(beklenen, Gosterim.Para(decimal.Parse(tutar, System.Globalization.CultureInfo.InvariantCulture)));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = onceki;
        }
    }

    [Fact]
    public void Tarih_convertsUtcToTurkeyLocalTime()
    {
        var utc = new DateTime(2026, 12, 1, 21, 30, 0, DateTimeKind.Utc);

        Assert.Equal("02.12.2026 00:30", Gosterim.Tarih(utc));
    }

    [Fact]
    public void Tarih_nullShowsDash() => Assert.Equal("-", Gosterim.Tarih(null));

    [Fact]
    public void GarantiMetni_notShown_explainsThereIsNoWarrantyInfo()
    {
        var metin = Gosterim.GarantiMetni(GarantiBilgisi.Gosterilmez);

        Assert.Contains("garanti bilgisi yok", metin);
    }

    [Fact]
    public void GarantiMetni_inCoverage_listsItemsWithEndDatesAndMarksOutOfWarranty()
    {
        var bilgi = new GarantiBilgisi(true, true,
        [
            new GarantiSatiri("Ekran", new DateTime(2026, 12, 20, 21, 30, 0, DateTimeKind.Utc)),
            new GarantiSatiri("İşçilik", null),
        ]);

        var satirlar = Gosterim.GarantiMetni(bilgi).Split('\n');

        Assert.Equal("Garanti kapsamında", satirlar[0]);
        Assert.Equal("Ekran: 21.12.2026 tarihine kadar", satirlar[1]); // 20 Aralık 21:30 UTC = 21 Aralık TR
        Assert.Equal("İşçilik: garanti dışı", satirlar[2]);
    }

    [Fact]
    public void GarantiMetni_expired_saysWarrantyHasEnded()
    {
        var bilgi = new GarantiBilgisi(true, false, [new GarantiSatiri("Ekran", new DateTime(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc))]);

        Assert.StartsWith("Garanti süresi dolmuş", Gosterim.GarantiMetni(bilgi));
    }
}
