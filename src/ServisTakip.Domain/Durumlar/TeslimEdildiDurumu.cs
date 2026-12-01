using ServisTakip.Domain.Enums;

namespace ServisTakip.Domain.Durumlar;

internal sealed class TeslimEdildiDurumu : IsEmriDurum
{
    public override IsEmriDurumu Kod => IsEmriDurumu.TeslimEdildi;

    public override bool KapanisKilidiVarMi => true;

    private protected override IReadOnlyDictionary<IsEmriDurumu, Rol> IzinliGecisler { get; } =
        new Dictionary<IsEmriDurumu, Rol>();
}
