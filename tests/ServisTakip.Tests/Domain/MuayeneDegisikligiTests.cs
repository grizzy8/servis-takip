using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

/// <summary>docs/gereksinimler.md O2: Iptal/Onarilamadi'ya gecerken muayene ucreti ve bayragi degistirilebilir.</summary>
public class MuayeneDegisikligiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private const int Resepsiyonist = 1;
    private const int Teknisyen = 2;

    private static IsEmri Yeni() =>
        IsEmri.Ac("2026-000020", 10, Resepsiyonist, "Ekran kırık", true, true, muayeneUcreti: 100m, muayeneUcretiAlinir: true, Simdi);

    private static IsEmri IncelemedeOlan()
    {
        var isEmri = Yeni();
        isEmri.TeknisyenAta(Teknisyen);
        isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Teknisyen, Teknisyen, Simdi);
        return isEmri;
    }

    [Fact]
    public void Iptal_withMuayeneChange_updatesFeeAndFlagTogetherWithTransition()
    {
        var isEmri = Yeni();

        isEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Resepsiyon, Resepsiyonist, Simdi, muayene: new MuayeneDegisikligi(150m, false));

        Assert.Equal(IsEmriDurumu.Iptal, isEmri.Durum);
        Assert.Equal(150m, isEmri.MuayeneUcreti);
        Assert.False(isEmri.MuayeneUcretiAlinir);
    }

    [Fact]
    public void Onarilamadi_withMuayeneChange_updatesFeeAndFlag()
    {
        var isEmri = IncelemedeOlan();

        isEmri.DurumDegistir(IsEmriDurumu.Onarilamadi, Rol.Teknisyen, Teknisyen, Simdi, muayene: new MuayeneDegisikligi(0m, true));

        Assert.Equal(IsEmriDurumu.Onarilamadi, isEmri.Durum);
        Assert.Equal(0m, isEmri.MuayeneUcreti);
        Assert.True(isEmri.MuayeneUcretiAlinir);
    }

    [Fact]
    public void Iptal_withoutMuayeneChange_keepsKabulValues()
    {
        var isEmri = Yeni();

        isEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Resepsiyon, Resepsiyonist, Simdi);

        Assert.Equal(100m, isEmri.MuayeneUcreti);
        Assert.True(isEmri.MuayeneUcretiAlinir);
    }

    [Theory]
    [InlineData(IsEmriDurumu.Onarimda)]
    [InlineData(IsEmriDurumu.OnayBekliyor)]
    [InlineData(IsEmriDurumu.ParcaBekliyor)]
    [InlineData(IsEmriDurumu.Hazir)]
    [InlineData(IsEmriDurumu.TeslimEdildi)]
    public void Muayene_forNonClosureTargets_throwsAndChangesNothing(IsEmriDurumu hedef)
    {
        var isEmri = Yeni();
        var degisiklik = new MuayeneDegisikligi(999m, false);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(hedef, Rol.Yonetici, 99, Simdi, yoneticiNedeni: "Test", bakiye: 0m, muayene: degisiklik));

        Assert.Equal(IsEmriDurumu.Beklemede, isEmri.Durum);
        Assert.Equal(100m, isEmri.MuayeneUcreti);
        Assert.True(isEmri.MuayeneUcretiAlinir);
    }

    [Fact]
    public void Muayene_negativeFee_throwsAndKeepsStateAndFee()
    {
        var isEmri = Yeni();

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Resepsiyon, Resepsiyonist, Simdi, muayene: new MuayeneDegisikligi(-1m, true)));

        Assert.Equal(IsEmriDurumu.Beklemede, isEmri.Durum);
        Assert.Equal(100m, isEmri.MuayeneUcreti);
    }

    [Fact]
    public void Muayene_withInvalidTransition_throwsAndKeepsFee()
    {
        var isEmri = Yeni();

        // Beklemede -> Onarilamadi tanimli degil; Resepsiyon yapamaz.
        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Onarilamadi, Rol.Resepsiyon, Resepsiyonist, Simdi, muayene: new MuayeneDegisikligi(5m, false)));

        Assert.Equal(100m, isEmri.MuayeneUcreti);
        Assert.True(isEmri.MuayeneUcretiAlinir);
    }

    [Fact]
    public void Muayene_changeFlowsIntoTotalFormula()
    {
        var isEmri = Yeni();
        isEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Resepsiyon, Resepsiyonist, Simdi, muayene: new MuayeneDegisikligi(250m, true));

        Assert.Equal(250m, Ucretlendirme.Toplam(isEmri, [], []));

        var ucretsiz = Yeni();
        ucretsiz.DurumDegistir(IsEmriDurumu.Iptal, Rol.Resepsiyon, Resepsiyonist, Simdi, muayene: new MuayeneDegisikligi(250m, false));

        Assert.Equal(0m, Ucretlendirme.Toplam(ucretsiz, [], []));
    }
}
