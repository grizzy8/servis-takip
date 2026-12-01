using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Kimlik;

public interface IKullaniciDeposu
{
    Task<Kullanici?> IdIleBulAsync(int id, CancellationToken ct = default);

    Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken ct = default);
}
