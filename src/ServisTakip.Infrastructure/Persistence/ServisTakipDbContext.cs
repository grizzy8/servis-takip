using Microsoft.EntityFrameworkCore;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence;

public sealed class ServisTakipDbContext : DbContext
{
    /// <summary>İş emri numarası sırası; numara yıl öneki uygulamada eklenir (docs/veri-modeli.md §3).</summary>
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

    public DbSet<Parca> Parcalar => Set<Parca>();

    public DbSet<StokHareketi> StokHareketleri => Set<StokHareketi>();

    public DbSet<HizmetKalemi> HizmetKalemleri => Set<HizmetKalemi>();

    public DbSet<KullanilanParca> KullanilanParcalar => Set<KullanilanParca>();

    public DbSet<IsEmriHizmeti> IsEmriHizmetleri => Set<IsEmriHizmeti>();

    public DbSet<Odeme> Odemeler => Set<Odeme>();

    public DbSet<KategoriParcaEslemesi> KategoriParcaEslemeleri => Set<KategoriParcaEslemesi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>(IsEmriNoSirasi).StartsAt(1).IncrementsBy(1);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ServisTakipDbContext).Assembly);
    }
}
