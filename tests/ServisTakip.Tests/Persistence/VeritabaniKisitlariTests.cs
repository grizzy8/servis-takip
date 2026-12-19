using Microsoft.EntityFrameworkCore;
using Npgsql;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Persistence;

/// <summary>docs/veri-modeli.md §3 ve §7 kısıtlarını gerçek PostgreSQL'de sınar.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class VeritabaniKisitlariTests(PostgresFixture db)
{
    private const string CheckIhlali = "23514";
    private const string BenzersizIhlali = "23505";
    private const string YabanciAnahtarIhlali = "23503";

    private static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static IsEmri YeniIsEmri(Tohum t, int cihazId, string? no = null, int? oncekiIsEmriId = null) =>
        IsEmri.Ac(
            no ?? $"T-{Guid.NewGuid():N}"[..20],
            cihazId, t.KullaniciId, "Şarj olmuyor",
            kilitHesapOnayi: true, veriKaybiOnayi: true,
            muayeneUcreti: 100m, muayeneUcretiAlinir: true, acilisTarihi: Simdi,
            oncekiIsEmriId: oncekiIsEmriId);

    private async Task<int> IsEmriKaydetAsync(IsEmri isEmri)
    {
        await using var baglam = db.YeniBaglam();
        baglam.IsEmirleri.Add(isEmri);
        await baglam.SaveChangesAsync();
        return isEmri.Id;
    }

    private static async Task<string?> HataKodu(Func<Task> islem)
    {
        try
        {
            await islem();
            return null;
        }
        catch (Exception hata)
        {
            for (var e = hata; e is not null; e = e.InnerException)
            {
                if (e is PostgresException pg)
                {
                    return pg.SqlState;
                }
            }

            throw;
        }
    }

    [Fact]
    public async Task IsEmri_withHistory_roundTripsWithUtcDatesAndRowVersion()
    {
        var t = await db.TohumOlusturAsync();
        var isEmri = YeniIsEmri(t, t.TelefonId);
        isEmri.TeknisyenAta(t.KullaniciId);
        isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Teknisyen, t.KullaniciId, Simdi.AddHours(1));
        var id = await IsEmriKaydetAsync(isEmri);

        await using var baglam = db.YeniBaglam();
        var yuklu = await baglam.IsEmirleri.Include(i => i.DurumGecmisi).SingleAsync(i => i.Id == id);

        Assert.Equal(IsEmriDurumu.Incelemede, yuklu.Durum);
        Assert.Equal(DateTimeKind.Utc, yuklu.AcilisTarihi.Kind);
        Assert.Equal(Simdi, yuklu.AcilisTarihi);
        Assert.Equal(2, yuklu.DurumGecmisi.Count);
        Assert.Contains(yuklu.DurumGecmisi, g => g.EskiDurum is null && g.YeniDurum == IsEmriDurumu.Beklemede);
        Assert.NotEqual(0u, yuklu.Surum);
    }

    [Fact]
    public async Task Cihaz_tablePerHierarchy_storesTypeAsTextAndLoadsDerivedTypes()
    {
        var t = await db.TohumOlusturAsync();

        await using var baglam = db.YeniBaglam();
        var tur = await baglam.Database
            .SqlQuery<string>($"SELECT \"Tur\" AS \"Value\" FROM \"Cihaz\" WHERE \"Id\" = {t.TelefonId}")
            .SingleAsync();

        Assert.Equal("Telefon", tur);
        Assert.IsType<Telefon>(await baglam.Cihazlar.SingleAsync(c => c.Id == t.TelefonId));
        Assert.IsType<Bilgisayar>(await baglam.Cihazlar.SingleAsync(c => c.Id == t.BilgisayarId));
    }

    [Fact]
    public async Task IsEmri_concurrentUpdate_isRejectedByRowVersion()
    {
        var t = await db.TohumOlusturAsync();
        var yeni = YeniIsEmri(t, t.TelefonId);
        yeni.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Yonetici, t.KullaniciId, Simdi.AddHours(1));
        var id = await IsEmriKaydetAsync(yeni);

        await using var a = db.YeniBaglam();
        await using var b = db.YeniBaglam();
        var birinci = await a.IsEmirleri.SingleAsync(i => i.Id == id);
        var ikinci = await b.IsEmirleri.SingleAsync(i => i.Id == id);

        birinci.ArizaTespitiGir("Birinci tespit", 100m);
        await a.SaveChangesAsync();

        ikinci.ArizaTespitiGir("İkinci tespit", 200m);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
    }

    [Fact]
    public async Task Check_deliveredWithoutResult_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var id = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"IsEmri\" SET \"Durum\" = 'TeslimEdildi' WHERE \"Id\" = {id}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Check_unknownStateText_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var id = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"IsEmri\" SET \"Durum\" = 'Uyduruk' WHERE \"Id\" = {id}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Check_suggestionWithoutCategory_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var id = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"IsEmri\" SET \"AiSonucDurumu\" = 'Onerildi' WHERE \"Id\" = {id}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Check_orderCannotBeItsOwnPrevious_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var id = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"IsEmri\" SET \"OncekiIsEmriId\" = \"Id\" WHERE \"Id\" = {id}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Check_negativeInspectionFee_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var id = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"IsEmri\" SET \"MuayeneUcreti\" = -1 WHERE \"Id\" = {id}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Check_phoneWithHardwareNote_isRejected()
    {
        var t = await db.TohumOlusturAsync();

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"Cihaz\" SET \"DonanimNotu\" = 'x' WHERE \"Id\" = {t.TelefonId}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Check_computerWithImei_isRejected()
    {
        var t = await db.TohumOlusturAsync();

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"UPDATE \"Cihaz\" SET \"Imei1\" = '123' WHERE \"Id\" = {t.BilgisayarId}"));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task Check_managerInterventionWithoutReason_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var id = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "IsEmriDurumGecmisi" ("IsEmriId", "EskiDurum", "YeniDurum", "KullaniciId", "Tarih", "YoneticiMudahalesi")
            VALUES ({id}, 'Beklemede', 'Incelemede', {t.KullaniciId}, {Simdi}, TRUE)
            """));

        Assert.Equal(CheckIhlali, kod);
    }

    [Fact]
    public async Task CompositeForeignKey_previousOrderOfAnotherDevice_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var baskaCihazdakiId = await IsEmriKaydetAsync(YeniIsEmri(t, t.BilgisayarId));

        var yeni = YeniIsEmri(t, t.TelefonId, oncekiIsEmriId: baskaCihazdakiId);
        await using var baglam = db.YeniBaglam();
        baglam.IsEmirleri.Add(yeni);

        Assert.Equal(YabanciAnahtarIhlali, await HataKodu(() => baglam.SaveChangesAsync()));
    }

    [Fact]
    public async Task CompositeForeignKey_previousOrderOfSameDevice_isAccepted()
    {
        var t = await db.TohumOlusturAsync();
        var oncekiId = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        var id = await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId, oncekiIsEmriId: oncekiId));

        await using var baglam = db.YeniBaglam();
        Assert.Equal(oncekiId, (await baglam.IsEmirleri.SingleAsync(i => i.Id == id)).OncekiIsEmriId);
    }

    [Fact]
    public async Task Unique_duplicateOrderNumber_isRejected()
    {
        var t = await db.TohumOlusturAsync();
        var no = $"D-{Guid.NewGuid():N}"[..20];
        await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId, no));

        var ikinci = YeniIsEmri(t, t.TelefonId, no);
        await using var baglam = db.YeniBaglam();
        baglam.IsEmirleri.Add(ikinci);

        Assert.Equal(BenzersizIhlali, await HataKodu(() => baglam.SaveChangesAsync()));
    }

    [Fact]
    public async Task Unique_duplicateUserName_isRejected()
    {
        var ad = $"d{Guid.NewGuid():N}"[..14];
        await using var baglam = db.YeniBaglam();
        baglam.Kullanicilar.Add(new Kullanici(ad, "h", "Bir", Rol.Resepsiyon));
        await baglam.SaveChangesAsync();

        await using var ikinci = db.YeniBaglam();
        ikinci.Kullanicilar.Add(new Kullanici(ad, "h", "İki", Rol.Resepsiyon));

        Assert.Equal(BenzersizIhlali, await HataKodu(() => ikinci.SaveChangesAsync()));
    }

    [Fact]
    public async Task ForeignKey_deletingDeviceWithOrders_isRestricted()
    {
        var t = await db.TohumOlusturAsync();
        await IsEmriKaydetAsync(YeniIsEmri(t, t.TelefonId));

        await using var baglam = db.YeniBaglam();
        var kod = await HataKodu(() => baglam.Database.ExecuteSqlAsync(
            $"DELETE FROM \"Cihaz\" WHERE \"Id\" = {t.TelefonId}"));

        Assert.Equal(YabanciAnahtarIhlali, kod);
    }

    [Fact]
    public async Task Sequence_orderNumberSequence_increasesMonotonically()
    {
        await using var baglam = db.YeniBaglam();

        var birinci = await baglam.Database
            .SqlQuery<long>($"SELECT nextval('\"IsEmriNoSirasi\"') AS \"Value\"").SingleAsync();
        var ikinci = await baglam.Database
            .SqlQuery<long>($"SELECT nextval('\"IsEmriNoSirasi\"') AS \"Value\"").SingleAsync();

        Assert.True(ikinci > birinci);
    }
}
