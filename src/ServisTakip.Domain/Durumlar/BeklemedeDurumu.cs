using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class BeklemedeDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.Beklemede;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>
        {
            [IsEmriDurumu.Incelemede] = Rol.Teknisyen,
            [IsEmriDurumu.Iptal] = Rol.Resepsiyon,
        };
}
