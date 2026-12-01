using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// Satırı kilitlenmiş iş emri ve bakiye hesabı için gereken alt kayıtları. Yalnızca
/// <see cref="IKilitliIsEmriCalistirici"/> işlemi sürerken geçerlidir; üzerinde yapılan değişiklikler işlem
/// bitince tek transaction'da yazılır.
/// </summary>
public sealed record KilitliIsEmri(
    IsEmri IsEmri,
    IReadOnlyList<KullanilanParca> Parcalar,
    IReadOnlyList<IsEmriHizmeti> Hizmetler,
    IReadOnlyList<Odeme> Odemeler);
