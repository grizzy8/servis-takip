using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Application.Raporlar;

/// <summary>
/// R1 aylık gelir, R2 açık iş emirleri, R4 en çok kullanılan parçalar. Yalnızca Yönetici görür (gelir bilgisi içerir).
/// Tarih aralığı Türkiye gün sınırlarıyla UTC'ye çevrilir; ay gruplaması da Türkiye saatine göredir (G11).
/// </summary>
public sealed class RaporServisi(IRaporDeposu depo)
{
    public const int EnCokYil = 5;
    public const int VarsayilanParcaSayisi = 10;
    public const int EnCokParcaSayisi = 100;

    private const string Islem = "Rapor görüntüleme";

    public async Task<AylikGelirRaporu> AylikGelirAsync(DateOnly baslangic, DateOnly bitis, Oturum yapan, CancellationToken ct = default)
    {
        var (bas, bit) = AralikHazirla(baslangic, bitis, yapan);

        var odemeler = await depo.OdemeleriGetirAsync(bas, bit, ct);
        var yerel = odemeler.Select(o => (Ay: Ay(TurkiyeZamani.Yerel(o.TarihUtc)), o.Tur, o.Tutar)).ToList();

        var aylar = new List<AylikGelirSatiri>();
        for (var ay = Ay(baslangic.ToDateTime(TimeOnly.MinValue)); ay <= Ay(bitis.ToDateTime(TimeOnly.MinValue)); ay = ay.AddMonths(1))
        {
            var buAy = yerel.Where(o => o.Ay == ay).ToList();
            var alinan = buAy.Where(o => o.Tur != OdemeTuru.Iade).Sum(o => o.Tutar);
            var iade = buAy.Where(o => o.Tur == OdemeTuru.Iade).Sum(o => o.Tutar);
            aylar.Add(new AylikGelirSatiri(ay.Year, ay.Month, alinan, iade, alinan - iade));
        }

        return new AylikGelirRaporu(baslangic, bitis, aylar, aylar.Sum(a => a.Net));
    }

    public async Task<AcikIsEmriRaporu> AcikIsEmirleriAsync(DateOnly baslangic, DateOnly bitis, Oturum yapan, CancellationToken ct = default)
    {
        var (bas, bit) = AralikHazirla(baslangic, bitis, yapan);

        var sayilar = await depo.AcikIsEmriSayilariAsync(bas, bit, ct);
        var durumlar = sayilar
            .Where(s => s.Durum != IsEmriDurumu.TeslimEdildi && s.Adet > 0)
            .OrderBy(s => s.Durum)
            .ToList();
        return new AcikIsEmriRaporu(baslangic, bitis, durumlar, durumlar.Sum(s => s.Adet));
    }

    public async Task<ParcaKullanimRaporu> EnCokKullanilanParcalarAsync(
        DateOnly baslangic, DateOnly bitis, Oturum yapan, int ilk = VarsayilanParcaSayisi, CancellationToken ct = default)
    {
        var (bas, bit) = AralikHazirla(baslangic, bitis, yapan);
        if (ilk is < 1 or > EnCokParcaSayisi)
        {
            throw new DomainKuraliException($"Listelenecek parça sayısı 1 ile {EnCokParcaSayisi} arasında olmalıdır.");
        }

        return new ParcaKullanimRaporu(baslangic, bitis, await depo.ParcaKullanimlariAsync(bas, bit, ilk, ct));
    }

    private static (DateTime Bas, DateTime BitHaric) AralikHazirla(DateOnly baslangic, DateOnly bitis, Oturum yapan)
    {
        YonetimYetkileri.YoneticiOlmali(yapan, Islem);
        if (baslangic > bitis)
        {
            throw new DomainKuraliException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        }

        if (bitis > baslangic.AddYears(EnCokYil))
        {
            throw new DomainKuraliException($"Rapor aralığı en çok {EnCokYil} yıl olabilir.");
        }

        return (TurkiyeZamani.GunBaslangiciUtc(baslangic), TurkiyeZamani.GunBaslangiciUtc(bitis.AddDays(1)));
    }

    private static DateTime Ay(DateTime yerel) => new(yerel.Year, yerel.Month, 1);
}
