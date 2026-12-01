using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>Teknisyen atama (I2) ve kilit altında durum değiştirme (D2-D5, I5, I8).</summary>
public sealed class IsEmriIslemServisi(
    IKilitliIsEmriCalistirici calistirici,
    IKullaniciDeposu kullanicilar,
    TimeProvider zaman)
{
    public async Task<IsEmri> TeknisyenAtaAsync(int isEmriId, int teknisyenId, Oturum yapan, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(yapan);

        if (yapan.Rol is not (Rol.Resepsiyon or Rol.Yonetici))
        {
            throw new DomainKuraliException("Teknisyen atamayı yalnızca Resepsiyon veya Yönetici yapabilir.");
        }

        var teknisyen = await kullanicilar.IdIleBulAsync(teknisyenId, ct)
            ?? throw new DomainKuraliException("Teknisyen bulunamadı.");

        if (teknisyen.Rol != Rol.Teknisyen)
        {
            throw new DomainKuraliException("Seçilen kullanıcı Teknisyen rolünde değil.");
        }

        if (!teknisyen.Aktif)
        {
            throw new DomainKuraliException("Pasif kullanıcı atanamaz.");
        }

        return await calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            kilitli.IsEmri.TeknisyenAta(teknisyenId);
            return kilitli.IsEmri;
        }, ct);
    }

    /// <summary>
    /// Durumu değiştirir. Teslim Edildi'de bakiye, iş emri satırı kilitliyken bu işlemin içinde hesaplanır;
    /// böylece hesapla geçiş arasında başka bir ödeme ya da parça araya giremez (D4).
    /// </summary>
    public Task<IsEmri> DurumDegistirAsync(DurumDegistirmeIstegi istek, Oturum yapan, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        ArgumentNullException.ThrowIfNull(yapan);

        var simdi = zaman.GetUtcNow().UtcDateTime;
        return calistirici.CalistirAsync(istek.IsEmriId, kilitli =>
        {
            decimal? bakiye = istek.Hedef == IsEmriDurumu.TeslimEdildi ? TeslimBakiyesiHesapla(kilitli, istek.Sonuc) : null;
            kilitli.IsEmri.DurumDegistir(
                istek.Hedef, yapan.Rol, yapan.KullaniciId, simdi, istek.YoneticiNedeni, istek.Sonuc, bakiye, istek.Muayene);
            return kilitli.IsEmri;
        }, ct);
    }

    /// <summary>
    /// Bakiye, geçişten SONRAKİ durum ve sonuçla hesaplanır: geçiş Sonuç'u da değiştirir (örn. İptal), bu da toplamı
    /// muayene ücretine indirir. Sonuç belirlenemezse (verilmemiş) geçiş zaten hata verir; o durumda mevcut sonuç kullanılır.
    /// </summary>
    public static decimal TeslimBakiyesiHesapla(KilitliIsEmri kilitli, IsEmriSonucu? istenenSonuc)
    {
        var teslimSonucu = kilitli.IsEmri.TeslimSonucunuOnizle(istenenSonuc) ?? kilitli.IsEmri.Sonuc;
        var toplam = Ucretlendirme.Toplam(
            kilitli.IsEmri, kilitli.Parcalar, kilitli.Hizmetler, IsEmriDurumu.TeslimEdildi, teslimSonucu);
        return Ucretlendirme.Bakiye(toplam, Ucretlendirme.NetOdenen(kilitli.Odemeler));
    }
}
