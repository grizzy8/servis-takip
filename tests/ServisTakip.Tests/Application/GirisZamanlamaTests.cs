using System.Diagnostics;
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

    [Fact]
    public async Task GirisYap_unknownUserAndWrongPassword_takeSimilarTime()
    {
        var (servis, _) = Kur();
        await servis.GirisYapAsync("ali", "yanlisParola99"); // JIT/ilk çağrı ısınması

        var bilinmeyen = await OrtancaMsAsync(() => servis.GirisYapAsync("yok.kisi", "yanlisParola99"));
        var yanlisParola = await OrtancaMsAsync(() => servis.GirisYapAsync("ali", "yanlisParola99"));

        Assert.True(
            bilinmeyen >= yanlisParola * 0.5,
            $"Bilinmeyen kullanıcı yolu çok hızlı: {bilinmeyen:F1} ms, yanlış parola: {yanlisParola:F1} ms.");
        Assert.True(
            bilinmeyen <= yanlisParola * 2.0,
            $"Bilinmeyen kullanıcı yolu çok yavaş: {bilinmeyen:F1} ms, yanlış parola: {yanlisParola:F1} ms.");
    }

    private static async Task<double> OrtancaMsAsync(Func<Task<GirisSonucu>> islem)
    {
        var sureler = new List<double>();
        for (var i = 0; i < 5; i++)
        {
            var olcer = Stopwatch.StartNew();
            await islem();
            sureler.Add(olcer.Elapsed.TotalMilliseconds);
        }

        sureler.Sort();
        return sureler[sureler.Count / 2];
    }
}
