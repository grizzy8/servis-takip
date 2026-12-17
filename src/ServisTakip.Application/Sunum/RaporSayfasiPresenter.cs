using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Raporlar;
using ServisTakip.Domain;

namespace ServisTakip.Application.Sunum;

public enum RaporTuru
{
    AylikGelir,
    AcikIsEmirleri,
    ParcaKullanimi,
}

public interface IRaporSayfasiGorunumu : IHataGosteren
{
    DateOnly Baslangic { get; }

    DateOnly Bitis { get; }

    void TabloGoster(RaporTuru tur, RaporTablosu tablo);

    /// <summary>Yazdırma önizlemesini açar (modal olabilir).</summary>
    void OnizlemeAc(RaporTablosu tablo);
}

/// <summary>
/// Raporlar sayfası (R1, R2, R4): seçilen tarih aralığı için üç raporu yükler ve istenen raporu önizlemeye gönderir.
/// Aralık ve yetki kuralları <see cref="RaporServisi"/>'ndedir; hata mesajı olduğu gibi gösterilir.
/// </summary>
public sealed class RaporSayfasiPresenter(
    IRaporSayfasiGorunumu gorunum, RaporServisi raporlar, Oturum oturum, Action<Exception>? gunluk = null)
    : YonetimPresenterTaban(gorunum, gunluk)
{
    /// <summary>Varsayılan aralık: bu ayın (Türkiye saatiyle) ilk günü – bugün.</summary>
    public static (DateOnly Baslangic, DateOnly Bitis) VarsayilanAralik(DateTime simdiUtc)
    {
        var yerel = DateOnly.FromDateTime(TurkiyeZamani.Yerel(simdiUtc));
        return (new DateOnly(yerel.Year, yerel.Month, 1), yerel);
    }

    public Task YukleAsync(CancellationToken ct = default)
    {
        var (bas, bit) = (gorunum.Baslangic, gorunum.Bitis);
        return YukleKoruluAsync(
            async () => (
                Gelir: RaporTablolari.AylikGelir(await raporlar.AylikGelirAsync(bas, bit, oturum, ct)),
                Acik: RaporTablolari.AcikIsEmirleri(await raporlar.AcikIsEmirleriAsync(bas, bit, oturum, ct)),
                Parca: RaporTablolari.ParcaKullanimi(await raporlar.EnCokKullanilanParcalarAsync(bas, bit, oturum, ct: ct))),
            tablolar =>
            {
                gorunum.TabloGoster(RaporTuru.AylikGelir, tablolar.Gelir);
                gorunum.TabloGoster(RaporTuru.AcikIsEmirleri, tablolar.Acik);
                gorunum.TabloGoster(RaporTuru.ParcaKullanimi, tablolar.Parca);
            });
    }

    public Task OnizleAsync(RaporTuru tur, CancellationToken ct = default) => KomutCalistirAsync(async () =>
    {
        var (bas, bit) = (gorunum.Baslangic, gorunum.Bitis);
        var tablo = tur switch
        {
            RaporTuru.AylikGelir => RaporTablolari.AylikGelir(await raporlar.AylikGelirAsync(bas, bit, oturum, ct)),
            RaporTuru.AcikIsEmirleri => RaporTablolari.AcikIsEmirleri(await raporlar.AcikIsEmirleriAsync(bas, bit, oturum, ct)),
            RaporTuru.ParcaKullanimi => RaporTablolari.ParcaKullanimi(await raporlar.EnCokKullanilanParcalarAsync(bas, bit, oturum, ct: ct)),
            _ => throw new ArgumentOutOfRangeException(nameof(tur)),
        };
        gorunum.OnizlemeAc(tablo);
    });
}
