using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Hatalar;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Depolar;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Yonetim;

namespace ServisTakip.Tests.Persistence;

/// <summary>
/// Genel depo güncellemesi bayat bir kaydı (başkası aradan değiştirdi) yazmaya çalışırsa, kullanıcıya anlaşılır çakışma
/// hatası dönmeli ve araya giren değişiklik ezilmemeli.
/// </summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class EfRepositoryCakismaTests(PostgresFixture db)
{
    private IDbContextFactory<ServisTakipDbContext> Fabrika() =>
        new ServiceCollection().AddDbContextFactory<ServisTakipDbContext>(o => o.UseNpgsql(db.BaglantiDizesi))
            .BuildServiceProvider().GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();

    [Fact]
    public async Task UpdateAsync_staleParts_throwsConflictExceptionAndKeepsTheOtherChange()
    {
        var fabrika = Fabrika();
        var t = await db.TohumOlusturAsync();
        var depo = new EfParcaDeposu(fabrika);
        var parca = await depo.AddAsync(new Parca("Cakisma", "Ekran", 10m, 1, 30));
        var bayat = await depo.GetByIdAsync(parca.Id);
        await depo.StokIslemiAsync(parca.Id, p => p.StokGirisiYap(7, t.KullaniciId, DateTime.UtcNow));
        bayat!.KartBilgisiGuncelle("Yeni ad", "Ekran", null, 11m, 1, 30);

        var hata = await Assert.ThrowsAsync<EszamanliCakismaException>(() => depo.UpdateAsync(bayat));

        Assert.IsType<DbUpdateConcurrencyException>(hata.InnerException);
        Assert.Contains("başka bir kullanıcı", HataCevirici.Cevir(hata).KullaniciMesaji);
        await using var kontrol = db.YeniBaglam();
        var son = await kontrol.Parcalar.SingleAsync(p => p.Id == parca.Id);
        Assert.Equal((7, "Cakisma"), (son.StokMiktari, son.Ad));
    }

    [Fact]
    public async Task UpdateAsync_freshEntitySequentialEdits_keepWorking()
    {
        var depo = new EfParcaDeposu(Fabrika());
        var parca = await depo.AddAsync(new Parca("Ardisik", "Ekran", 10m, 1, 30));

        parca.KartBilgisiGuncelle("Birinci", "Ekran", null, 11m, 1, 30);
        await depo.UpdateAsync(parca);
        parca.KartBilgisiGuncelle("Ikinci", "Ekran", null, 12m, 1, 30);
        await depo.UpdateAsync(parca);

        await using var kontrol = db.YeniBaglam();
        Assert.Equal("Ikinci", (await kontrol.Parcalar.SingleAsync(p => p.Id == parca.Id)).Ad);
    }

    // --- Eşzamanlılık belirteci olmayan varlıklar (kayıp güncelleme) ---

    [Fact]
    public async Task UpdateAsync_staleCustomer_isRejectedAndTheOtherEditSurvives()
    {
        var depo = new EfRepository<Musteri>(Fabrika());
        var kayit = await depo.AddAsync(new Musteri("Ilk Ad", "0532 111 22 33"));
        var a = await depo.GetByIdAsync(kayit.Id);
        var b = await depo.GetByIdAsync(kayit.Id);
        a!.AdSoyadDegistir("Ahmet Yeni");
        await depo.UpdateAsync(a);
        b!.TelefonDegistir("0532 999 88 77");

        await Assert.ThrowsAsync<EszamanliCakismaException>(() => depo.UpdateAsync(b));

        await using var kontrol = db.YeniBaglam();
        var son = await kontrol.Musteriler.SingleAsync(m => m.Id == kayit.Id);
        Assert.Equal(("Ahmet Yeni", "0532 111 22 33"), (son.AdSoyad, son.Telefon));
    }

    [Fact]
    public async Task UpdateAsync_staleDevice_isRejectedAndTheOtherEditSurvives()
    {
        var t = await db.TohumOlusturAsync();
        var depo = new EfRepository<Cihaz>(Fabrika());
        var a = (Telefon)(await depo.GetByIdAsync(t.TelefonId))!;
        var b = (Telefon)(await depo.GetByIdAsync(t.TelefonId))!;
        a.ImeiGuncelle("352099001761400", null);
        await depo.UpdateAsync(a);
        b.BilgiGuncelle("Apple", "iPhone 14", null);

        await Assert.ThrowsAsync<EszamanliCakismaException>(() => depo.UpdateAsync(b));

        await using var kontrol = db.YeniBaglam();
        Assert.Equal("352099001761400", ((Telefon)await kontrol.Cihazlar.SingleAsync(c => c.Id == t.TelefonId)).Imei1);
    }

    [Fact]
    public async Task UpdateAsync_staleCatalogService_isRejected()
    {
        var depo = new EfRepository<HizmetKalemi>(Fabrika());
        var kayit = await depo.AddAsync(new HizmetKalemi("Eski İsim", 100m, 0));
        var a = await depo.GetByIdAsync(kayit.Id);
        var b = await depo.GetByIdAsync(kayit.Id);
        a!.Guncelle("Yeni İsim", 100m, 0);
        await depo.UpdateAsync(a);
        b!.Guncelle("Eski İsim", 250m, 0);

        await Assert.ThrowsAsync<EszamanliCakismaException>(() => depo.UpdateAsync(b));

        await using var kontrol = db.YeniBaglam();
        var son = await kontrol.HizmetKalemleri.SingleAsync(h => h.Id == kayit.Id);
        Assert.Equal(("Yeni İsim", 100m), (son.Ad, son.VarsayilanUcret));
    }

    [Fact]
    public async Task UpdateAsync_staleUser_isRejectedSoRoleAndDeactivationDoNotOverwriteEachOther()
    {
        var depo = new EfRepository<Kullanici>(Fabrika());
        var kayit = await depo.AddAsync(new Kullanici($"k{Guid.NewGuid():N}"[..14], "hash", "Ad Soyad", Rol.Resepsiyon));
        var a = await depo.GetByIdAsync(kayit.Id);
        var b = await depo.GetByIdAsync(kayit.Id);
        a!.RolDegistir(Rol.Teknisyen);
        await depo.UpdateAsync(a);
        b!.Pasiflestir();

        await Assert.ThrowsAsync<EszamanliCakismaException>(() => depo.UpdateAsync(b));

        await using var kontrol = db.YeniBaglam();
        var son = await kontrol.Kullanicilar.SingleAsync(k => k.Id == kayit.Id);
        Assert.Equal((Rol.Teknisyen, true), (son.Rol, son.Aktif));
    }

    [Fact]
    public async Task UpdateAsync_sequentialEditsOfTheSameInstance_workForEveryVersionedEntity()
    {
        var fabrika = Fabrika();
        var musteri = await new EfRepository<Musteri>(fabrika).AddAsync(new Musteri("Ardışık", "0532 111 22 33"));
        var depo = new EfRepository<Musteri>(fabrika);

        musteri.AdSoyadDegistir("Birinci");
        await depo.UpdateAsync(musteri);
        musteri.AdSoyadDegistir("İkinci");
        await depo.UpdateAsync(musteri);

        await using var kontrol = db.YeniBaglam();
        Assert.Equal("İkinci", (await kontrol.Musteriler.SingleAsync(m => m.Id == musteri.Id)).AdSoyad);
    }
}
