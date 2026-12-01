using ServisTakip.Application.Kimlik;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Kimlik;

namespace ServisTakip.Tests.Application;

/// <summary>
/// Gerçek BCrypt ile: bilinmeyen kullanıcı yolu da gerçek bir bcrypt hesabı yapmalı; aksi hâlde süre farkı kullanıcı adının
/// var olup olmadığını ele verir (K1, K4). Maliyet 10: testi hızlı tutar, davranışı değiştirmez.
/// </summary>
public class GirisZamanlamaTests
{
    private const int Maliyet = 10;

    private sealed class IzleyenOzetleyici(IParolaOzetleyici gercek) : IParolaOzetleyici
    {
        public List<string> DogrulananOzetler { get; } = [];

        public string Ozetle(string parola) => gercek.Ozetle(parola);

        public bool Dogrula(string parola, string ozet)
        {
            DogrulananOzetler.Add(ozet);
            return gercek.Dogrula(parola, ozet);
        }
    }

    private sealed class Depo(Kullanici? kullanici) : IKullaniciDeposu
    {
        public Task<Kullanici?> IdIleBulAsync(int id, CancellationToken ct = default) => Task.FromResult(kullanici);

        public Task<Kullanici?> KullaniciAdiylaBulAsync(string kullaniciAdi, CancellationToken ct = default) =>
            Task.FromResult(kullanici is not null && kullanici.KullaniciAdi == kullaniciAdi ? kullanici : null);
    }

    private static (GirisServisi Servis, IzleyenOzetleyici Ozetleyici) Kur()
    {
        var ozetleyici = new IzleyenOzetleyici(new BCryptParolaOzetleyici(Maliyet));
        var ali = new Kullanici("ali", ozetleyici.Ozetle("dogruParola1"), "Ali Veli", Rol.Teknisyen);
        return (new GirisServisi(new Depo(ali), ozetleyici), ozetleyici);
    }

    [Fact]
    public async Task GirisYap_unknownUser_verifiesAgainstAParsableRealBcryptHash()
    {
        var (servis, ozetleyici) = Kur();
        ozetleyici.DogrulananOzetler.Clear();

        await servis.GirisYapAsync("yok.kisi", "herhangiParola1");

        var ozet = Assert.Single(ozetleyici.DogrulananOzetler);
        Assert.Equal(60, ozet.Length);
        // Geçerli bir bcrypt özeti ayrıştırılabilir: hata fırlatmaz (yanlış parola için yalnızca false döner).
        var hata = Record.Exception(() => BCrypt.Net.BCrypt.EnhancedVerify("x", ozet));
        Assert.Null(hata);
        Assert.StartsWith($"$2a${Maliyet:D2}$", ozet);
    }
}
