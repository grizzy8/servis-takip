using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class IncelemedeDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.Incelemede;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>
        {
            [IsEmriDurumu.OnayBekliyor] = Rol.Teknisyen,
            [IsEmriDurumu.Onarilamadi] = Rol.Teknisyen,
            [IsEmriDurumu.Iptal] = Rol.Resepsiyon,
        };
}
