using Microsoft.EntityFrameworkCore;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace ServisTakip.Tests.Persistence;

/// <summary>Gerçek PostgreSQL 16 container'ı başlatır ve migration'ları uygular (tüm sınıflar paylaşır).</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var baglam = YeniBaglam();
        await baglam.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();

    public string BaglantiDizesi => _container.GetConnectionString();

    public ServisTakipDbContext YeniBaglam() =>
        new(new DbContextOptionsBuilder<ServisTakipDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options);

    /// <summary>Her çağrıda benzersiz bir kullanıcı, müşteri, telefon ve bilgisayar kaydı açar.</summary>
    public async Task<Tohum> TohumOlusturAsync()
    {
        var ek = Guid.NewGuid().ToString("N")[..12];
        var kullanici = new Kullanici($"u{ek}", "hash", "Test Kullanıcı", Rol.Yonetici);
        var musteri = new Musteri("Test Müşteri", "0532 000 00 00");

        await using var baglam = YeniBaglam();
        baglam.AddRange(kullanici, musteri);
        await baglam.SaveChangesAsync();

        var telefon = new Telefon(musteri.Id, "Apple", "iPhone 13", imei1: "352099001761481");
        var bilgisayar = new Bilgisayar(musteri.Id, "Lenovo", "T14", donanimNotu: "16 GB RAM");
        baglam.AddRange(telefon, bilgisayar);
        await baglam.SaveChangesAsync();

        return new Tohum(kullanici.Id, musteri.Id, telefon.Id, bilgisayar.Id);
    }
}

public sealed record Tohum(int KullaniciId, int MusteriId, int TelefonId, int BilgisayarId);

[CollectionDefinition(Ad)]
public sealed class PostgresKoleksiyonu : ICollectionFixture<PostgresFixture>
{
    public const string Ad = "postgres";
}
