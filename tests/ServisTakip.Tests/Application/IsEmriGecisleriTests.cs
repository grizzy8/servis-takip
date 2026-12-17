using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain.Enums;

namespace ServisTakip.Tests.Application;

public class IsEmriGecisleriTests
{
    private static string[] Adlar(IEnumerable<GecisSecenegi> s) => [.. s.Select(x => (x.YoneticiMudahalesi ? "!" : "") + x.Hedef)];

    [Fact]
    public void Technician_fromPending_canOnlyStartInspection() =>
        Assert.Equal(["Incelemede"], Adlar(IsEmriGecisleri.Hedefler(IsEmriDurumu.Beklemede, Rol.Teknisyen)));

    [Fact]
    public void Technician_fromInRepair_hasFourTargetsAndNotCancel() =>
        Assert.Equal(
            ["Hazir", "ParcaBekliyor", "OnayBekliyor", "Onarilamadi"],
            Adlar(IsEmriGecisleri.Hedefler(IsEmriDurumu.Onarimda, Rol.Teknisyen)).OrderBy(x => x == "Hazir" ? 0 : x == "ParcaBekliyor" ? 1 : x == "OnayBekliyor" ? 2 : 3));

    [Fact]
    public void Receptionist_fromPending_canOnlyCancel() =>
        Assert.Equal(["Iptal"], Adlar(IsEmriGecisleri.Hedefler(IsEmriDurumu.Beklemede, Rol.Resepsiyon)));

    [Fact]
    public void Receptionist_fromReady_canDeliver() =>
        Assert.Equal(["TeslimEdildi"], Adlar(IsEmriGecisleri.Hedefler(IsEmriDurumu.Hazir, Rol.Resepsiyon)));

    [Fact]
    public void Receptionist_fromWaitingApproval_canApproveRepairOrCancel() =>
        Assert.Equal(["Iptal", "Onarimda"], Adlar(IsEmriGecisleri.Hedefler(IsEmriDurumu.OnayBekliyor, Rol.Resepsiyon)).OrderBy(x => x));

    [Fact]
    public void Manager_fromPending_hasDefinedFirstThenInterventions()
    {
        var hedefler = IsEmriGecisleri.Hedefler(IsEmriDurumu.Beklemede, Rol.Yonetici);

        Assert.Equal(["Incelemede", "Iptal"], Adlar(hedefler.Where(h => !h.YoneticiMudahalesi)).OrderBy(x => x));
        Assert.Equal(6, hedefler.Count(h => h.YoneticiMudahalesi));
        Assert.True(hedefler.TakeWhile(h => !h.YoneticiMudahalesi).Count() == 2, "tanımlı geçişler önce gelmeli");
        Assert.DoesNotContain(hedefler, h => h.Hedef == IsEmriDurumu.Beklemede);
    }

    [Fact]
    public void Delivered_nonManagerHasNoTargets_managerCanReopenWithIntervention()
    {
        Assert.Empty(IsEmriGecisleri.Hedefler(IsEmriDurumu.TeslimEdildi, Rol.Resepsiyon));
        Assert.Empty(IsEmriGecisleri.Hedefler(IsEmriDurumu.TeslimEdildi, Rol.Teknisyen));

        var yonetici = IsEmriGecisleri.Hedefler(IsEmriDurumu.TeslimEdildi, Rol.Yonetici);
        Assert.Equal(8, yonetici.Count);
        Assert.All(yonetici, h => Assert.True(h.YoneticiMudahalesi));
    }
}
