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

    public async Task<TohumSonucu> TohumlaAsync(TohumSecenekleri secenekler, CancellationToken ct = default)
    {
        await KategorileriTohumlaAsync(ct);

        await using var baglam = await fabrika.CreateDbContextAsync(ct);
        return await YoneticiyiTohumlaAsync(baglam, secenekler, ct);
    }

    /// <summary>
    /// İki örnek aynı anda açılırsa ikisi de aynı kategorileri eklemeyi dener; benzersiz ad kısıtı birini reddeder.
    /// Tohumlama tekrar çalıştırılabilir olduğundan, çakışmada bir kez yeni bağlamla yeniden denenir (rakibin yazdıkları
    /// artık görünür, yalnızca eksikler eklenir). İkinci denemedeki hata gerçek bir sorundur ve yukarı çıkar.
    /// </summary>
    private async Task KategorileriTohumlaAsync(CancellationToken ct)
    {
        try
        {
            await KategorileriBirDenemeAsync(ct);
        }
        catch (DbUpdateException hata)
        {
            gunluk.LogInformation(hata, "Kategori tohumlama başka bir uygulama örneğiyle çakıştı; yeniden deneniyor.");
            await KategorileriBirDenemeAsync(ct);
        }
    }

    private async Task KategorileriBirDenemeAsync(CancellationToken ct)
    {
        await using var baglam = await fabrika.CreateDbContextAsync(ct);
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

    private async Task<TohumSonucu> YoneticiyiTohumlaAsync(ServisTakipDbContext baglam, TohumSecenekleri secenekler, CancellationToken ct)
    {
        if (await baglam.Kullanicilar.AnyAsync(ct))
        {
            return TohumSonucu.Tamam;
        }

        var parolaHatasi = ParolaKurali.Dogrula(secenekler.YoneticiParola);
        if (string.IsNullOrWhiteSpace(secenekler.YoneticiKullaniciAdi) || parolaHatasi is not null)
        {
            gunluk.LogWarning(
                "İlk yönetici oluşturulmadı: {Kullanici} ve {Parola} yapılandırılmalı (parola en az {Uzunluk} karakter).",
                TohumSecenekleri.KullaniciAdiAnahtari, TohumSecenekleri.ParolaAnahtari, ParolaKurali.EnAzUzunluk);
            return TohumSonucu.YoneticiYapilandirmasiEksik;
        }

        try
        {
            var yonetici = new Kullanici(
                secenekler.YoneticiKullaniciAdi, ozetleyici.Ozetle(secenekler.YoneticiParola!), "Yönetici", Rol.Yonetici);
            baglam.Kullanicilar.Add(yonetici);
            await baglam.SaveChangesAsync(ct);
            gunluk.LogInformation("İlk yönetici oluşturuldu: {Kullanici}", yonetici.KullaniciAdi);
            return TohumSonucu.Tamam;
        }
        catch (DomainKuraliException hata)
        {
            gunluk.LogError(hata, "İlk yönetici oluşturulamadı (yapılandırmadaki kullanıcı adı geçersiz olabilir): {Neden}", hata.Message);
            return TohumSonucu.IlkYoneticiOlusturulamadi;
        }
        catch (DbUpdateException hata)
        {
            return await BaskaOrnekOlusturduMuAsync(hata, ct);
        }
    }

    /// <summary>
    /// İki örnek aynı anda açılırsa ikisi de ilk yöneticiyi eklemeyi dener; benzersiz kullanıcı adı kısıtı birini reddeder.
    /// Başarısız bağlam kullanılmaz (izlenen kayıt bozuk): yeni bağlamla kullanıcı olup olmadığına bakılır.
    /// </summary>
    private async Task<TohumSonucu> BaskaOrnekOlusturduMuAsync(DbUpdateException hata, CancellationToken ct)
    {
        await using var yeniBaglam = await fabrika.CreateDbContextAsync(ct);
        if (await yeniBaglam.Kullanicilar.AnyAsync(ct))
        {
            gunluk.LogInformation("İlk yönetici başka bir uygulama örneği tarafından oluşturuldu.");
            return TohumSonucu.Tamam;
        }

        gunluk.LogError(hata, "İlk yönetici veritabanına yazılamadı.");
        return TohumSonucu.IlkYoneticiOlusturulamadi;
    }
}
