using ServisTakip.Application.Sunum;

namespace ServisTakip.UI.Ekranlar;

/// <summary>Menü koduna göre sayfa üretir. Yeni ekran eklemek bu sınıfa bir kayıt eklemektir; ana pencere değişmez.</summary>
public interface ISayfaUreticisi
{
    Control Uret(MenuOgesi oge);
}

public sealed class SayfaUreticisi : ISayfaUreticisi
{
    private readonly Dictionary<string, Func<Control>> _kayitlar = [];

    /// <summary>Kodu verilen sayfa için gerçek ekranı kaydeder (E2-E7). Kayıt yoksa yer tutucu gösterilir.</summary>
    public SayfaUreticisi Kaydet(string kod, Func<Control> uretici)
    {
        _kayitlar[kod] = uretici;
        return this;
    }

    public Control Uret(MenuOgesi oge)
    {
        ArgumentNullException.ThrowIfNull(oge);
        return _kayitlar.TryGetValue(oge.Kod, out var uretici) ? uretici() : new SayfaYerTutucu(oge);
    }
}
