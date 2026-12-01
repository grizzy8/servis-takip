using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>İş emri kabulü (I1, I6). Numara sequence'den alınır, ilk durum geçmişi satırı iş emriyle aynı kayıtta yazılır (I5).</summary>
public sealed class IsEmriAcmaServisi(
    IIsEmriDeposu isEmirleri,
    ICihazDeposu cihazlar,
    IMusteriDeposu musteriler,
    TimeProvider zaman)
{
    public async Task<IsEmriAcmaSonucu> AcAsync(IsEmriAcmaIstegi istek, Oturum yapan, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        ArgumentNullException.ThrowIfNull(yapan);

        if (yapan.Rol is not (Rol.Resepsiyon or Rol.Yonetici))
        {
            throw new DomainKuraliException("İş emrini yalnızca Resepsiyon veya Yönetici açabilir.");
        }

        var simdi = zaman.GetUtcNow().UtcDateTime;
        var cihaz = await AktifCihazAsync(istek.CihazId, ct);
        await AktifMusteriAsync(cihaz.MusteriId, ct);

        GarantiBilgisi? garanti = null;
        if (istek.OncekiIsEmriId is { } oncekiId)
        {
            garanti = await OncekiniDegerlendirAsync(istek.CihazId, oncekiId, ct);
        }

        // Alan doğrulamaları numara tüketilmeden önce yapılsın diye geçici numarayla bir deneme nesnesi kurulur.
        IsEmri.Ac("DENEME", istek.CihazId, yapan.KullaniciId, istek.ArizaSikayeti, istek.KilitHesapOnayi,
            istek.VeriKaybiOnayi, istek.MuayeneUcreti, istek.MuayeneUcretiAlinir, simdi, istek.Aksesuarlar, istek.OnDurum, istek.OncekiIsEmriId);

        var isEmriNo = IsEmriNoBicimi.Olustur(simdi, await isEmirleri.SiradakiNumaraAsync(ct));
        var isEmri = IsEmri.Ac(isEmriNo, istek.CihazId, yapan.KullaniciId, istek.ArizaSikayeti, istek.KilitHesapOnayi,
            istek.VeriKaybiOnayi, istek.MuayeneUcreti, istek.MuayeneUcretiAlinir, simdi, istek.Aksesuarlar, istek.OnDurum, istek.OncekiIsEmriId);

        await isEmirleri.AddAsync(isEmri, ct);
        return new IsEmriAcmaSonucu(isEmri, garanti);
    }

    /// <summary>
    /// I6: önceki iş emri aynı cihaza ait, daha önce açılmış ve Teslim Edildi olmalıdır; garanti durumunu döner.
    /// Kendisi ya da döngü olamaz: yeni iş emri henüz kaydedilmediği için başka bir iş emrinin öncülü olamaz.
    /// Arayüz bunu önceki iş emri seçilirken de çağırır.
    /// </summary>
    public async Task<GarantiBilgisi> OncekiniDegerlendirAsync(int cihazId, int oncekiIsEmriId, CancellationToken ct = default)
    {
        var onceki = await isEmirleri.GetByIdAsync(oncekiIsEmriId, ct)
            ?? throw new DomainKuraliException("Önceki iş emri bulunamadı.");

        if (onceki.CihazId != cihazId)
        {
            throw new DomainKuraliException("Önceki iş emri aynı cihaza ait olmalıdır.");
        }

        if (onceki.Durum != IsEmriDurumu.TeslimEdildi)
        {
            throw new DomainKuraliException("Önceki iş emri Teslim Edildi durumunda olmalıdır.");
        }

        var simdi = zaman.GetUtcNow().UtcDateTime;
        if (onceki.AcilisTarihi >= simdi)
        {
            throw new DomainKuraliException("Önceki iş emri daha önce açılmış olmalıdır.");
        }

        return await GarantiBilgisiAsync(onceki, simdi, ct);
    }

    private async Task<GarantiBilgisi> GarantiBilgisiAsync(IsEmri onceki, DateTime simdi, CancellationToken ct)
    {
        if (onceki.Sonuc != IsEmriSonucu.Onarildi || onceki.TeslimTarihi is not { } teslim)
        {
            return GarantiBilgisi.Gosterilmez;
        }

        var kalemler = await isEmirleri.GarantiKalemleriAsync(onceki.Id, ct);
        var satirlar = kalemler.Select(k => new GarantiSatiri(k.Ad, Garanti.Bitis(teslim, k.GarantiGun))).ToList();
        var kapsamda = kalemler.Any(k => Garanti.Kapsamda(teslim, k.GarantiGun, simdi));
        return new GarantiBilgisi(true, kapsamda, satirlar);
    }

    private async Task<Cihaz> AktifCihazAsync(int cihazId, CancellationToken ct)
    {
        var cihaz = await cihazlar.GetByIdAsync(cihazId, ct) ?? throw new DomainKuraliException("Cihaz bulunamadı.");
        return cihaz.Aktif ? cihaz : throw new DomainKuraliException("Pasif cihaz için yeni iş emri açılamaz.");
    }

    private async Task AktifMusteriAsync(int musteriId, CancellationToken ct)
    {
        var musteri = await musteriler.GetByIdAsync(musteriId, ct) ?? throw new DomainKuraliException("Müşteri bulunamadı.");
        if (!musteri.Aktif)
        {
            throw new DomainKuraliException("Pasif müşteri için yeni iş emri açılamaz.");
        }
    }
}
