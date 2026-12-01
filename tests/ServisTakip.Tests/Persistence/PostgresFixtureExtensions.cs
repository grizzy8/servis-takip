using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Persistence;

/// <summary>Entegrasyon testlerinde ortak kullanılan hazır kayıt üreticileri.</summary>
internal static class PostgresFixtureExtensions
{
    public static readonly DateTime Simdi = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    public static async Task<IsEmri> IsEmriOlusturAsync(this PostgresFixture db, Tohum t)
    {
        var isEmri = IsEmri.Ac(
            $"T-{Guid.NewGuid():N}"[..20], t.TelefonId, t.KullaniciId, "Ekran kırık",
            kilitHesapOnayi: true, veriKaybiOnayi: true,
            muayeneUcreti: 100m, muayeneUcretiAlinir: true, acilisTarihi: Simdi);

        await using var baglam = db.YeniBaglam();
        baglam.IsEmirleri.Add(isEmri);
        await baglam.SaveChangesAsync();
        return isEmri;
    }

    public static async Task<Parca> ParcaOlusturAsync(this PostgresFixture db, decimal fiyat = 1500m, int garanti = 180)
    {
        var parca = new Parca($"Parça {Guid.NewGuid():N}"[..20], "Ekran", fiyat, kritikStokEsigi: 2, varsayilanGarantiGun: garanti);

        await using var baglam = db.YeniBaglam();
        baglam.Parcalar.Add(parca);
        await baglam.SaveChangesAsync();
        return parca;
    }
}
