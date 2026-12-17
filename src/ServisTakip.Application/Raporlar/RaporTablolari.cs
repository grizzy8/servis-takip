using System.Globalization;
using ServisTakip.Application.Sunum;

namespace ServisTakip.Application.Raporlar;

/// <summary>Ekranda ve yazdırılan raporda aynen kullanılan, metne çevrilmiş tablo.</summary>
public sealed record RaporTablosu(
    string Baslik,
    string AraBaslik,
    IReadOnlyList<string> Kolonlar,
    IReadOnlyList<IReadOnlyList<string>> Satirlar,
    IReadOnlyList<string> Ozet);

/// <summary>Rapor verisini <see cref="RaporTablosu"/>'na çevirir (Türkçe ay adı, para ve durum adı).</summary>
public static class RaporTablolari
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static RaporTablosu AylikGelir(AylikGelirRaporu r) => new(
        "Aylık Gelir",
        Aralik(r.Baslangic, r.Bitis),
        ["Ay", "Alınan (Kapora + Nihai)", "İade", "Net tahsilat"],
        [.. r.Aylar.Select(a => (IReadOnlyList<string>)
        [
            new DateTime(a.Yil, a.Ay, 1).ToString("MMMM yyyy", Tr),
            Gosterim.Para(a.Alinan),
            Gosterim.Para(a.Iade),
            Gosterim.Para(a.Net),
        ])],
        [$"Toplam net tahsilat: {Gosterim.Para(r.ToplamNet)}"]);

    public static RaporTablosu AcikIsEmirleri(AcikIsEmriRaporu r) => new(
        "Açık İş Emirleri",
        Aralik(r.Baslangic, r.Bitis),
        ["Durum", "Adet"],
        [.. r.Durumlar.Select(d => (IReadOnlyList<string>)[Gosterim.DurumAdi(d.Durum), d.Adet.ToString(Tr)])],
        [$"Toplam açık iş emri: {r.Toplam.ToString(Tr)}"]);

    public static RaporTablosu ParcaKullanimi(ParcaKullanimRaporu r)
    {
        var satirlar = r.Parcalar
            .Select((p, i) => (IReadOnlyList<string>)[(i + 1).ToString(Tr), p.Ad, p.ToplamAdet.ToString(Tr), p.IsEmriSayisi.ToString(Tr)])
            .ToList();
        return new RaporTablosu(
            "En Çok Kullanılan Parçalar",
            Aralik(r.Baslangic, r.Bitis),
            ["Sıra", "Parça", "Toplam adet", "İş emri sayısı"],
            satirlar,
            [satirlar.Count == 0
                ? "Bu aralıkta onarılarak teslim edilmiş iş emrinde parça kullanımı yok."
                : "Yalnızca onarılarak teslim edilmiş iş emirleri sayılır."]);
    }

    private static string Aralik(DateOnly bas, DateOnly bit) => $"{bas.ToString("dd.MM.yyyy", Tr)} – {bit.ToString("dd.MM.yyyy", Tr)}";
}
