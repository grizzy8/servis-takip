using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.Tohum;

/// <summary>Başlangıç verisi: arıza kategorileri, kategori-parça eşlemeleri ve (tablo boşsa) ilk yönetici. Tekrar çalıştırılabilir.</summary>
public sealed class VeriTohumlayici(
    IDbContextFactory<ServisTakipDbContext> fabrika,
    IParolaOzetleyici ozetleyici,
    ILogger<VeriTohumlayici> gunluk)
{
    // (kategori, tahmini süre saat, olası parça türleri)
    private static readonly (string Ad, int Saat, string[] ParcaTurleri)[] Kategoriler =
    [
        ("Ekran", 2, ["Ekran"]),
        ("Batarya", 1, ["Batarya"]),
        ("Şarj soketi", 2, ["Şarj soketi"]),
        ("Sıvı teması", 24, ["Anakart"]),
        ("Yazılım", 2, []),
        ("Anakart", 48, ["Anakart"]),
    ];

    public async Task TohumlaAsync(TohumSecenekleri secenekler, CancellationToken ct = default)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        await KategorileriTohumlaAsync(baglam, ct);
        await YoneticiyiTohumlaAsync(baglam, secenekler, ct);
    }

    private static async Task KategorileriTohumlaAsync(ServisTakipDbContext baglam, CancellationToken ct)
    {
        var mevcut = await baglam.ArizaKategorileri.ToDictionaryAsync(k => k.Ad, ct);
        foreach (var (ad, saat, _) in Kategoriler.Where(k => !mevcut.ContainsKey(k.Ad)))
        {
            baglam.ArizaKategorileri.Add(new ArizaKategorisi(ad, saat));
        }
        await baglam.SaveChangesAsync(ct);

        var kategoriler = await baglam.ArizaKategorileri.ToDictionaryAsync(k => k.Ad, k => k.Id, ct);
        var eslemeler = (await baglam.KategoriParcaEslemeleri
            .Select(e => new { e.ArizaKategorisiId, e.ParcaTuru }).ToListAsync(ct))
            .Select(e => (e.ArizaKategorisiId, e.ParcaTuru)).ToHashSet();

        foreach (var (ad, _, turler) in Kategoriler)
        {
            foreach (var tur in turler.Where(t => !eslemeler.Contains((kategoriler[ad], t))))
            {
                baglam.KategoriParcaEslemeleri.Add(new KategoriParcaEslemesi(kategoriler[ad], tur));
            }
        }
        await baglam.SaveChangesAsync(ct);
    }

    private async Task YoneticiyiTohumlaAsync(ServisTakipDbContext baglam, TohumSecenekleri secenekler, CancellationToken ct)
    {
        if (await baglam.Kullanicilar.AnyAsync(ct))
        {
            return;
        }

        var parolaHatasi = ParolaKurali.Dogrula(secenekler.YoneticiParola);
        if (string.IsNullOrWhiteSpace(secenekler.YoneticiKullaniciAdi) || parolaHatasi is not null)
        {
            gunluk.LogWarning(
                "İlk yönetici oluşturulmadı: {Kullanici} ve {Parola} yapılandırılmalı (parola en az {Uzunluk} karakter).",
                TohumSecenekleri.KullaniciAdiAnahtari, TohumSecenekleri.ParolaAnahtari, ParolaKurali.EnAzUzunluk);
            return;
        }

        try
        {
            var yonetici = new Kullanici(
                secenekler.YoneticiKullaniciAdi, ozetleyici.Ozetle(secenekler.YoneticiParola!), "Yönetici", Rol.Yonetici);
            baglam.Kullanicilar.Add(yonetici);
            await baglam.SaveChangesAsync(ct);
            gunluk.LogInformation("İlk yönetici oluşturuldu: {Kullanici}", yonetici.KullaniciAdi);
        }
        catch (DomainKuraliException hata)
        {
            gunluk.LogWarning("İlk yönetici oluşturulamadı: {Neden}", hata.Message);
        }
    }
}
