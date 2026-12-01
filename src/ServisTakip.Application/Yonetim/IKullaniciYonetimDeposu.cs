using ServisTakip.Application.Depolar;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Application.Yonetim;

public interface IKullaniciYonetimDeposu : IRepository<Kullanici>
{
    /// <param name="kullaniciAdi">Küçük harfe çevrilmiş kullanıcı adı.</param>
    Task<bool> KullaniciAdiVarMiAsync(string kullaniciAdi, CancellationToken ct = default);

    Task<int> AktifYoneticiSayisiAsync(CancellationToken ct = default);
}
