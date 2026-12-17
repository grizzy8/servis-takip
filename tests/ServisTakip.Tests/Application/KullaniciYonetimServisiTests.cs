using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application;

public class KullaniciYonetimServisiTests
{
    private sealed class Ortam
    {
        public SahteKullaniciYonetimDeposu Depo { get; } = new();
        public SahteAcikIsEmriSorgusu Acik { get; } = new();
        public KullaniciYonetimServisi Servis { get; }
        public ServisTakip.Domain.Varliklar.Kullanici Yonetici { get; }
        public Oturum YoneticiOturumu { get; }

        public Ortam()
        {
            Yonetici = Depo.Tohumla("admin", Rol.Yonetici);
            YoneticiOturumu = new Oturum(Yonetici.Id, "admin", "Admin", Rol.Yonetici);
            Servis = new KullaniciYonetimServisi(Depo, Acik, new SahteOzetleyici());
        }
    }

    [Theory]
    [InlineData(Rol.Resepsiyon)]
    [InlineData(Rol.Teknisyen)]
    public async Task EveryOperation_nonManager_isRefused(Rol rol)
    {
        var o = new Ortam();
        var hedef = o.Depo.Tohumla("ali", Rol.Teknisyen);
        var yapan = new Oturum(99, "x", "X", rol);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.EkleAsync("yeni", "uzunparola1", "Yeni", Rol.Resepsiyon, yapan));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.RolDegistirAsync(hedef.Id, Rol.Resepsiyon, yapan));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.PasiflestirAsync(hedef.Id, yapan));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.AktiflestirAsync(hedef.Id, yapan));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParolaSifirlaAsync(hedef.Id, "uzunparola1", yapan));
        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ListeleAsync(yapan));
    }

    [Fact]
    public async Task Ekle_storesHashedPasswordAndActiveUser()
    {
        var o = new Ortam();

        var k = await o.Servis.EkleAsync("Yeni.Kisi", "uzunparola1", "Yeni Kişi", Rol.Teknisyen, o.YoneticiOturumu);

        Assert.Equal("yeni.kisi", k.KullaniciAdi);
        Assert.Equal("H:uzunparola1", k.ParolaHash);
        Assert.True(k.Aktif);
        Assert.Equal(Rol.Teknisyen, k.Rol);
    }

    [Fact]
    public async Task Ekle_duplicateNameShortPasswordOrBadName_areRejected()
    {
        var o = new Ortam();

        var yinelenen = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.EkleAsync("ADMIN", "uzunparola1", "Başka", Rol.Resepsiyon, o.YoneticiOturumu));
        var kisa = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.EkleAsync("yeni", "kisa", "Yeni", Rol.Resepsiyon, o.YoneticiOturumu));
        await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.EkleAsync("ışık", "uzunparola1", "Yeni", Rol.Resepsiyon, o.YoneticiOturumu));

        Assert.Contains("kullanılıyor", yinelenen.Message);
        Assert.Contains("en az 8", kisa.Message);
        Assert.Single(await o.Depo.ListAsync());
    }

    [Fact]
    public async Task RolDegistir_teknisyenWithOpenOrders_cannotLeaveTechnicianRole()
    {
        var o = new Ortam();
        var tek = o.Depo.Tohumla("tek", Rol.Teknisyen);
        o.Acik.Teknisyen[tek.Id] = 2;

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.RolDegistirAsync(tek.Id, Rol.Resepsiyon, o.YoneticiOturumu));

        Assert.Contains("2 açık iş emri", hata.Message);
        Assert.Equal(Rol.Teknisyen, tek.Rol);
        Assert.Equal(0, o.Depo.GuncellemeSayisi);
    }

    [Fact]
    public async Task RolDegistir_withoutOpenOrders_orSameRole_works()
    {
        var o = new Ortam();
        var tek = o.Depo.Tohumla("tek", Rol.Teknisyen);

        await o.Servis.RolDegistirAsync(tek.Id, Rol.Resepsiyon, o.YoneticiOturumu);

        Assert.Equal(Rol.Resepsiyon, tek.Rol);
    }

    [Fact]
    public async Task RolDegistir_lastActiveManager_cannotBeDemoted_butWithAnotherManagerCan()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() =>
            o.Servis.RolDegistirAsync(o.Yonetici.Id, Rol.Resepsiyon, o.YoneticiOturumu));
        Assert.Contains("son aktif Yönetici", hata.Message);

        o.Depo.Tohumla("admin2", Rol.Yonetici);
        await o.Servis.RolDegistirAsync(o.Yonetici.Id, Rol.Resepsiyon, o.YoneticiOturumu);
        Assert.Equal(Rol.Resepsiyon, o.Yonetici.Rol);
    }

    [Fact]
    public async Task Pasiflestir_technicianWithOpenOrders_isBlocked_otherwiseWorks()
    {
        var o = new Ortam();
        var tek = o.Depo.Tohumla("tek", Rol.Teknisyen);
        o.Acik.Teknisyen[tek.Id] = 1;

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.PasiflestirAsync(tek.Id, o.YoneticiOturumu));
        Assert.Contains("1 açık iş emri", hata.Message);
        Assert.True(tek.Aktif);

        o.Acik.Teknisyen[tek.Id] = 0;
        await o.Servis.PasiflestirAsync(tek.Id, o.YoneticiOturumu);
        Assert.False(tek.Aktif);
    }

    [Fact]
    public async Task Pasiflestir_nonTechnicianIgnoresOpenOrderCount_selfAndLastManagerAreBlocked()
    {
        var o = new Ortam();
        var resp = o.Depo.Tohumla("resp", Rol.Resepsiyon);
        o.Acik.Teknisyen[resp.Id] = 5; // anlamsiz: yalniz Teknisyen icin sayilir

        await o.Servis.PasiflestirAsync(resp.Id, o.YoneticiOturumu);
        Assert.False(resp.Aktif);

        var kendi = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.PasiflestirAsync(o.Yonetici.Id, o.YoneticiOturumu));
        Assert.Contains("kendi", kendi.Message);

        var ikinci = o.Depo.Tohumla("admin2", Rol.Yonetici);
        var ikinciOturum = new Oturum(ikinci.Id, "admin2", "A2", Rol.Yonetici);
        await o.Servis.PasiflestirAsync(o.Yonetici.Id, ikinciOturum);
        var son = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.PasiflestirAsync(ikinci.Id, new Oturum(77, "x", "x", Rol.Yonetici)));
        Assert.Contains("son aktif Yönetici", son.Message);
    }

    [Fact]
    public async Task Aktiflestir_reactivatesUser()
    {
        var o = new Ortam();
        var pasif = o.Depo.Tohumla("eski", Rol.Resepsiyon, aktif: false);

        await o.Servis.AktiflestirAsync(pasif.Id, o.YoneticiOturumu);

        Assert.True(pasif.Aktif);
    }

    [Fact]
    public async Task ParolaSifirla_validatesLengthAndStoresNewHash()
    {
        var o = new Ortam();
        var k = o.Depo.Tohumla("ali", Rol.Resepsiyon);

        await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.ParolaSifirlaAsync(k.Id, "kisa", o.YoneticiOturumu));
        Assert.Equal("H:x", k.ParolaHash);

        await o.Servis.ParolaSifirlaAsync(k.Id, "yeniparola99", o.YoneticiOturumu);
        Assert.Equal("H:yeniparola99", k.ParolaHash);
    }

    [Fact]
    public async Task UnknownUser_throwsRuleError()
    {
        var o = new Ortam();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => o.Servis.PasiflestirAsync(404, o.YoneticiOturumu));

        Assert.Contains("bulunamadı", hata.Message);
    }

    [Theory]
    [InlineData(Rol.Resepsiyon)]
    [InlineData(Rol.Yonetici)]
    public async Task AktifTeknisyenler_receptionOrManager_getsOnlyActiveTechnicians(Rol rol)
    {
        var o = new Ortam();
        var ali = o.Depo.Tohumla("ali", Rol.Teknisyen);
        o.Depo.Tohumla("pasif.tek", Rol.Teknisyen, aktif: false);
        o.Depo.Tohumla("resp", Rol.Resepsiyon);

        var liste = await o.Servis.AktifTeknisyenlerAsync(new Oturum(50, "x", "X", rol));

        Assert.Equal([ali.Id], liste.Select(k => k.Id));
    }

    [Fact]
    public async Task AktifTeknisyenler_technician_isRefused()
    {
        var o = new Ortam();

        await Assert.ThrowsAsync<DomainKuraliException>(
            () => o.Servis.AktifTeknisyenlerAsync(new Oturum(7, "tek", "T", Rol.Teknisyen)));
    }
}
