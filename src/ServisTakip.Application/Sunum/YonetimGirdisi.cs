namespace ServisTakip.Application.Sunum;

/// <summary>
/// Girdi penceresindeki bir alanın türü. Görünüm, alan türüne göre şu değeri döner: metin türleri için <c>string</c>
/// (boşsa ""), <see cref="Tamsayi"/> için <c>int</c>, <see cref="Ondalik"/> için <c>decimal</c>, <see cref="Secim"/> için
/// seçilen sıra (<c>int</c>, seçim yoksa -1).
/// </summary>
public enum AlanTuru
{
    Metin,
    CokSatirliMetin,
    Parola,
    Tamsayi,
    Ondalik,
    Secim,
}

/// <param name="Baslangic">Alanın ilk değeri (düzenlemede mevcut değer); <paramref name="Tur"/>'un döndüğü türde olmalıdır.</param>
/// <param name="Secenekler">Yalnızca <see cref="AlanTuru.Secim"/> için.</param>
public sealed record AlanTanimi(string Etiket, AlanTuru Tur, object? Baslangic = null, IReadOnlyList<string>? Secenekler = null);

/// <summary>Yönetim türü sayfaların en küçük ortak sözleşmesi: meşgul göstergesi ve hata iletisi.</summary>
public interface IHataGosteren
{
    bool Mesgul { set; }

    void HataGoster(string mesaj);
}

/// <summary>Yönetim sayfalarının ortak sözleşmesi: tek bir genel girdi penceresi ve onay/hata iletileri.</summary>
public interface IYonetimGorunumu : IHataGosteren
{
    bool PasifleriGoster { get; }

    bool OnayIste(string soru);

    /// <summary>
    /// Alanları içeren bir pencere açar; kullanıcı tamam derse değerleri alan sırasıyla döner, vazgeçerse <c>null</c>.
    /// Doğrulama görünümde yapılmaz: kurallar servis ve domain'dedir, sonuç presenter'da gösterilir.
    /// </summary>
    IReadOnlyList<object?>? GirdiIste(string baslik, IReadOnlyList<AlanTanimi> alanlar);
}
