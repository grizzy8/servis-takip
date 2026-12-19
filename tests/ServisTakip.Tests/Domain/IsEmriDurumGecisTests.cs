using ServisTakip.Domain.Durumlar;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Domain;

public class IsEmriDurumGecisTests
{
    private const Rol R = Rol.Resepsiyon;
    private const Rol T = Rol.Teknisyen;

    // Sartname: docs/alan-sozlugu.md (gecis kurallari) ve docs/gereksinimler.md (Rol x Gecis tablosu).
    // Uretim kodundan bagimsiz tutulur; ikisi ayrisirsa test kirilir.
    private static readonly (IsEmriDurumu Kaynak, IsEmriDurumu Hedef, Rol Rol)[] Tablo =
    [
        (IsEmriDurumu.Beklemede, IsEmriDurumu.Incelemede, T),
        (IsEmriDurumu.Beklemede, IsEmriDurumu.Iptal, R),
        (IsEmriDurumu.Incelemede, IsEmriDurumu.OnayBekliyor, T),
        (IsEmriDurumu.Incelemede, IsEmriDurumu.Onarilamadi, T),
        (IsEmriDurumu.Incelemede, IsEmriDurumu.Iptal, R),
        (IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Onarimda, R),
        (IsEmriDurumu.OnayBekliyor, IsEmriDurumu.Iptal, R),
        (IsEmriDurumu.Onarimda, IsEmriDurumu.Hazir, T),
        (IsEmriDurumu.Onarimda, IsEmriDurumu.ParcaBekliyor, T),
        (IsEmriDurumu.Onarimda, IsEmriDurumu.OnayBekliyor, T),
        (IsEmriDurumu.Onarimda, IsEmriDurumu.Onarilamadi, T),
        (IsEmriDurumu.Onarimda, IsEmriDurumu.Iptal, R),
        (IsEmriDurumu.ParcaBekliyor, IsEmriDurumu.Onarimda, T),
        (IsEmriDurumu.ParcaBekliyor, IsEmriDurumu.Iptal, R),
        (IsEmriDurumu.Hazir, IsEmriDurumu.TeslimEdildi, R),
        (IsEmriDurumu.Onarilamadi, IsEmriDurumu.TeslimEdildi, R),
        (IsEmriDurumu.Iptal, IsEmriDurumu.TeslimEdildi, R),
    ];

    private static readonly IsEmriDurumu[] TumDurumlar = Enum.GetValues<IsEmriDurumu>();

    private static Rol? TabloRolu(IsEmriDurumu kaynak, IsEmriDurumu hedef)
    {
        foreach (var satir in Tablo)
        {
            if (satir.Kaynak == kaynak && satir.Hedef == hedef)
            {
                return satir.Rol;
            }
        }
        return null;
    }

    public static TheoryData<IsEmriDurumu, IsEmriDurumu> TumCiftler()
    {
        var veri = new TheoryData<IsEmriDurumu, IsEmriDurumu>();
        foreach (var kaynak in TumDurumlar)
        {
            foreach (var hedef in TumDurumlar)
            {
                veri.Add(kaynak, hedef);
            }
        }
        return veri;
    }

    [Fact]
    public void Olustur_returnsMatchingStateForEveryCode()
    {
        foreach (var kod in TumDurumlar)
        {
            Assert.Equal(kod, IsEmriDurum.Olustur(kod).Kod);
        }
    }

    [Fact]
    public void Olustur_returnsSameInstanceForSameCode()
    {
        Assert.Same(
            IsEmriDurum.Olustur(IsEmriDurumu.Hazir),
            IsEmriDurum.Olustur(IsEmriDurumu.Hazir));
    }

    [Theory]
    [MemberData(nameof(TumCiftler))]
    public void Karar_forResepsiyonAndTeknisyen_followsTable(IsEmriDurumu kaynak, IsEmriDurumu hedef)
    {
        var durum = IsEmriDurum.Olustur(kaynak);
        var izinliRol = TabloRolu(kaynak, hedef);

        foreach (var rol in new[] { R, T })
        {
            var beklenen = izinliRol switch
            {
                null => GecisKarari.Gecersiz,
                var r when r == rol => GecisKarari.Izinli,
                _ => GecisKarari.RolYetkisiYok,
            };

            Assert.Equal(beklenen, durum.Karar(hedef, rol));
        }
    }

    [Theory]
    [MemberData(nameof(TumCiftler))]
    public void Karar_forYonetici_allowsTableAndRequiresOverrideForRest(IsEmriDurumu kaynak, IsEmriDurumu hedef)
    {
        var durum = IsEmriDurum.Olustur(kaynak);
        var tanimli = TabloRolu(kaynak, hedef) is not null;

        var beklenen = (kaynak == hedef) switch
        {
            true => GecisKarari.Gecersiz,
            false when tanimli => GecisKarari.Izinli,
            _ => GecisKarari.YoneticiMudahalesiGerekli,
        };

        Assert.Equal(beklenen, durum.Karar(hedef, Rol.Yonetici));
    }

    [Fact]
    public void Karar_hazirToOnarimda_isNotDefinedAndNeedsManagerOverride()
    {
        var hazir = IsEmriDurum.Olustur(IsEmriDurumu.Hazir);

        Assert.Equal(GecisKarari.Gecersiz, hazir.Karar(IsEmriDurumu.Onarimda, Rol.Teknisyen));
        Assert.Equal(GecisKarari.YoneticiMudahalesiGerekli, hazir.Karar(IsEmriDurumu.Onarimda, Rol.Yonetici));
    }

    [Theory]
    [InlineData(IsEmriDurumu.Iptal, true)]
    [InlineData(IsEmriDurumu.Onarilamadi, true)]
    [InlineData(IsEmriDurumu.TeslimEdildi, true)]
    [InlineData(IsEmriDurumu.Beklemede, false)]
    [InlineData(IsEmriDurumu.Incelemede, false)]
    [InlineData(IsEmriDurumu.OnayBekliyor, false)]
    [InlineData(IsEmriDurumu.Onarimda, false)]
    [InlineData(IsEmriDurumu.ParcaBekliyor, false)]
    [InlineData(IsEmriDurumu.Hazir, false)]
    public void KapanisKilidiVarMi_isTrueOnlyForClosedStates(IsEmriDurumu kod, bool beklenen)
    {
        Assert.Equal(beklenen, IsEmriDurum.Olustur(kod).KapanisKilidiVarMi);
    }

    [Fact]
    public void TeslimEdildi_hasNoDefinedTransitions()
    {
        var teslim = IsEmriDurum.Olustur(IsEmriDurumu.TeslimEdildi);

        foreach (var hedef in TumDurumlar)
        {
            Assert.NotEqual(GecisKarari.Izinli, teslim.Karar(hedef, Rol.Resepsiyon));
            Assert.NotEqual(GecisKarari.Izinli, teslim.Karar(hedef, Rol.Teknisyen));
        }
    }
}
