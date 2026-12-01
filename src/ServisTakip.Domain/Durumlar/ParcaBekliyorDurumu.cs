using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class ParcaBekliyorDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.ParcaBekliyor;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>
        {
            [IsEmriDurumu.Onarimda] = Rol.Teknisyen,
            [IsEmriDurumu.Iptal] = Rol.Resepsiyon,
        };
}
