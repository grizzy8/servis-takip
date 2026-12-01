namespace ServisTakip.Infrastructure.Tohum;

/// <summary>Seed'in ilk yönetici bakımından sonucu; arayüz bunu kullanıcıya görünür biçimde bildirir.</summary>
public enum TohumSonucu
{
    /// <summary>Kategoriler hazır; kullanıcı tablosunda en az bir kullanıcı var (önceden vardı ya da yeni oluşturuldu).</summary>
    Tamam,

    /// <summary>Tablo boş ama ilk yönetici için kullanıcı adı/parola yapılandırılmamış ya da geçersiz.</summary>
    YoneticiYapilandirmasiEksik,

    /// <summary>Yapılandırma var ama ilk yönetici oluşturulamadı (kural ya da veritabanı hatası); ayrıntı günlükte.</summary>
    IlkYoneticiOlusturulamadi,
}
