using Microsoft.EntityFrameworkCore;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.Persistence.PostgresFixtureExtensions;

namespace ServisTakip.Tests.Persistence;

/// <summary>B2: yonetici override'i gercek veritabanina denetim kaydiyla birlikte yazilir.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class KapanisKilidiVeritabaniTests(PostgresFixture db)
{
    [Fact]
    public async Task ManagerOverrideOnCancelledOrder_persistsPartLineAndAuditRecord()
    {
        var t = await db.TohumOlusturAsync();
        var kayitli = await db.IsEmriOlusturAsync(t);
        var parca = await db.ParcaOlusturAsync();
        var zaman = Simdi.AddHours(3);

        await using (var iptal = db.YeniBaglam())
        {
            var isEmri = await iptal.IsEmirleri.SingleAsync(i => i.Id == kayitli.Id);
            isEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Resepsiyon, t.KullaniciId, zaman);
            await iptal.SaveChangesAsync();
        }

        await using (var override_ = db.YeniBaglam())
        {
            var isEmri = await override_.IsEmirleri.SingleAsync(i => i.Id == kayitli.Id);
            var yapan = new IslemYapan(Rol.Yonetici, t.KullaniciId, zaman, "Müşteri parçayı istedi");

            override_.KullanilanParcalar.Add(KullanilanParca.Ekle(isEmri, parca, 1, zaman, yapan));
            await override_.SaveChangesAsync();
        }

        await using var kontrol = db.YeniBaglam();
        var yuklu = await kontrol.IsEmirleri.Include(i => i.KilitMudahaleleri).SingleAsync(i => i.Id == kayitli.Id);
        var kayit = Assert.Single(yuklu.KilitMudahaleleri);
        Assert.Equal("Parça eklendi", kayit.Islem);
        Assert.Equal("Müşteri parçayı istedi", kayit.Neden);
        Assert.Equal(t.KullaniciId, kayit.KullaniciId);
        Assert.Equal(zaman, kayit.Tarih);
        Assert.Equal(DateTimeKind.Utc, kayit.Tarih.Kind);
        Assert.Single(await kontrol.KullanilanParcalar.Where(k => k.IsEmriId == kayitli.Id).ToListAsync());
    }

    [Fact]
    public async Task ReceptionistOnCancelledOrder_isRejectedAndNothingIsStored()
    {
        var t = await db.TohumOlusturAsync();
        var kayitli = await db.IsEmriOlusturAsync(t);
        var parca = await db.ParcaOlusturAsync();

        await using (var iptal = db.YeniBaglam())
        {
            var isEmri = await iptal.IsEmirleri.SingleAsync(i => i.Id == kayitli.Id);
            isEmri.DurumDegistir(IsEmriDurumu.Iptal, Rol.Resepsiyon, t.KullaniciId, Simdi);
            await iptal.SaveChangesAsync();
        }

        await using var baglam = db.YeniBaglam();
        var yuklu = await baglam.IsEmirleri.SingleAsync(i => i.Id == kayitli.Id);

        Assert.Throws<DomainKuraliException>(() =>
            KullanilanParca.Ekle(yuklu, parca, 1, Simdi, new IslemYapan(Rol.Resepsiyon, t.KullaniciId, Simdi, "Neden")));

        Assert.Empty(await baglam.KullanilanParcalar.Where(k => k.IsEmriId == kayitli.Id).ToListAsync());
        Assert.Empty(yuklu.KilitMudahaleleri);
    }
}
