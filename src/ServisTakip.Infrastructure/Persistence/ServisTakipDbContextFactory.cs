using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ServisTakip.Infrastructure.Persistence;

/// <summary>
/// Yalnızca <c>dotnet ef</c> komutları için. Bağlantı dizesi <c>SERVISTAKIP_DB</c> ortam değişkeninden okunur;
/// yoksa yalnızca migration üretmeye yeten, sahte bir değer kullanılır (veritabanına bağlanmaz, sır içermez).
/// </summary>
internal sealed class ServisTakipDbContextFactory : IDesignTimeDbContextFactory<ServisTakipDbContext>
{
    private const string BaglantiDegiskeni = "SERVISTAKIP_DB";
    private const string SahteBaglanti = "Host=localhost;Database=servis_takip_tasarim;Username=tasarim";

    public ServisTakipDbContext CreateDbContext(string[] args)
    {
        var baglanti = Environment.GetEnvironmentVariable(BaglantiDegiskeni);
        var secenekler = new DbContextOptionsBuilder<ServisTakipDbContext>()
            .UseNpgsql(string.IsNullOrWhiteSpace(baglanti) ? SahteBaglanti : baglanti)
            .Options;

        return new ServisTakipDbContext(secenekler);
    }
}
