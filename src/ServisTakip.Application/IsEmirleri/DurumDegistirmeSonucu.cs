using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.IsEmirleri;

/// <summary>
/// Durum geçişinin sonucu. Geçiş her zaman uygulanmıştır; <see cref="Uyarilar"/> kullanıcının bilmesi gereken,
/// geçişi engellemeyen durumlardır (örn. İptal'de stoktan düşülmüş parçalar). Arayüz bunları geçiş sonrası gösterir.
/// </summary>
public sealed record DurumDegistirmeSonucu(IsEmri IsEmri, IReadOnlyList<string> Uyarilar);
