using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Musteriler;

/// <summary>
/// Ekleme/güncelleme sonucu. Aynı telefonlu başka müşteri varsa ve kullanıcı onaylamadıysa kayıt yapılmaz;
/// arayüz <see cref="AyniTelefonluMusteriler"/> ile uyarı gösterir, onay gelirse işlemi onaylı tekrarlar (M3).
/// </summary>
public sealed record MusteriKayitSonucu(Musteri? Musteri, IReadOnlyList<Musteri> AyniTelefonluMusteriler)
{
    public bool Kaydedildi => Musteri is not null;
}
