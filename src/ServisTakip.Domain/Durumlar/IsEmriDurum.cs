using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

/// <summary>
/// İş emri durumlarının tabanı (durum deseni). Her türev kendi izinli geçişlerini
/// ve hangi rolün yapabileceğini bilir. Durum nesneleri değişmezdir ve paylaşılır.
/// </summary>
public abstract class IsEmriDurum
{
    private static readonly IReadOnlyDictionary<IsEmriDurumu, IsEmriDurum> Kayit =
        new IsEmriDurum[]
        {
            new BeklemedeDurumu(),
            new IncelemedeDurumu(),
            new OnayBekliyorDurumu(),
            new OnarimdaDurumu(),
            new ParcaBekliyorDurumu(),
            new HazirDurumu(),
            new TeslimEdildiDurumu(),
            new OnarilamadiDurumu(),
            new IptalDurumu(),
        }.ToDictionary(durum => durum.Kod);

    private protected IsEmriDurum()
    {
    }

    public abstract IsEmriDurumu Kod { get; }

    /// <summary>İptal, Onarılamadı ve Teslim Edildi'de parça/hizmet satırı eklenemez ya da silinemez (B2).</summary>
    public virtual bool KapanisKilidiVarMi => false;

    /// <summary>Tanımlı geçişler: hedef durum → geçişi yapabilecek rol (Yönetici hariç, o hepsini yapar).</summary>
    private protected abstract IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; }

    public static IsEmriDurum Olustur(IsEmriDurumu kod) =>
        Kayit.TryGetValue(kod, out var durum)
            ? durum
            : throw new ArgumentOutOfRangeException(nameof(kod), kod, "Bilinmeyen iş emri durumu.");

    public GecisKarari Karar(IsEmriDurumu hedef, Rol rol)
    {
        if (hedef == Kod)
        {
            return GecisKarari.Gecersiz;
        }

        if (!IzinliGecisler.TryGetValue(hedef, out var izinliRol))
        {
            return rol == Rol.Yonetici ? GecisKarari.YoneticiMudahalesiGerekli : GecisKarari.Gecersiz;
        }

        return rol == Rol.Yonetici || rol == izinliRol ? GecisKarari.Izinli : GecisKarari.RolYetkisiYok;
    }
}
