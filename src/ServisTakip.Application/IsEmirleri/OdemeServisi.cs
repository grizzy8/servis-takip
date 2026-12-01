using System.Globalization;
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
            NihaiSiniriKontrolu(kilitli, odeme, netOdenen);
            kilitli.Kayitlar.Ekle(odeme);
            return odeme;
        }, ct);
    }

    /// <summary>
    /// Nihai ödeme güncel bakiyeyi aşamaz. Kapora serbesttir (toplam henüz belli değildir, fazlası iadeyle kapatılır).
    /// Toplam, kilit altındaki güncel kalemlerden hesaplanır; böylece iki nihai ödeme aynı anda bakiyeyi aşamaz.
    /// </summary>
    private static void NihaiSiniriKontrolu(KilitliIsEmri kilitli, Odeme odeme, decimal netOdenen)
    {
        if (odeme.Tur != OdemeTuru.Nihai)
        {
            return;
        }

        var toplam = Ucretlendirme.Toplam(kilitli.IsEmri, kilitli.Parcalar, kilitli.Hizmetler);
        var bakiye = Ucretlendirme.Bakiye(toplam, netOdenen);
        if (odeme.Tutar > bakiye)
        {
            var gosterilen = Math.Max(bakiye, 0m).ToString("N2", TurkceKultur);
            throw new DomainKuraliException($"Nihai ödeme bakiyeyi aşamaz (kalan bakiye: {gosterilen} ₺).");
        }
    }

    private static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");
}
