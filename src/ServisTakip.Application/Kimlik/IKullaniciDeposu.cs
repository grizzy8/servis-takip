using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Kimlik;

public interface IKullaniciDeposu
{
    Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken ct = default);
}
