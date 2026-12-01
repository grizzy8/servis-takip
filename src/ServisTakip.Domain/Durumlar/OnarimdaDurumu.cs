using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class OnarimdaDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.Onarimda;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>
        {
            [IsEmriDurumu.Hazir] = Rol.Teknisyen,
            [IsEmriDurumu.ParcaBekliyor] = Rol.Teknisyen,
            [IsEmriDurumu.OnayBekliyor] = Rol.Teknisyen,
            [IsEmriDurumu.Onarilamadi] = Rol.Teknisyen,
            [IsEmriDurumu.Iptal] = Rol.Resepsiyon,
        };
}
