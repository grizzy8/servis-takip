using Microsoft.Extensions.DependencyInjection;
using ServisTakip.Application.Ai;
using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Raporlar;
using ServisTakip.Application.Yonetim;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Menü kodu → gerçek ekran eşlemesi. Yeni bir ekran (E3-E7) eklemek buraya bir <c>Kaydet</c> satırı eklemektir.</summary>
internal static class SayfaKayitlari
{
    public static ISayfaUreticisi Olustur(IServiceProvider servisler) =>
        new SayfaUreticisi()
            .Kaydet("musteriler", oturum => new MusteriSayfasi(
                servisler.GetRequiredService<MusteriServisi>(),
                servisler.GetRequiredService<CihazServisi>(),
                servisler.GetRequiredService<KayitDurumServisi>(),
                servisler.GetRequiredService<IsEmriSorguServisi>(),
                oturum))
            .Kaydet("isemirleri", oturum => new IsEmriListeSayfasi(
                servisler.GetRequiredService<IsEmriSorguServisi>(),
                servisler.GetRequiredService<IsEmriIslemServisi>(),
                servisler.GetRequiredService<ParcaKullanimServisi>(),
                servisler.GetRequiredService<HizmetKullanimServisi>(),
                servisler.GetRequiredService<OdemeServisi>(),
                servisler.GetRequiredService<KalemSecenekleriServisi>(),
                servisler.GetRequiredService<AiOneriServisi>(),
                servisler.GetRequiredService<KategoriBilgiServisi>(),
                servisler.GetRequiredService<KullaniciYonetimServisi>(),
                servisler.GetRequiredService<IsEmriAcmaServisi>(),
                servisler.GetRequiredService<MusteriServisi>(),
                servisler.GetRequiredService<CihazServisi>(),
                oturum))
            .Kaydet("parcalar", oturum => new ParcaSayfasi(servisler.GetRequiredService<KatalogServisi>(), oturum))
            .Kaydet("hizmetler", oturum => new HizmetSayfasi(servisler.GetRequiredService<KatalogServisi>(), oturum))
            .Kaydet("kullanicilar", oturum => new KullaniciSayfasi(servisler.GetRequiredService<KullaniciYonetimServisi>(), oturum))
            .Kaydet("raporlar", oturum => new RaporSayfasi(servisler.GetRequiredService<RaporServisi>(), oturum));
}
