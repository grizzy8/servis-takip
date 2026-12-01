using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

internal sealed class SahteAcikIsEmriSorgusu : IAcikIsEmriSorgusu
{
    public Dictionary<int, int> Teknisyen { get; } = [];
    public Dictionary<int, int> Musteri { get; } = [];
    public Dictionary<int, int> Cihaz { get; } = [];

    public Task<int> TeknisyeninAsync(int id, CancellationToken ct = default) => Task.FromResult(Teknisyen.GetValueOrDefault(id));
    public Task<int> MusterininAsync(int id, CancellationToken ct = default) => Task.FromResult(Musteri.GetValueOrDefault(id));
    public Task<int> CihazinAsync(int id, CancellationToken ct = default) => Task.FromResult(Cihaz.GetValueOrDefault(id));
}

internal sealed class SahteOzetleyici : IParolaOzetleyici
{
    public string Ozetle(string parola) => "H:" + parola;
    public bool Dogrula(string parola, string ozet) => ozet == "H:" + parola;
}

internal sealed class SahteKullaniciYonetimDeposu : IKullaniciYonetimDeposu
{
    private readonly List<Kullanici> _liste = [];
    private int _sonId;

    public Kullanici Tohumla(string ad, Rol rol, bool aktif = true)
    {
        var k = new Kullanici(ad, "H:x", ad, rol);
        if (!aktif) { k.Pasiflestir(); }
        IdAta(k, ++_sonId);
        _liste.Add(k);
        return k;
    }

    public int GuncellemeSayisi { get; private set; }

    public Task<Kullanici?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(_liste.SingleOrDefault(k => k.Id == id));
    public Task<IReadOnlyList<Kullanici>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Kullanici>>([.. _liste]);

    public Task<Kullanici> AddAsync(Kullanici varlik, CancellationToken ct = default)
    {
        IdAta(varlik, ++_sonId);
        _liste.Add(varlik);
        return Task.FromResult(varlik);
    }

    public Task UpdateAsync(Kullanici varlik, CancellationToken ct = default)
    {
        GuncellemeSayisi++;
        return Task.CompletedTask;
    }

    public Task<bool> KullaniciAdiVarMiAsync(string kullaniciAdi, CancellationToken ct = default) =>
        Task.FromResult(_liste.Any(k => k.KullaniciAdi == kullaniciAdi));

    public Task<int> AktifYoneticiSayisiAsync(CancellationToken ct = default) =>
        Task.FromResult(_liste.Count(k => k.Aktif && k.Rol == Rol.Yonetici));
}
