using ServisTakip.Application.Depolar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Kimlik;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Ai;

/// <summary>
/// AI önerisini iş emrine bağlar (A2). Öneri alma ve kategori onaylama Resepsiyon, Teknisyen (yalnızca kendi iş emri)
/// ve Yönetici içindir. Modelin ilk önerisi (<c>AiOnerilenKategoriId</c>) rapor için korunur; kullanıcının onayladığı ya da
/// düzelttiği kategori ayrı alandadır (<c>OnayliKategoriId</c>). AI yalnızca öneri üretir: durum, fiyat ya da stok değiştirmez.
/// </summary>
public sealed class AiOneriServisi(
    ArizaSiniflandirmaServisi siniflandirma,
    IRepository<ArizaKategorisi> kategoriler,
    IKilitliIsEmriCalistirici calistirici)
{
    /// <summary>AI sağlayıcısı yapılandırılmış mı (A5).</summary>
    public bool Etkin => siniflandirma.Etkin;

    private sealed record Anlik(string Sikayet, AiSonucDurumu Durum, int? KategoriId);

    /// <summary>
    /// Öneri alır ve kaydeder. Üç adım vardır; ağ çağrısı sırasında iş emri satırı kilitli tutulmaz:
    /// (1) kısa kilit: yetki/durum kontrolü ve şikayetin okunması, (2) kilitsiz: AI çağrısı, (3) kısa kilit: kayıt.
    /// Bu iş emri için kesin bir sonuç (öneri ya da emin değil) varsa AI tekrar çağrılmaz, ilk sonuç döner.
    /// Sağlayıcı hatası/kapalı mod <see cref="AiSonucDurumu.Kapali"/> olarak kaydedilir ve sonradan yeniden denenebilir.
    /// </summary>
    public async Task<AiOneriSonucu> OneriAlAsync(int isEmriId, Oturum yapan, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(yapan);

        var anlik = await calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);
            if (kilitli.IsEmri.Durum == IsEmriDurumu.TeslimEdildi)
            {
                throw new DomainKuraliException("Teslim edilmiş iş emri için AI önerisi alınamaz.");
            }

            return new Anlik(kilitli.IsEmri.ArizaSikayeti, kilitli.IsEmri.AiSonucDurumu, kilitli.IsEmri.AiOnerilenKategoriId);
        }, ct);

        if (KesinSonucVarMi(anlik.Durum))
        {
            return Saklanan(anlik.Durum, anlik.KategoriId);
        }

        var tumKategoriler = await kategoriler.ListAsync(ct);
        var sonuc = await siniflandirma.SiniflandirAsync(anlik.Sikayet, tumKategoriler, ct);
        if (sonuc.Durum == AiSonucDurumu.Cagrilmadi)
        {
            return sonuc;
        }

        return await calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            var isEmri = kilitli.IsEmri;

            // Ağ beklenirken başka biri kesin sonucu kaydetmiş olabilir: ilk öneri ezilmez.
            if (KesinSonucVarMi(isEmri.AiSonucDurumu))
            {
                return Saklanan(isEmri.AiSonucDurumu, isEmri.AiOnerilenKategoriId);
            }

            isEmri.AiSonucuKaydet(sonuc.Durum, sonuc.KategoriId);
            return sonuc;
        }, ct);
    }

    /// <summary>Kullanıcının onayladığı ya da düzelttiği kategoriyi kaydeder; yalnızca aktif bir kategori seçilebilir.</summary>
    public async Task<IsEmri> KategoriOnaylaAsync(int isEmriId, int kategoriId, Oturum yapan, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(yapan);

        var kategori = await kategoriler.GetByIdAsync(kategoriId, ct);
        if (kategori is null || !kategori.Aktif)
        {
            throw new DomainKuraliException("Seçilen arıza kategorisi bulunamadı ya da pasif.");
        }

        return await calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);
            kilitli.IsEmri.OnayliKategoriBelirle(kategoriId);
            return kilitli.IsEmri;
        }, ct);
    }

    private static bool KesinSonucVarMi(AiSonucDurumu durum) => durum is AiSonucDurumu.Onerildi or AiSonucDurumu.EminDegil;

    private static AiOneriSonucu Saklanan(AiSonucDurumu durum, int? kategoriId) => new(durum, kategoriId, null);
}
