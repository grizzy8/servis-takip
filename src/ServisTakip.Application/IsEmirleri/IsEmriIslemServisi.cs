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
    /// Arıza tespitini ve tahmini ücreti (teklif) girer ya da düzeltir (I3). Teknisyen yalnızca kendisine atanan iş emrinde,
    /// Yönetici her iş emrinde yapabilir; Onay Bekliyor'a geçiş bu bilgi olmadan yapılamaz (D14). Kilitli (kapanmış) iş emrinde
    /// yalnızca Yönetici, neden girerek değiştirebilir (B2).
    /// </summary>
    /// <param name="kilitNedeni">Yalnızca kilitli iş emrinde Yönetici'nin zorunlu nedeni.</param>
    public Task<IsEmri> ArizaTespitiGirAsync(
        int isEmriId, string arizaTespiti, decimal? tahminiUcret, Oturum yapan, string? kilitNedeni = null, CancellationToken ct = default)
    {
        IsEmriYetkileri.KalemIslemiYapabilir(yapan, "Arıza tespiti girme");
        var simdi = zaman.GetUtcNow().UtcDateTime;

        return calistirici.CalistirAsync(isEmriId, kilitli =>
        {
            IsEmriYetkileri.TeknisyenKendiIsEmrinde(kilitli.IsEmri, yapan);
            kilitli.IsEmri.ArizaTespitiGir(arizaTespiti, tahminiUcret, IsEmriYetkileri.IslemYapani(yapan, simdi, kilitNedeni));
            return kilitli.IsEmri;
        }, ct);
    }

    /// <summary>Durumu değiştirir; uyarılara ihtiyaç duymayan çağıranlar için <see cref="DurumDegistirUyarilarlaAsync"/> sarmalayıcısı.</summary>
    public async Task<IsEmri> DurumDegistirAsync(DurumDegistirmeIstegi istek, Oturum yapan, CancellationToken ct = default) =>
        (await DurumDegistirUyarilarlaAsync(istek, yapan, ct)).IsEmri;

    /// <summary>
    /// Durumu değiştirir. Teslim Edildi'de bakiye, iş emri satırı kilitliyken bu işlemin içinde hesaplanır;
    /// böylece hesapla geçiş arasında başka bir ödeme ya da parça araya giremez (D4).
    /// İptal ya da Onarılamadı'ya geçişte iş emrinde parça satırı varsa stok otomatik değişmez; bu durum uyarı olarak döner (D5).
    /// </summary>
    public Task<DurumDegistirmeSonucu> DurumDegistirUyarilarlaAsync(DurumDegistirmeIstegi istek, Oturum yapan, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        ArgumentNullException.ThrowIfNull(yapan);

        var simdi = zaman.GetUtcNow().UtcDateTime;
        return calistirici.CalistirAsync(istek.IsEmriId, kilitli =>
        {
            var eskiDurum = kilitli.IsEmri.Durum;
            decimal? bakiye = istek.Hedef == IsEmriDurumu.TeslimEdildi ? TeslimBakiyesiHesapla(kilitli, istek.Sonuc) : null;
            kilitli.IsEmri.DurumDegistir(
                istek.Hedef, yapan.Rol, yapan.KullaniciId, simdi, istek.YoneticiNedeni, istek.Sonuc, bakiye, istek.Muayene);
            return new DurumDegistirmeSonucu(kilitli.IsEmri, Uyarilar(kilitli, eskiDurum, istek.Hedef));
        }, ct);
    }

    /// <summary>
    /// Onarımsız kapanışa (İptal/Onarılamadı) geçilirken iş emrinde parça satırı varsa, o parçalar stoktan düşülmüş kalır
    /// (satırlar kilitlenir, toplam yalnızca muayene ücretidir). Zaten onarımsız kapanmış bir iş emrinde tekrar uyarılmaz.
    /// </summary>
    private static IReadOnlyList<string> Uyarilar(KilitliIsEmri kilitli, IsEmriDurumu eskiDurum, IsEmriDurumu hedef)
    {
        if (!OnarimsizKapanisMi(hedef) || OnarimsizKapanisMi(eskiDurum) || kilitli.Parcalar.Count == 0)
        {
            return [];
        }

        var adet = kilitli.Parcalar.Sum(p => p.Adet);
        return
        [
            $"İş emrinde stoktan düşülmüş {kilitli.Parcalar.Count} parça kalemi ({adet} adet) var; "
            + $"{hedef} durumunda stok otomatik geri eklenmez. Parçalar sağlamsa stok düzeltmesi yapın.",
        ];
    }

    private static bool OnarimsizKapanisMi(IsEmriDurumu durum) => durum is IsEmriDurumu.Iptal or IsEmriDurumu.Onarilamadi;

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
