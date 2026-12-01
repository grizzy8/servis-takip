using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

public class IsEmriTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private const int Resepsiyonist = 1;
    private const int Teknisyen = 2;
    private const int Yonetici = 99;

    private static IsEmri Yeni(
        string isEmriNo = "2026-000001",
        string sikayet = "Şarj olmuyor",
        decimal muayene = 100m,
        DateTime? acilis = null) =>
        IsEmri.Ac(
            isEmriNo: isEmriNo,
            cihazId: 10,
            olusturanId: Resepsiyonist,
            arizaSikayeti: sikayet,
            kilitHesapOnayi: true,
            veriKaybiOnayi: true,
            muayeneUcreti: muayene,
            muayeneUcretiAlinir: true,
            acilisTarihi: acilis ?? Simdi);

    // Yonetici tanimli gecisleri neden girmeden yapabilir; testlerde hizli ilerlemek icin kullanilir.
    private static IsEmri Ilerle(IsEmri isEmri, params IsEmriDurumu[] yol)
    {
        foreach (var hedef in yol)
        {
            if (hedef == IsEmriDurumu.OnayBekliyor && isEmri.ArizaTespiti is null)
            {
                isEmri.ArizaTespitiGir("Test tespiti", 100m);
            }

            isEmri.DurumDegistir(hedef, Rol.Yonetici, Yonetici, Simdi);
        }
        return isEmri;
    }

    [Fact]
    public void Ac_createsPendingOrderWithInitialHistoryRow()
    {
        var isEmri = Yeni();

        Assert.Equal(IsEmriDurumu.Beklemede, isEmri.Durum);
        Assert.Equal(AiSonucDurumu.Cagrilmadi, isEmri.AiSonucDurumu);
        Assert.Null(isEmri.Sonuc);
        Assert.Null(isEmri.TeslimTarihi);

        var ilk = Assert.Single(isEmri.DurumGecmisi);
        Assert.Null(ilk.EskiDurum);
        Assert.Equal(IsEmriDurumu.Beklemede, ilk.YeniDurum);
        Assert.Equal(Resepsiyonist, ilk.KullaniciId);
        Assert.Equal(Simdi, ilk.Tarih);
        Assert.False(ilk.YoneticiMudahalesi);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Ac_blankComplaint_throws(string sikayet)
    {
        Assert.Throws<DomainKuraliException>(() => Yeni(sikayet: sikayet));
    }

    [Fact]
    public void Ac_blankOrderNumber_throws()
    {
        Assert.Throws<DomainKuraliException>(() => Yeni(isEmriNo: " "));
    }

    [Fact]
    public void Ac_negativeInspectionFee_throws()
    {
        Assert.Throws<DomainKuraliException>(() => Yeni(muayene: -1m));
    }

    [Fact]
    public void Ac_nonUtcOpeningDate_throws()
    {
        var yerel = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Local);

        Assert.Throws<DomainKuraliException>(() => Yeni(acilis: yerel));
    }

    [Fact]
    public void DurumDegistir_assignedTechnicianAllowedTransition_changesStateAndLogs()
    {
        var isEmri = Yeni();
        isEmri.TeknisyenAta(Teknisyen);

        isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Teknisyen, Teknisyen, Simdi.AddHours(1));

        Assert.Equal(IsEmriDurumu.Incelemede, isEmri.Durum);
        var son = isEmri.DurumGecmisi[^1];
        Assert.Equal(IsEmriDurumu.Beklemede, son.EskiDurum);
        Assert.Equal(IsEmriDurumu.Incelemede, son.YeniDurum);
        Assert.Equal(Teknisyen, son.KullaniciId);
        Assert.False(son.YoneticiMudahalesi);
    }

    [Fact]
    public void DurumDegistir_technicianNotAssigned_throwsAndKeepsState()
    {
        var isEmri = Yeni();
        isEmri.TeknisyenAta(Teknisyen);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Teknisyen, 3, Simdi));

        Assert.Equal(IsEmriDurumu.Beklemede, isEmri.Durum);
        Assert.Single(isEmri.DurumGecmisi);
    }

    [Fact]
    public void DurumDegistir_technicianWithoutAnyAssignment_throws()
    {
        var isEmri = Yeni();

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Teknisyen, Teknisyen, Simdi));
    }

    [Fact]
    public void DurumDegistir_roleWithoutPermission_throws()
    {
        var isEmri = Yeni();

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Resepsiyon, Resepsiyonist, Simdi));
        Assert.Equal(IsEmriDurumu.Beklemede, isEmri.Durum);
    }

    [Fact]
    public void DurumDegistir_undefinedTransitionForReceptionist_throws()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Hazir, Rol.Resepsiyon, Resepsiyonist, Simdi));
    }

    [Fact]
    public void DurumDegistir_managerUndefinedTransitionWithoutReason_throws()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede, IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Onarimda, IsEmriDurumu.Hazir);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Onarimda, Rol.Yonetici, Yonetici, Simdi));
        Assert.Equal(IsEmriDurumu.Hazir, isEmri.Durum);
    }

    [Fact]
    public void DurumDegistir_managerUndefinedTransitionWithReason_marksIntervention()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede, IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Onarimda, IsEmriDurumu.Hazir);

        isEmri.DurumDegistir(IsEmriDurumu.Onarimda, Rol.Yonetici, Yonetici, Simdi, yoneticiNedeni: "Son kontrolde sorun çıktı");

        Assert.Equal(IsEmriDurumu.Onarimda, isEmri.Durum);
        var son = isEmri.DurumGecmisi[^1];
        Assert.True(son.YoneticiMudahalesi);
        Assert.Equal("Son kontrolde sorun çıktı", son.Neden);
    }

    [Fact]
    public void DurumDegistir_managerDefinedTransition_isNotMarkedAsIntervention()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);

        Assert.False(isEmri.DurumGecmisi[^1].YoneticiMudahalesi);
        Assert.Null(isEmri.DurumGecmisi[^1].Neden);
    }

    [Theory]
    [InlineData(IsEmriDurumu.Hazir, IsEmriSonucu.Onarildi)]
    [InlineData(IsEmriDurumu.Onarilamadi, IsEmriSonucu.Onarilamadi)]
    [InlineData(IsEmriDurumu.Iptal, IsEmriSonucu.Iptal)]
    public void DurumDegistir_toTeslimEdildi_setsResultAndDeliveryDate(IsEmriDurumu oncekiDurum, IsEmriSonucu beklenenSonuc)
    {
        var isEmri = Yeni();
        Ilerle(isEmri, YolBaslangicaKadar(oncekiDurum));
        var teslimZamani = Simdi.AddDays(2);

        isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon, Resepsiyonist, teslimZamani, bakiye: 0m);

        Assert.Equal(IsEmriDurumu.TeslimEdildi, isEmri.Durum);
        Assert.Equal(beklenenSonuc, isEmri.Sonuc);
        Assert.Equal(teslimZamani, isEmri.TeslimTarihi);
    }

    [Fact]
    public void DurumDegistir_managerLeavesTeslimEdildi_clearsResultAndDeliveryDate()
    {
        var isEmri = Ilerle(Yeni(), YolBaslangicaKadar(IsEmriDurumu.Hazir));
        isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon, Resepsiyonist, Simdi, bakiye: 0m);

        isEmri.DurumDegistir(IsEmriDurumu.Hazir, Rol.Yonetici, Yonetici, Simdi, yoneticiNedeni: "Yanlış teslim kaydı");

        Assert.Equal(IsEmriDurumu.Hazir, isEmri.Durum);
        Assert.Null(isEmri.Sonuc);
        Assert.Null(isEmri.TeslimTarihi);
    }

    [Fact]
    public void DurumDegistir_overrideToTeslimEdildiFromOpenState_needsExplicitResult()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, Yonetici, Simdi, yoneticiNedeni: "Müşteri aldı", bakiye: 0m));
        Assert.Equal(IsEmriDurumu.Incelemede, isEmri.Durum);

        isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, Yonetici, Simdi, yoneticiNedeni: "Müşteri aldı", bakiye: 0m, sonuc: IsEmriSonucu.Iptal);

        Assert.Equal(IsEmriSonucu.Iptal, isEmri.Sonuc);
    }

    [Fact]
    public void DurumDegistir_nonUtcTime_throws()
    {
        var isEmri = Yeni();
        isEmri.TeknisyenAta(Teknisyen);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Teknisyen, Teknisyen, DateTime.Now));
    }

    [Fact]
    public void TeknisyenAta_whenDelivered_throwsBecauseOrderIsReadOnly()
    {
        var isEmri = Ilerle(Yeni(), YolBaslangicaKadar(IsEmriDurumu.Hazir));
        isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon, Resepsiyonist, Simdi, bakiye: 0m);

        Assert.Throws<DomainKuraliException>(() => isEmri.TeknisyenAta(Teknisyen));
    }

    // --- D10: dışarıdan değiştirilemeyen koleksiyonlar ---

    [Fact]
    public void HistoryAndInterventionCollections_cannotBeModifiedThroughACast()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);

        Assert.False(isEmri.DurumGecmisi is IList<IsEmriDurumGecmisi> { IsReadOnly: false });
        Assert.False(isEmri.DurumGecmisi is List<IsEmriDurumGecmisi>);
        Assert.False(isEmri.KilitMudahaleleri is IList<KapanisKilidiMudahalesi> { IsReadOnly: false });
        Assert.False(isEmri.KilitMudahaleleri is List<KapanisKilidiMudahalesi>);
    }

    [Fact]
    public void DurumGecmisi_reflectsLaterTransitionsOnTheSameReference()
    {
        var isEmri = Yeni();
        var gecmis = isEmri.DurumGecmisi;
        var onceki = gecmis.Count;

        isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Yonetici, Yonetici, Simdi);

        Assert.Equal(onceki + 1, isEmri.DurumGecmisi.Count);
    }

    [Fact]
    public void ArizaTespitiGir_savesFindingAndEstimate()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);

        isEmri.ArizaTespitiGir("Batarya şişmiş", 850m);

        Assert.Equal("Batarya şişmiş", isEmri.ArizaTespiti);
        Assert.Equal(850m, isEmri.TahminiUcret);
    }

    [Fact]
    public void ArizaTespitiGir_blankFindingOrNegativeEstimate_throws()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);

        Assert.Throws<DomainKuraliException>(() => isEmri.ArizaTespitiGir(" ", 100m));
        Assert.Throws<DomainKuraliException>(() => isEmri.ArizaTespitiGir("Batarya", -5m));
    }

    // --- D14: tespit zamanı ve Onay Bekliyor şartı ---

    [Fact]
    public void ArizaTespitiGir_whilePending_isRejectedAndNothingChanges()
    {
        var isEmri = Yeni();

        var hata = Assert.Throws<DomainKuraliException>(() => isEmri.ArizaTespitiGir("Batarya şişmiş", 850m));

        Assert.Contains("incelemeye alındıktan sonra", hata.Message);
        Assert.Null(isEmri.ArizaTespiti);
        Assert.Null(isEmri.TahminiUcret);
    }

    [Theory]
    [InlineData(IsEmriDurumu.Incelemede)]
    [InlineData(IsEmriDurumu.OnayBekliyor)]
    [InlineData(IsEmriDurumu.Onarimda)]
    [InlineData(IsEmriDurumu.Hazir)]
    public void ArizaTespitiGir_afterInspectionStarted_isAllowed(IsEmriDurumu durum)
    {
        var yol = YolBaslangicaKadar(IsEmriDurumu.Hazir);
        var isEmri = Ilerle(Yeni(), yol.Take(Array.IndexOf(yol, durum) + 1).ToArray());

        isEmri.ArizaTespitiGir("Güncel tespit", 200m);

        Assert.Equal(("Güncel tespit", 200m), (isEmri.ArizaTespiti, isEmri.TahminiUcret));
    }

    [Fact]
    public void OnayBekliyorGecisi_withoutFinding_isRejected()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);
        isEmri.TeknisyenAta(Teknisyen);

        var hata = Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.OnayBekliyor, Rol.Teknisyen, Teknisyen, Simdi));

        Assert.Contains("arıza tespiti ve tahmini ücret", hata.Message);
        Assert.Equal(IsEmriDurumu.Incelemede, isEmri.Durum);
        Assert.Single(isEmri.DurumGecmisi, g => g.YeniDurum == IsEmriDurumu.Incelemede);
        Assert.DoesNotContain(isEmri.DurumGecmisi, g => g.YeniDurum == IsEmriDurumu.OnayBekliyor);
    }

    [Fact]
    public void OnayBekliyorGecisi_withFindingButNoEstimate_isRejected()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);
        isEmri.TeknisyenAta(Teknisyen);
        isEmri.ArizaTespitiGir("Batarya şişmiş", null);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.OnayBekliyor, Rol.Teknisyen, Teknisyen, Simdi));
    }

    [Fact]
    public void OnayBekliyorGecisi_withFindingAndZeroEstimate_isAllowed()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);
        isEmri.TeknisyenAta(Teknisyen);
        isEmri.ArizaTespitiGir("Garanti kapsamında", 0m);

        isEmri.DurumDegistir(IsEmriDurumu.OnayBekliyor, Rol.Teknisyen, Teknisyen, Simdi);

        Assert.Equal(IsEmriDurumu.OnayBekliyor, isEmri.Durum);
    }

    [Fact]
    public void OnayBekliyorGecisi_managerOverrideWithReason_skipsTheRequirementAndIsMarkedAsIntervention()
    {
        var isEmri = Yeni();

        isEmri.DurumDegistir(IsEmriDurumu.OnayBekliyor, Rol.Yonetici, Yonetici, Simdi, "Tespit sonra girilecek");

        Assert.Equal(IsEmriDurumu.OnayBekliyor, isEmri.Durum);
        Assert.True(isEmri.DurumGecmisi[^1].YoneticiMudahalesi);
    }

    [Fact]
    public void OnayBekliyorGecisi_definedTransitionByManager_stillRequiresFinding()
    {
        var isEmri = Ilerle(Yeni(), IsEmriDurumu.Incelemede);

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.OnayBekliyor, Rol.Yonetici, Yonetici, Simdi));
    }

    [Fact]
    public void AiSonucuKaydet_suggested_requiresCategory()
    {
        var isEmri = Yeni();

        Assert.Throws<DomainKuraliException>(() => isEmri.AiSonucuKaydet(AiSonucDurumu.Onerildi, null));

        isEmri.AiSonucuKaydet(AiSonucDurumu.Onerildi, 4);

        Assert.Equal(AiSonucDurumu.Onerildi, isEmri.AiSonucDurumu);
        Assert.Equal(4, isEmri.AiOnerilenKategoriId);
    }

    [Theory]
    [InlineData(AiSonucDurumu.Kapali)]
    [InlineData(AiSonucDurumu.EminDegil)]
    [InlineData(AiSonucDurumu.Cagrilmadi)]
    public void AiSonucuKaydet_otherStates_rejectCategory(AiSonucDurumu durum)
    {
        var isEmri = Yeni();

        Assert.Throws<DomainKuraliException>(() => isEmri.AiSonucuKaydet(durum, 4));

        isEmri.AiSonucuKaydet(durum, null);
        Assert.Null(isEmri.AiOnerilenKategoriId);
    }

    [Fact]
    public void OnayliKategoriBelirle_savesApprovedCategory()
    {
        var isEmri = Yeni();

        isEmri.OnayliKategoriBelirle(7);

        Assert.Equal(7, isEmri.OnayliKategoriId);
    }

    // D4: bakiye sifirdan farkliysa Resepsiyon teslim edemez; Yonetici neden girerek devam edebilir.
    [Fact]
    public void DurumDegistir_toTeslimEdildiWithoutBalanceInfo_throws()
    {
        var isEmri = Ilerle(Yeni(), YolBaslangicaKadar(IsEmriDurumu.Hazir));

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon, Resepsiyonist, Simdi));
        Assert.Equal(IsEmriDurumu.Hazir, isEmri.Durum);
    }

    [Theory]
    [InlineData(250)]
    [InlineData(-50)]
    public void DurumDegistir_receptionistDeliveringWithOpenBalance_throws(double bakiye)
    {
        var isEmri = Ilerle(Yeni(), YolBaslangicaKadar(IsEmriDurumu.Hazir));

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon, Resepsiyonist, Simdi, bakiye: (decimal)bakiye));
        Assert.Equal(IsEmriDurumu.Hazir, isEmri.Durum);
    }

    [Fact]
    public void DurumDegistir_managerDeliveringWithOpenBalanceNeedsReason()
    {
        var isEmri = Ilerle(Yeni(), YolBaslangicaKadar(IsEmriDurumu.Hazir));

        Assert.Throws<DomainKuraliException>(() =>
            isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, Yonetici, Simdi, bakiye: 250m));
        Assert.Equal(IsEmriDurumu.Hazir, isEmri.Durum);
    }

    [Fact]
    public void DurumDegistir_managerDeliveringWithOpenBalanceAndReason_isMarkedAsIntervention()
    {
        var isEmri = Ilerle(Yeni(), YolBaslangicaKadar(IsEmriDurumu.Hazir));

        isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, Yonetici, Simdi, yoneticiNedeni: "Kalan tutar sonra tahsil edilecek", bakiye: 250m);

        Assert.Equal(IsEmriDurumu.TeslimEdildi, isEmri.Durum);
        var son = isEmri.DurumGecmisi[^1];
        Assert.True(son.YoneticiMudahalesi);
        Assert.Equal("Kalan tutar sonra tahsil edilecek", son.Neden);
    }

    [Fact]
    public void DurumDegistir_managerDeliveringWithZeroBalance_isNotAnIntervention()
    {
        var isEmri = Ilerle(Yeni(), YolBaslangicaKadar(IsEmriDurumu.Hazir));

        isEmri.DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, Yonetici, Simdi, bakiye: 0m);

        Assert.False(isEmri.DurumGecmisi[^1].YoneticiMudahalesi);
    }

    // Beklemede'den baslayip hedef duruma kadar tanimli gecisler.
    private static IsEmriDurumu[] YolBaslangicaKadar(IsEmriDurumu hedef) => hedef switch
    {
        IsEmriDurumu.Hazir => [IsEmriDurumu.Incelemede, IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Onarimda, IsEmriDurumu.Hazir],
        IsEmriDurumu.Onarilamadi => [IsEmriDurumu.Incelemede, IsEmriDurumu.Onarilamadi],
        IsEmriDurumu.Iptal => [IsEmriDurumu.Iptal],
        _ => throw new ArgumentOutOfRangeException(nameof(hedef)),
    };
}
