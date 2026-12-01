using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Tests.Persistence;

/// <summary>Dolu bir veritabanı yeni migration'a yükseltilir: mevcut kayıtlar korunur ve yeni eşzamanlılık belirteciyle güncellenebilir.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class MigrationYukseltmeTests(PostgresFixture db)
{
    private const string OncekiMigration = "20261201164002_KapanisKilidiMudahaleleri";

    [Fact]
    public async Task EsZamanlilikBelirtecleri_upgradeKeepsExistingRowsAndMakesThemUpdatable()
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync(migrateEt: false);
        await using var baglam = new ServisTakipDbContext(new DbContextOptionsBuilder<ServisTakipDbContext>().UseNpgsql(baglanti).Options);
        await baglam.GetService<IMigrator>().MigrateAsync(OncekiMigration);
        await baglam.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"Musteri\" (\"AdSoyad\", \"Telefon\", \"TelefonNorm\", \"AramaAdi\", \"Aktif\") VALUES ('Eski Müşteri', '0532 111 22 33', '5321112233', 'eski musteri', true)");

        await baglam.Database.MigrateAsync();

        await using var yeni = new ServisTakipDbContext(new DbContextOptionsBuilder<ServisTakipDbContext>().UseNpgsql(baglanti).Options);
        var musteri = await yeni.Musteriler.SingleAsync();
        Assert.Equal("Eski Müşteri", musteri.AdSoyad);
        Assert.NotEqual(0u, musteri.Surum);
        musteri.AdSoyadDegistir("Güncel Müşteri");
        await yeni.SaveChangesAsync();
        Assert.Equal("Güncel Müşteri", (await yeni.Musteriler.AsNoTracking().SingleAsync()).AdSoyad);
    }
}
