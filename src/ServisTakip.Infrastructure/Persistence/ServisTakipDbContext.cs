using Microsoft.EntityFrameworkCore;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence;

public sealed class ServisTakipDbContext : DbContext
{
    /// <summary>İş emri numarası sırası; numara yıl öneki uygulamada eklenir (05 §3).</summary>
    public const string IsEmriNoSirasi = "IsEmriNoSirasi";

    public ServisTakipDbContext(DbContextOptions<ServisTakipDbContext> options)
        : base(options)
    {
    }

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();

    public DbSet<Musteri> Musteriler => Set<Musteri>();

    public DbSet<Cihaz> Cihazlar => Set<Cihaz>();

    public DbSet<ArizaKategorisi> ArizaKategorileri => Set<ArizaKategorisi>();

    public DbSet<IsEmri> IsEmirleri => Set<IsEmri>();

    public DbSet<IsEmriDurumGecmisi> IsEmriDurumGecmisleri => Set<IsEmriDurumGecmisi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>(IsEmriNoSirasi).StartsAt(1).IncrementsBy(1);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ServisTakipDbContext).Assembly);
    }
}
