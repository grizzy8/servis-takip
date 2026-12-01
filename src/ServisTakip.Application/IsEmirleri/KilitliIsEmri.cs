using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// Satırı kilitlenmiş iş emri ve alt kayıtları. Yalnızca <see cref="IKilitliIsEmriCalistirici"/> işlemi
/// sürerken geçerlidir; üzerinde yapılan değişiklikler işlem bitince tek transaction'da yazılır.
/// </summary>
public sealed class KilitliIsEmri(
    IsEmri isEmri,
    IReadOnlyList<KullanilanParca> parcalar,
    IReadOnlyList<IsEmriHizmeti> hizmetler,
    IReadOnlyList<Odeme> odemeler,
    IKilitliKayitlar? kayitlar = null)
{
    public IsEmri IsEmri { get; } = isEmri;

    public IReadOnlyList<KullanilanParca> Parcalar { get; } = parcalar;

    public IReadOnlyList<IsEmriHizmeti> Hizmetler { get; } = hizmetler;

    public IReadOnlyList<Odeme> Odemeler { get; } = odemeler;

    /// <summary>Kilit altında yazma işlemleri; yalnızca gerçek çalıştırıcı sağlar.</summary>
    public IKilitliKayitlar Kayitlar =>
        kayitlar ?? throw new InvalidOperationException("Bu kilitli iş emri yazma işlemlerini desteklemiyor.");
}
