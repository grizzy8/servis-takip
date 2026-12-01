using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class HazirDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.Hazir;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>
        {
            [IsEmriDurumu.TeslimEdildi] = Rol.Resepsiyon,
        };
}
