using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Application.Musteriler;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application.Sunum;

/// <summary>Sunum testleri için bellek içi müşteri deposu. <see cref="TelefonlaBulOncesi"/> ile işlem yarıda tutulabilir.</summary>
internal sealed class BellekMusteriDeposu : IMusteriDeposu
{
    private int _sonId;

    public List<Musteri> Liste { get; } = [];
    public Func<Task>? TelefonlaBulOncesi { get; set; }
    public Func<Task>? AramaOncesi { get; set; }
    public Exception? AramaHatasi { get; set; }

    public Musteri Tohumla(string ad, string telefon, bool aktif = true)
    {
        var musteri = new Musteri(ad, telefon);
        IdAta(musteri, ++_sonId);
        if (!aktif)
        {
            musteri.Pasiflestir();
        }

        Liste.Add(musteri);
        return musteri;
    }

    public Task<Musteri?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.FirstOrDefault(m => m.Id == id));

    public Task<IReadOnlyList<Musteri>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Musteri>>([.. Liste]);

    public Task<Musteri> AddAsync(Musteri varlik, CancellationToken ct = default)
    {
        IdAta(varlik, ++_sonId);
        Liste.Add(varlik);
        return Task.FromResult(varlik);
    }

    public Task UpdateAsync(Musteri varlik, CancellationToken ct = default) => Task.CompletedTask;

    public async Task<IReadOnlyList<Musteri>> TelefonlaBulAsync(string telefonNorm, CancellationToken ct = default)
    {
        if (TelefonlaBulOncesi is not null)
        {
            await TelefonlaBulOncesi();
        }

        return [.. Liste.Where(m => m.TelefonNorm == telefonNorm)];
    }

    public async Task<IReadOnlyList<Musteri>> AraAsync(MusteriAramaSorgusu sorgu, bool yalnizcaAktif, int enCok, CancellationToken ct = default)
    {
        if (AramaOncesi is not null)
        {
            await AramaOncesi();
        }

        if (AramaHatasi is not null)
        {
            throw AramaHatasi;
        }

        var sonuc = Liste
            .Where(m => !yalnizcaAktif || m.Aktif)
            .Where(m => sorgu.Tur switch
            {
                MusteriAramaTuru.Ad => m.AramaAdi.Contains(sorgu.Deger, StringComparison.Ordinal),
                MusteriAramaTuru.Telefon => m.TelefonNorm.Contains(sorgu.Deger, StringComparison.Ordinal),
                _ => true,
            })
            .OrderBy(m => m.AramaAdi, StringComparer.Ordinal)
            .Take(enCok)
            .ToList();
        return sonuc;
    }
}

internal sealed class BellekCihazDeposu : ICihazDeposu
{
    private int _sonId;

    public List<Cihaz> Liste { get; } = [];
    public Func<Task>? TekrarBulOncesi { get; set; }
    public Func<int, Task>? MusteriCihazlariOncesi { get; set; }

    public T Tohumla<T>(T cihaz, bool aktif = true)
        where T : Cihaz
    {
        IdAta(cihaz, ++_sonId);
        if (!aktif)
        {
            cihaz.Pasiflestir();
        }

        Liste.Add(cihaz);
        return cihaz;
    }

    public Task<Cihaz?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<Cihaz>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Cihaz>>([.. Liste]);

    public Task<Cihaz> AddAsync(Cihaz varlik, CancellationToken ct = default)
    {
        IdAta(varlik, ++_sonId);
        Liste.Add(varlik);
        return Task.FromResult(varlik);
    }

    public Task UpdateAsync(Cihaz varlik, CancellationToken ct = default) => Task.CompletedTask;

    public async Task<IReadOnlyList<Cihaz>> TekrarBulAsync(string? imei1, string? imei2, string? seriNo, int? haricCihazId, CancellationToken ct = default)
    {
        if (TekrarBulOncesi is not null)
        {
            await TekrarBulOncesi();
        }

        var imeiler = new[] { imei1, imei2 }.Where(i => i is not null).ToList();
        return
        [
            .. Liste.Where(c => c.Id != haricCihazId &&
                ((seriNo is not null && c.SeriNo == seriNo) ||
                 (c is Telefon t && imeiler.Any(i => i == t.Imei1 || i == t.Imei2)))),
        ];
    }

    public async Task<IReadOnlyList<Cihaz>> MusteriCihazlariAsync(int musteriId, bool yalnizcaAktif, CancellationToken ct = default)
    {
        if (MusteriCihazlariOncesi is not null)
        {
            await MusteriCihazlariOncesi(musteriId);
        }

        return [.. Liste.Where(c => c.MusteriId == musteriId && (!yalnizcaAktif || c.Aktif))];
    }
}

/// <summary>İş emri geçmişi için sahte sorgu deposu; yalnızca istenen müşterinin satırlarını döner.</summary>
internal sealed class SahteIsEmriSorguDeposu : IIsEmriSorguDeposu
{
    public List<IsEmriListeHamSatiri> Satirlar { get; } = [];
    public IsEmriListeSorgusu? SonSorgu { get; private set; }

    public Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default)
    {
        SonSorgu = sorgu;
        var secilen = Satirlar.Where(s => sorgu.MusteriId is null || s.MusteriId == sorgu.MusteriId).ToList();
        return Task.FromResult(new IsEmriHamSayfa(secilen, secilen.Count));
    }

    public void SatirEkle(int musteriId, string no, IsEmriDurumu durum = IsEmriDurumu.Beklemede) =>
        Satirlar.Add(new IsEmriListeHamSatiri(
            Id: Satirlar.Count + 1,
            IsEmriNo: no,
            Durum: durum,
            Sonuc: null,
            AcilisTarihi: new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
            TeslimTarihi: null,
            MusteriId: musteriId,
            MusteriAdSoyad: "x",
            CihazId: 1,
            CihazMarka: "Apple",
            CihazModel: "iPhone",
            TeknisyenId: null,
            TeknisyenAdSoyad: null,
            MuayeneUcretiAlinir: false,
            MuayeneUcreti: 0m,
            ParcaToplami: 0m,
            HizmetToplami: 0m,
            KaporaVeNihai: 0m,
            Iade: 0m));
}
