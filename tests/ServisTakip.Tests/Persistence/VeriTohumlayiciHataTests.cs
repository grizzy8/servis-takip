using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Kimlik;
using ServisTakip.Infrastructure.Persistence;
using ServisTakip.Infrastructure.Tohum;

namespace ServisTakip.Tests.Persistence;

/// <summary>Seed hata yollari: ilk yonetici olusmazsa sessiz gecilmez (Error + gorunur sonuc); es zamanli ikinci ornek hata sayilmaz.</summary>
[Collection(PostgresKoleksiyonu.Ad)]
public class VeriTohumlayiciHataTests(PostgresFixture db)
{
    private static readonly TohumSecenekleri Gecerli = new("yonetici", "UzunBirParola1");

    private sealed class YakalayanGunluk : ILogger<VeriTohumlayici>
    {
        public List<(LogLevel Duzey, string Mesaj)> Kayitlar { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Kayitlar.Add((logLevel, formatter(state, exception)));
    }

    /// <summary>İlk Kullanici eklemesinden hemen önce davranışı değiştirir: rakip örnek gibi araya girer ya da hata fırlatır.</summary>
    private sealed class KullaniciEklemeMudahalesi(Func<Task> mudahale) : SaveChangesInterceptor
    {
        private bool _tetiklendi;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
        {
            var kullaniciEkleniyor = eventData.Context!.ChangeTracker.Entries<Kullanici>().Any(e => e.State == EntityState.Added);
            if (kullaniciEkleniyor && !_tetiklendi)
            {
                _tetiklendi = true;
                await mudahale();
            }

            return result;
        }
    }

    private async Task<(string Baglanti, IDbContextFactory<ServisTakipDbContext> Fabrika, YakalayanGunluk Gunluk, VeriTohumlayici Tohumlayici)>
        KurAsync(Func<string, Func<Task>>? mudahaleUretici = null)
    {
        var baglanti = await db.YeniVeritabaniOlusturAsync();
        var seceneklerEkle = new ServiceCollection().AddDbContextFactory<ServisTakipDbContext>(o =>
        {
            o.UseNpgsql(baglanti);
            if (mudahaleUretici is not null)
            {
                o.AddInterceptors(new KullaniciEklemeMudahalesi(mudahaleUretici(baglanti)));
            }
        });
        var fabrika = seceneklerEkle.BuildServiceProvider().GetRequiredService<IDbContextFactory<ServisTakipDbContext>>();
        var gunluk = new YakalayanGunluk();
        var tohumlayici = new VeriTohumlayici(fabrika, new BCryptParolaOzetleyici(maliyet: 4), gunluk);
        return (baglanti, fabrika, gunluk, tohumlayici);
    }

    [Fact]
    public async Task Tohumla_invalidManagerUserName_logsErrorAndReportsFailure()
    {
        var (_, fabrika, gunluk, tohumlayici) = await KurAsync();

        var sonuc = await tohumlayici.TohumlaAsync(new TohumSecenekleri("ışık yönetici", "UzunBirParola1"));

        Assert.Equal(TohumSonucu.IlkYoneticiOlusturulamadi, sonuc);
        Assert.Contains(gunluk.Kayitlar, k => k.Duzey == LogLevel.Error);
        await using var baglam = fabrika.CreateDbContext();
        Assert.False(await baglam.Kullanicilar.AnyAsync());
    }

    [Fact]
    public async Task Tohumla_missingConfig_reportsMissingConfigurationAsWarning()
    {
        var (_, _, gunluk, tohumlayici) = await KurAsync();

        var sonuc = await tohumlayici.TohumlaAsync(new TohumSecenekleri(null, null));

        Assert.Equal(TohumSonucu.YoneticiYapilandirmasiEksik, sonuc);
        Assert.Contains(gunluk.Kayitlar, k => k.Duzey == LogLevel.Warning);
    }

    [Fact]
    public async Task Tohumla_validConfig_reportsDone_andSecondRunStillDone()
    {
        var (_, _, _, tohumlayici) = await KurAsync();

        Assert.Equal(TohumSonucu.Tamam, await tohumlayici.TohumlaAsync(Gecerli));
        Assert.Equal(TohumSonucu.Tamam, await tohumlayici.TohumlaAsync(Gecerli));
    }

    [Fact]
    public async Task Tohumla_anotherInstanceInsertsTheManagerFirst_isNotAnErrorAndLeavesOneManager()
    {
        var (_, fabrika, gunluk, tohumlayici) = await KurAsync(baglanti => async () =>
        {
            // Rakip örnek: aynı kullanıcı adıyla, bizim kaydımızdan hemen önce commit eder.
            await using var rakip = new ServisTakipDbContext(new DbContextOptionsBuilder<ServisTakipDbContext>().UseNpgsql(baglanti).Options);
            rakip.Kullanicilar.Add(new Kullanici("yonetici", "baska-ornegin-ozeti", "Yönetici", Rol.Yonetici));
            await rakip.SaveChangesAsync();
        });

        var sonuc = await tohumlayici.TohumlaAsync(Gecerli);

        Assert.Equal(TohumSonucu.Tamam, sonuc);
        Assert.DoesNotContain(gunluk.Kayitlar, k => k.Duzey >= LogLevel.Error);
        await using var baglam = fabrika.CreateDbContext();
        Assert.Equal(1, await baglam.Kullanicilar.CountAsync());
    }

    [Fact]
    public async Task Tohumla_otherDatabaseUpdateFailure_logsErrorAndReportsFailureWithoutThrowing()
    {
        var (_, _, gunluk, tohumlayici) = await KurAsync(_ => () => throw new DbUpdateException("yazma başarısız"));

        var sonuc = await tohumlayici.TohumlaAsync(Gecerli);

        Assert.Equal(TohumSonucu.IlkYoneticiOlusturulamadi, sonuc);
        Assert.Contains(gunluk.Kayitlar, k => k.Duzey == LogLevel.Error);
    }
}
