using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Hesaplama;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// Ödeme ekleme (O3, O7). İade sınırı, iş emri satırı kilitliyken güncel ödemelerle denetlenir; böylece iki iade
/// aynı anda net ödemeyi aşamaz. Ödeme kapanış kilidine takılmaz (B2): teslim edilmiş iş emrine de iade yazılabilir.
/// Kayıt eklendikten sonra değiştirilmez ve silinmez; hatalı kayıt yalnızca ters kayıtla (iade) düzeltilir.
/// </summary>
public sealed class OdemeServisi(IKilitliIsEmriCalistirici calistirici, TimeProvider zaman)
{
    public Task<Odeme> OdemeEkleAsync(
        int isEmriId, OdemeTuru tur, OdemeYontemi yontem, decimal tutar, Oturum yapan, string? not = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(yapan);

        if (yapan.Rol is not (Rol.Resepsiyon or Rol.Yonetici))
        {
            throw new DomainKuraliException("Ödemeyi yalnızca Resepsiyon veya Yönetici alabilir.");
        }

        var simdi = zaman.GetUtcNow().UtcDateTime;
        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            var netOdenen = Ucretlendirme.NetOdenen(kilitli.Odemeler);
            var odeme = Odeme.Olustur(kilitli.IsEmri, tur, yontem, tutar, yapan.KullaniciId, simdi, netOdenen, not);
            kilitli.Kayitlar.Ekle(odeme);
            return odeme;
        }, ct);
    }
}
