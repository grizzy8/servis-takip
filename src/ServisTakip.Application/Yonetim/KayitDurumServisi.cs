using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;

namespace ServisTakip.Application.Yonetim;

/// <summary>
/// Müşteri ve cihaz pasifleştirme (M4, C4, B1, K3). Açık iş emri varsa engellenir; pasif kayıt geçmişte görünür
/// ama yeni iş emrinde seçilemez. Resepsiyon ve Yönetici yapar.
/// </summary>
public sealed class KayitDurumServisi(IMusteriDeposu musteriler, ICihazDeposu cihazlar, IAcikIsEmriSorgusu acikIsEmirleri)
{
    private const string Islem = "Müşteri ve cihaz kaydının durumunu değiştirme";

    public async Task MusteriPasiflestirAsync(int musteriId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.ResepsiyonVeyaYonetici(yapan, Islem);
        var musteri = await musteriler.GetByIdAsync(musteriId, ct) ?? throw new DomainKuraliException("Müşteri bulunamadı.");

        AcikYoksa(await acikIsEmirleri.MusterininAsync(musteriId, ct), "Müşterinin");
        musteri.Pasiflestir();
        await musteriler.UpdateAsync(musteri, ct);
    }

    public async Task MusteriAktiflestirAsync(int musteriId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.ResepsiyonVeyaYonetici(yapan, Islem);
        var musteri = await musteriler.GetByIdAsync(musteriId, ct) ?? throw new DomainKuraliException("Müşteri bulunamadı.");

        musteri.Aktiflestir();
        await musteriler.UpdateAsync(musteri, ct);
    }

    public async Task CihazPasiflestirAsync(int cihazId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.ResepsiyonVeyaYonetici(yapan, Islem);
        var cihaz = await cihazlar.GetByIdAsync(cihazId, ct) ?? throw new DomainKuraliException("Cihaz bulunamadı.");

        AcikYoksa(await acikIsEmirleri.CihazinAsync(cihazId, ct), "Cihazın");
        cihaz.Pasiflestir();
        await cihazlar.UpdateAsync(cihaz, ct);
    }

    public async Task CihazAktiflestirAsync(int cihazId, Oturum yapan, CancellationToken ct = default)
    {
        YonetimYetkileri.ResepsiyonVeyaYonetici(yapan, Islem);
        var cihaz = await cihazlar.GetByIdAsync(cihazId, ct) ?? throw new DomainKuraliException("Cihaz bulunamadı.");

        cihaz.Aktiflestir();
        await cihazlar.UpdateAsync(cihaz, ct);
    }

    private static void AcikYoksa(int sayi, string sahip)
    {
        if (sayi > 0)
        {
            throw new DomainKuraliException($"{sahip} {sayi} açık iş emri var; pasifleştirilemez. Önce iş emirlerini kapatın.");
        }
    }
}
