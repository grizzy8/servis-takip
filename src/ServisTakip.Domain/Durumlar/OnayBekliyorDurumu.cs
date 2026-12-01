using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class OnayBekliyorDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.OnayBekliyor;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>
        {
            [IsEmriDurumu.Onarimda] = Rol.Resepsiyon,
            [IsEmriDurumu.Iptal] = Rol.Resepsiyon,
        };
}
