using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

/// <summary>
/// Metin alanları veritabanı sınırını aşınca DbUpdateException ("Beklenmeyen hata") yerine DomainKuraliException
/// fırlatılır; sınırın kendisi kabul edilir, bir fazlası reddedilir. Sınırlar <see cref="AlanSinirlari"/>'ndadır.
/// </summary>
public class AlanUzunlukTests
{
    private static readonly DateTime Simdi = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static string Metin(int uzunluk) => new('a', uzunluk);

    private static void SinirKontrol(int sinir, Action<string> olustur)
    {
        olustur(Metin(sinir));
        var hata = Assert.Throws<DomainKuraliException>(() => olustur(Metin(sinir + 1)));
        Assert.Contains($"en çok {sinir} karakter", hata.Message);
    }

    private static void SinirKontrolBoslukKirpilir(int sinir, Action<string> olustur) =>
        olustur(" " + Metin(sinir) + " ");

    private static IsEmri YeniIsEmri(string no = "2026-000001", string ariza = "Ekran", string? aksesuar = null, string? onDurum = null) =>
        IsEmri.Ac(no, 10, 5, ariza, true, true, 0m, false, Simdi, aksesuar, onDurum);

    private static IsEmri IncelemedeIsEmri()
    {
        var isEmri = YeniIsEmri();
        isEmri.DurumDegistir(IsEmriDurumu.Incelemede, Rol.Yonetici, 1, Simdi);
        return isEmri;
    }

    [Fact] public void KategoriAdi() => SinirKontrol(AlanSinirlari.KategoriAdi, s => _ = new ArizaKategorisi(s, 2));
    [Fact] public void Marka() => SinirKontrol(AlanSinirlari.Marka, s => _ = new Bilgisayar(1, s, "T14"));
    [Fact] public void Model() => SinirKontrol(AlanSinirlari.Model, s => _ = new Bilgisayar(1, "Lenovo", s));
    [Fact] public void CihazGuncelleMarka() => SinirKontrol(AlanSinirlari.Marka, s => new Bilgisayar(1, "L", "M").BilgiGuncelle(s, "M", null));
    [Fact] public void SeriNo() => SinirKontrol(AlanSinirlari.SeriNo, s => _ = new Bilgisayar(1, "L", "M", s));
    [Fact] public void Imei() => SinirKontrol(AlanSinirlari.Imei, s => _ = new Telefon(1, "Apple", "iPhone", new string('1', s.Length)));
    [Fact] public void DonanimNotu() => SinirKontrol(AlanSinirlari.DonanimNotu, s => _ = new Bilgisayar(1, "L", "M", null, s));
    [Fact] public void HizmetAdi() => SinirKontrol(AlanSinirlari.HizmetAdi, s => _ = new HizmetKalemi(s, 10m, 30));
    [Fact] public void IsEmriNo() => SinirKontrol(AlanSinirlari.IsEmriNo, s => _ = YeniIsEmri(no: s));
    [Fact] public void ArizaSikayeti() => SinirKontrol(AlanSinirlari.ArizaSikayeti, s => _ = YeniIsEmri(ariza: s));
    [Fact] public void Aksesuarlar() => SinirKontrol(AlanSinirlari.Aksesuarlar, s => _ = YeniIsEmri(aksesuar: s));
    [Fact] public void OnDurum() => SinirKontrol(AlanSinirlari.OnDurum, s => _ = YeniIsEmri(onDurum: s));
    [Fact] public void ArizaTespiti() => SinirKontrol(AlanSinirlari.ArizaTespiti, s => IncelemedeIsEmri().ArizaTespitiGir(s, null));
    [Fact] public void ParcaTuruEsleme() => SinirKontrol(AlanSinirlari.ParcaTuru, s => _ = new KategoriParcaEslemesi(1, s));
    [Fact] public void KullaniciAdi() => SinirKontrol(AlanSinirlari.KullaniciAdi, s => _ = new Kullanici(s, "h", "Ad", Rol.Resepsiyon));
    [Fact] public void ParolaOzeti() => SinirKontrol(AlanSinirlari.ParolaOzeti, s => _ = new Kullanici("ali", s, "Ad", Rol.Resepsiyon));
    [Fact] public void KullaniciAdSoyad() => SinirKontrol(AlanSinirlari.AdSoyad, s => _ = new Kullanici("ali", "h", s, Rol.Resepsiyon));
    [Fact] public void MusteriAdSoyad() => SinirKontrol(AlanSinirlari.AdSoyad, s => _ = new Musteri(s, "5321234567"));
    [Fact] public void MusteriTelefon() => SinirKontrol(AlanSinirlari.Telefon, s => _ = new Musteri("Ali", new string('5', s.Length)));
    [Fact] public void MusteriEposta() => SinirKontrol(AlanSinirlari.Eposta, s => new Musteri("Ali", "5321234567").IletisimNotuGuncelle(s, null));
    [Fact] public void MusteriNotu() => SinirKontrol(AlanSinirlari.MusteriNotu, s => new Musteri("Ali", "5321234567").IletisimNotuGuncelle(null, s));
    [Fact] public void ParcaAdi() => SinirKontrol(AlanSinirlari.ParcaAdi, s => _ = new Parca(s, "Ekran", 10m, 1, 30));
    [Fact] public void ParcaTuru() => SinirKontrol(AlanSinirlari.ParcaTuru, s => _ = new Parca("Ekran", s, 10m, 1, 30));
    [Fact] public void UyumluModelNotu() => SinirKontrol(AlanSinirlari.UyumluModelNotu, s => _ = new Parca("Ekran", "Ekran", 10m, 1, 30, s));
    [Fact] public void StokNotu() => SinirKontrol(AlanSinirlari.StokNotu, s => new Parca("E", "E", 10m, 1, 30).StokGirisiYap(1, 1, Simdi, s));

    [Fact]
    public void OdemeNotu() =>
        SinirKontrol(AlanSinirlari.OdemeNotu, s => Odeme.Olustur(YeniIsEmri(), OdemeTuru.Kapora, OdemeYontemi.Nakit, 10m, 1, Simdi, 0m, s));

    [Fact]
    public void DurumGecmisiNedeni() =>
        SinirKontrol(
            AlanSinirlari.DurumNedeni,
            s => YeniIsEmri().DurumDegistir(IsEmriDurumu.TeslimEdildi, Rol.Yonetici, 1, Simdi, s, IsEmriSonucu.Iptal, 0m));

    [Fact]
    public void KilitMudahalesiNedeni()
    {
        var hizmet = new HizmetKalemi("İşçilik", 100m, 30);
        SinirKontrol(
            AlanSinirlari.KilitNedeni,
            s =>
            {
                var kapali = YeniIsEmri();
                kapali.DurumDegistir(IsEmriDurumu.Iptal, Rol.Yonetici, 1, Simdi, "test");
                IsEmriHizmeti.Ekle(kapali, hizmet, Simdi, null, new IslemYapan(Rol.Yonetici, 1, Simdi, s));
            });
    }

    [Fact]
    public void LengthIsMeasuredAfterTrim()
    {
        SinirKontrolBoslukKirpilir(AlanSinirlari.MusteriNotu, s => new Musteri("Ali", "5321234567").IletisimNotuGuncelle(null, s));
        SinirKontrolBoslukKirpilir(AlanSinirlari.ArizaSikayeti, s => _ = YeniIsEmri(ariza: s));
    }
}
