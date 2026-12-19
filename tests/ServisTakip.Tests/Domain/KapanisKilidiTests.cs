using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

/// <summary>docs/gereksinimler.md B2: kapanis kilidi ve yonetici override'i (neden zorunlu, izlenir).</summary>
public class KapanisKilidiTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Sonra = Simdi.AddHours(2);
    private const int YoneticiId = 99;

    private static IsEmri Kapali(IsEmriDurumu hedef)
    {
        var isEmri = IsEmri.Ac("2026-000010", 10, 1, "Ekran kırık", true, true, 100m, true, Simdi);
        var yol = hedef switch
        {
            IsEmriDurumu.Iptal => new[] { IsEmriDurumu.Iptal },
            IsEmriDurumu.Onarilamadi => [IsEmriDurumu.Incelemede, IsEmriDurumu.Onarilamadi],
            _ => [IsEmriDurumu.Incelemede, IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Onarimda, IsEmriDurumu.Hazir],
        };
        foreach (var adim in yol)
        {
            if (adim == IsEmriDurumu.OnayBekliyor)
            {
                isEmri.ArizaTespitiGir("Test tespiti", 100m);
            }

            isEmri.DurumDegistir(adim, Rol.Yonetici, YoneticiId, Simdi);
        }
        if (hedef == IsEmriDurumu.TeslimEdildi)
        {
            isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, YoneticiId, Simdi, bakiye: 0m);
        }
        return isEmri;
    }

    private static IsEmri Acik() => IsEmri.Ac("2026-000011", 10, 1, "Şarj", true, true, 100m, true, Simdi);

    private static IslemYapan Yonetici(string? neden = "Müşteri talebi") =>
        new(Rol.Yonetici, YoneticiId, Sonra, neden);

    private static Parca YeniParca() => new("Ekran", "Ekran", 1500m, 1, 180);

    public static TheoryData<IsEmriDurumu> KapaliDurumlar() => new()
    {
        IsEmriDurumu.Iptal,
        IsEmriDurumu.Onarilamadi,
        IsEmriDurumu.TeslimEdildi,
    };

    [Theory]
    [MemberData(nameof(KapaliDurumlar))]
    public void KapanisKilidiniUygula_managerWithReason_passesAndRecordsIntervention(IsEmriDurumu durum)
    {
        var isEmri = Kapali(durum);

        isEmri.KapanisKilidiniUygula("Parça eklendi", Yonetici("Garanti jesti"));

        var kayit = Assert.Single(isEmri.KilitMudahaleleri);
        Assert.Equal(YoneticiId, kayit.KullaniciId);
        Assert.Equal(Sonra, kayit.Tarih);
        Assert.Equal("Parça eklendi", kayit.Islem);
        Assert.Equal("Garanti jesti", kayit.Neden);
    }

    [Theory]
    [MemberData(nameof(KapaliDurumlar))]
    public void KapanisKilidiniUygula_managerWithoutReason_throwsAndRecordsNothing(IsEmriDurumu durum)
    {
        var isEmri = Kapali(durum);

        Assert.Throws<DomainKuraliException>(() => isEmri.KapanisKilidiniUygula("Parça eklendi", Yonetici(" ")));
        Assert.Throws<DomainKuraliException>(() => isEmri.KapanisKilidiniUygula("Parça eklendi", Yonetici(null)));
        Assert.Empty(isEmri.KilitMudahaleleri);
    }

    [Theory]
    [InlineData(Rol.Resepsiyon)]
    [InlineData(Rol.Teknisyen)]
    public void KapanisKilidiniUygula_nonManager_throwsEvenWithReason(Rol rol)
    {
        var isEmri = Kapali(IsEmriDurumu.Iptal);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.KapanisKilidiniUygula("Parça eklendi", new IslemYapan(rol, 5, Sonra, "Neden")));
        Assert.Empty(isEmri.KilitMudahaleleri);
    }

    [Fact]
    public void KapanisKilidiniUygula_withoutActor_throwsOnClosedOrder()
    {
        Assert.Throws<DomainKuraliException>(() => Kapali(IsEmriDurumu.Iptal).KapanisKilidiniUygula("Parça eklendi"));
    }

    [Fact]
    public void KapanisKilidiniUygula_openOrder_recordsNothingEvenForManager()
    {
        var isEmri = Acik();

        isEmri.KapanisKilidiniUygula("Parça eklendi", Yonetici());

        Assert.Empty(isEmri.KilitMudahaleleri);
    }

    // --- Fabrikalar override'i kullanir ---

    [Fact]
    public void KullanilanParca_Ekle_closedOrderManagerWithReason_succeedsAndRecords()
    {
        var isEmri = Kapali(IsEmriDurumu.Onarilamadi);

        var satir = KullanilanParca.Ekle(isEmri, YeniParca(), 1, Sonra, Yonetici());

        Assert.Equal(1, satir.Adet);
        Assert.Equal("Parça eklendi", Assert.Single(isEmri.KilitMudahaleleri).Islem);
    }

    [Fact]
    public void KullanilanParca_Ekle_invalidInputByManager_recordsNoIntervention()
    {
        var isEmri = Kapali(IsEmriDurumu.Onarilamadi);

        Assert.Throws<DomainKuraliException>(() => KullanilanParca.Ekle(isEmri, YeniParca(), 0, Sonra, Yonetici()));

        Assert.Empty(isEmri.KilitMudahaleleri);
    }

    [Fact]
    public void IsEmriHizmeti_EkleAndUcretDegistir_closedOrderManager_recordsBoth()
    {
        var isEmri = Kapali(IsEmriDurumu.TeslimEdildi);
        var hizmet = new HizmetKalemi("İşçilik", 100m, 30);

        var satir = IsEmriHizmeti.Ekle(isEmri, hizmet, Sonra, yapan: Yonetici("Eksik işçilik"));
        satir.UcretDegistir(isEmri, 250m, Yonetici("Fiyat düzeltme"));

        Assert.Equal(250m, satir.Ucret);
        Assert.Equal(2, isEmri.KilitMudahaleleri.Count);
        Assert.Equal("Hizmet eklendi", isEmri.KilitMudahaleleri[0].Islem);
        Assert.Equal("Hizmet ücreti değiştirildi", isEmri.KilitMudahaleleri[1].Islem);
    }

    [Fact]
    public void IsEmriHizmeti_UcretDegistir_negativeByManager_recordsNoIntervention()
    {
        var isEmri = Kapali(IsEmriDurumu.Iptal);
        var satir = IsEmriHizmeti.Ekle(isEmri, new HizmetKalemi("İşçilik", 100m, 0), Sonra, yapan: Yonetici());
        var onceki = isEmri.KilitMudahaleleri.Count;

        Assert.Throws<DomainKuraliException>(() => satir.UcretDegistir(isEmri, -1m, Yonetici()));

        Assert.Equal(onceki, isEmri.KilitMudahaleleri.Count);
    }

    // --- Tahmini ucret ve tespit de kilitli ---

    [Theory]
    [MemberData(nameof(KapaliDurumlar))]
    public void ArizaTespitiGir_closedOrderWithoutOverride_throws(IsEmriDurumu durum)
    {
        var isEmri = Kapali(durum);
        var (oncekiTespit, oncekiUcret) = (isEmri.ArizaTespiti, isEmri.TahminiUcret);

        Assert.Throws<DomainKuraliException>(() => isEmri.ArizaTespitiGir("Batarya", 500m));
        Assert.Equal((oncekiTespit, oncekiUcret), (isEmri.ArizaTespiti, isEmri.TahminiUcret));
    }

    [Theory]
    [InlineData(IsEmriDurumu.Iptal)]
    [InlineData(IsEmriDurumu.Onarilamadi)]
    public void ArizaTespitiGir_cancelledOrFailed_managerWithReason_updatesAndRecords(IsEmriDurumu durum)
    {
        var isEmri = Kapali(durum);

        isEmri.ArizaTespitiGir("Batarya", 500m, Yonetici("Tespit düzeltme"));

        Assert.Equal(500m, isEmri.TahminiUcret);
        Assert.Equal("Tahmini ücret ve tespit değiştirildi", Assert.Single(isEmri.KilitMudahaleleri).Islem);
    }

    [Fact]
    public void ArizaTespitiGir_openOrder_stillWorksWithoutActor()
    {
        var isEmri = Acik();
        isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Yonetici, YoneticiId, Simdi);

        isEmri.ArizaTespitiGir("Batarya", 500m);

        Assert.Equal(500m, isEmri.TahminiUcret);
        Assert.Empty(isEmri.KilitMudahaleleri);
    }

    [Fact]
    public void KapanisKilidiMudahalesi_isCreatedOnlyByTheOrder_andRequiresReason()
    {
        // Yonetici nedensiz kayit olusturulamaz; ayrica internal ctor disaridan erisilmez.
        var isEmri = Kapali(IsEmriDurumu.Iptal);

        Assert.Throws<DomainKuraliException>(() => isEmri.KapanisKilidiniUygula("X", Yonetici("  ")));
    }
}
