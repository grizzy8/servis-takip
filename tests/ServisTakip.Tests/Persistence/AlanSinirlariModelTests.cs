using Microsoft.EntityFrameworkCore;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Tests.Persistence;

/// <summary>
/// EF modelindeki her metin alanının sınırı, domain doğrulamasının kullandığı <see cref="AlanSinirlari"/> ile aynı olmalı;
/// aksi hâlde aşım yine DbUpdateException olarak patlar. Yeni bir metin alanı eklenir ama listeye girilmezse test kırılır.
/// Veritabanı bağlantısı gerekmez (model kurulur, bağlanılmaz).
/// </summary>
public class AlanSinirlariModelTests
{
    private static readonly Dictionary<(Type Varlik, string Alan), int> Beklenen = new()
    {
        [(typeof(ArizaKategorisi), nameof(ArizaKategorisi.Ad))] = AlanSinirlari.KategoriAdi,
        [(typeof(Cihaz), nameof(Cihaz.Marka))] = AlanSinirlari.Marka,
        [(typeof(Cihaz), nameof(Cihaz.Model))] = AlanSinirlari.Model,
        [(typeof(Cihaz), nameof(Cihaz.SeriNo))] = AlanSinirlari.SeriNo,
        [(typeof(Telefon), nameof(Telefon.Imei1))] = AlanSinirlari.Imei,
        [(typeof(Telefon), nameof(Telefon.Imei2))] = AlanSinirlari.Imei,
        [(typeof(Bilgisayar), nameof(Bilgisayar.DonanimNotu))] = AlanSinirlari.DonanimNotu,
        [(typeof(HizmetKalemi), nameof(HizmetKalemi.Ad))] = AlanSinirlari.HizmetAdi,
        [(typeof(IsEmri), nameof(IsEmri.IsEmriNo))] = AlanSinirlari.IsEmriNo,
        [(typeof(IsEmri), nameof(IsEmri.ArizaSikayeti))] = AlanSinirlari.ArizaSikayeti,
        [(typeof(IsEmri), nameof(IsEmri.Aksesuarlar))] = AlanSinirlari.Aksesuarlar,
        [(typeof(IsEmri), nameof(IsEmri.OnDurum))] = AlanSinirlari.OnDurum,
        [(typeof(IsEmri), nameof(IsEmri.ArizaTespiti))] = AlanSinirlari.ArizaTespiti,
        [(typeof(IsEmriDurumGecmisi), nameof(IsEmriDurumGecmisi.Neden))] = AlanSinirlari.DurumNedeni,
        [(typeof(KapanisKilidiMudahalesi), nameof(KapanisKilidiMudahalesi.Islem))] = AlanSinirlari.KilitIslemi,
        [(typeof(KapanisKilidiMudahalesi), nameof(KapanisKilidiMudahalesi.Neden))] = AlanSinirlari.KilitNedeni,
        [(typeof(KategoriParcaEslemesi), nameof(KategoriParcaEslemesi.ParcaTuru))] = AlanSinirlari.ParcaTuru,
        [(typeof(Kullanici), nameof(Kullanici.KullaniciAdi))] = AlanSinirlari.KullaniciAdi,
        [(typeof(Kullanici), nameof(Kullanici.ParolaHash))] = AlanSinirlari.ParolaOzeti,
        [(typeof(Kullanici), nameof(Kullanici.AdSoyad))] = AlanSinirlari.AdSoyad,
        [(typeof(Musteri), nameof(Musteri.AdSoyad))] = AlanSinirlari.AdSoyad,
        [(typeof(Musteri), nameof(Musteri.AramaAdi))] = AlanSinirlari.AdSoyad,
        [(typeof(Musteri), nameof(Musteri.Telefon))] = AlanSinirlari.Telefon,
        [(typeof(Musteri), nameof(Musteri.TelefonNorm))] = AlanSinirlari.Telefon,
        [(typeof(Musteri), nameof(Musteri.Eposta))] = AlanSinirlari.Eposta,
        [(typeof(Musteri), nameof(Musteri.Not))] = AlanSinirlari.MusteriNotu,
        [(typeof(Odeme), nameof(Odeme.Not))] = AlanSinirlari.OdemeNotu,
        [(typeof(Parca), nameof(Parca.Ad))] = AlanSinirlari.ParcaAdi,
        [(typeof(Parca), nameof(Parca.ParcaTuru))] = AlanSinirlari.ParcaTuru,
        [(typeof(Parca), nameof(Parca.UyumluModelNotu))] = AlanSinirlari.UyumluModelNotu,
        [(typeof(StokHareketi), nameof(StokHareketi.Not))] = AlanSinirlari.StokNotu,
    };

    private static IEnumerable<(Type Varlik, string Alan, int? EnCok)> SerbestMetinAlanlari()
    {
        using var baglam = new ServisTakipDbContext(
            new DbContextOptionsBuilder<ServisTakipDbContext>().UseNpgsql("Host=localhost;Database=model-only").Options);

        foreach (var tip in baglam.Model.GetEntityTypes())
        {
            foreach (var alan in tip.GetDeclaredProperties().Where(p => p.ClrType == typeof(string) && p.GetValueConverter() is null))
            {
                yield return (tip.ClrType, alan.Name, alan.GetMaxLength());
            }
        }
    }

    [Fact]
    public void EveryFreeTextColumn_hasAMatchingDomainLimit()
    {
        var alanlar = SerbestMetinAlanlari().ToList();

        foreach (var (varlik, alan, enCok) in alanlar)
        {
            Assert.True(Beklenen.ContainsKey((varlik, alan)), $"{varlik.Name}.{alan} için AlanSinirlari tanımı ve domain doğrulaması eksik.");
            Assert.Equal(Beklenen[(varlik, alan)], enCok);
        }

        Assert.Equal(Beklenen.Count, alanlar.Count);
    }
}
