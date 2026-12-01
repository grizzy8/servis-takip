using Microsoft.EntityFrameworkCore;
using Npgsql;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.Persistence.PostgresFixtureExtensions;

namespace ServisTakip.Tests.Persistence;

/// <summary>
/// 07-teknoloji-degerlendirmesi.md riski: bilesik FK (OncekiIsEmriId, CihazId) icinde CihazId ortak sutundur;
/// iliski degistirilirken EF CihazId'yi bozmamali.
/// </summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class OncekiIsEmriIliskisiTests(PostgresFixture db)
{
    private async Task<(IsEmri Onceki, IsEmri Yeni, Tohum Tohum)> IkiIsEmriAsync()
    {
        var t = await db.TohumOlusturAsync();
        var onceki = await db.IsEmriOlusturAsync(t);

        var yeni = IsEmri.Ac(
            $"T-{Guid.NewGuid():N}"[..20], t.TelefonId, t.KullaniciId, "Aynı arıza tekrar",
            kilitHesapOnayi: true, veriKaybiOnayi: true,
            muayeneUcreti: 0m, muayeneUcretiAlinir: false, acilisTarihi: Simdi.AddDays(10),
            oncekiIsEmriId: onceki.Id);
        await using var baglam = db.YeniBaglam();
        baglam.IsEmirleri.Add(yeni);
        await baglam.SaveChangesAsync();

        return (onceki, yeni, t);
    }

    [Fact]
    public async Task ClearingPreviousOrder_keepsDeviceAndOnlyNullsTheLink()
    {
        var (_, yeni, t) = await IkiIsEmriAsync();

        await using (var baglam = db.YeniBaglam())
        {
            var yuklu = await baglam.IsEmirleri.SingleAsync(i => i.Id == yeni.Id);
            baglam.Entry(yuklu).Property(i => i.OncekiIsEmriId).CurrentValue = null;
            await baglam.SaveChangesAsync();
        }

        await using var kontrol = db.YeniBaglam();
        var sonuc = await kontrol.IsEmirleri.SingleAsync(i => i.Id == yeni.Id);
        Assert.Null(sonuc.OncekiIsEmriId);
        Assert.Equal(t.TelefonId, sonuc.CihazId);
    }

    [Fact]
    public async Task RepointingToAnotherOrderOfTheSameDevice_isAcceptedAndKeepsDevice()
    {
        var (_, yeni, t) = await IkiIsEmriAsync();
        var baska = await db.IsEmriOlusturAsync(t);

        await using (var baglam = db.YeniBaglam())
        {
            var yuklu = await baglam.IsEmirleri.SingleAsync(i => i.Id == yeni.Id);
            baglam.Entry(yuklu).Property(i => i.OncekiIsEmriId).CurrentValue = baska.Id;
            await baglam.SaveChangesAsync();
        }

        await using var kontrol = db.YeniBaglam();
        var sonuc = await kontrol.IsEmirleri.SingleAsync(i => i.Id == yeni.Id);
        Assert.Equal(baska.Id, sonuc.OncekiIsEmriId);
        Assert.Equal(t.TelefonId, sonuc.CihazId);
    }

    [Fact]
    public async Task RepointingToAnOrderOfAnotherDevice_isRejectedByCompositeForeignKey()
    {
        var (_, yeni, t) = await IkiIsEmriAsync();
        var kendiCihazimizdaOlmayan = IsEmri.Ac(
            $"T-{Guid.NewGuid():N}"[..20], t.BilgisayarId, t.KullaniciId, "Başka cihaz",
            true, true, 0m, false, Simdi);
        await using (var hazirla = db.YeniBaglam())
        {
            hazirla.IsEmirleri.Add(kendiCihazimizdaOlmayan);
            await hazirla.SaveChangesAsync();
        }

        await using var baglam = db.YeniBaglam();
        var yuklu = await baglam.IsEmirleri.SingleAsync(i => i.Id == yeni.Id);
        baglam.Entry(yuklu).Property(i => i.OncekiIsEmriId).CurrentValue = kendiCihazimizdaOlmayan.Id;

        var hata = await Assert.ThrowsAsync<DbUpdateException>(() => baglam.SaveChangesAsync());
        Assert.Equal("23503", Assert.IsType<PostgresException>(hata.InnerException).SqlState);
    }
}
