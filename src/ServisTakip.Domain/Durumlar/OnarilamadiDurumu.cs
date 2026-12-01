using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class OnarilamadiDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.Onarilamadi;

    public override bool KapanisKilidiVarMi => true;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>
        {
            [IsEmriDurumu.TeslimEdildi] = Rol.Resepsiyon,
        };
}
