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

/// <summary>İş emri sorgu sahtesi: müşteri/durum/teknisyen filtresi ile sayfalamayı uygular (yeniden eskiye).</summary>
internal sealed class SahteIsEmriSorguDeposu : IIsEmriSorguDeposu
{
    public List<IsEmriListeHamSatiri> Satirlar { get; } = [];
    public IsEmriListeSorgusu? SonSorgu { get; private set; }
    public int SorguSayisi { get; private set; }
    public Func<IsEmriListeSorgusu, Task>? Oncesi { get; set; }
    public Dictionary<int, IsEmriDetayHam> Detaylar { get; } = [];
    public Func<int, Task>? DetayOncesi { get; set; }
    public int DetaySorguSayisi { get; private set; }

    public async Task<IsEmriDetayHam?> DetayGetirAsync(int isEmriId, CancellationToken ct = default)
    {
        DetaySorguSayisi++;
        if (DetayOncesi is not null)
        {
            await DetayOncesi(isEmriId);
        }

        return Detaylar.GetValueOrDefault(isEmriId);
    }

    public async Task<IsEmriHamSayfa> ListeleAsync(IsEmriListeSorgusu sorgu, CancellationToken ct = default)
    {
        SonSorgu = sorgu;
        SorguSayisi++;
        if (Oncesi is not null)
        {
            await Oncesi(sorgu);
        }

        var secilen = Satirlar
            .Where(s => sorgu.MusteriId is null || s.MusteriId == sorgu.MusteriId)
            .Where(s => sorgu.Durumlar is null || sorgu.Durumlar.Contains(s.Durum))
            .Where(s => sorgu.TeknisyenId is null || s.TeknisyenId == sorgu.TeknisyenId)
            .Where(s => !sorgu.SadeceAtanmamis || s.TeknisyenId is null)
            .OrderByDescending(s => s.Id)
            .ToList();
        return new IsEmriHamSayfa([.. secilen.Skip(sorgu.Atla).Take(sorgu.Al)], secilen.Count);
    }

    public IsEmriListeHamSatiri SatirEkle(
        int musteriId,
        string no,
        IsEmriDurumu durum = IsEmriDurumu.Beklemede,
        int? teknisyenId = null,
        string? teknisyenAd = null,
        int cihazId = 1)
    {
        var satir = new IsEmriListeHamSatiri(
            Id: Satirlar.Count + 1,
            IsEmriNo: no,
            Durum: durum,
            Sonuc: null,
            AcilisTarihi: new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
            TeslimTarihi: null,
            MusteriId: musteriId,
            MusteriAdSoyad: "x",
            CihazId: cihazId,
            CihazMarka: "Apple",
            CihazModel: "iPhone",
            TeknisyenId: teknisyenId,
            TeknisyenAdSoyad: teknisyenAd,
            MuayeneUcretiAlinir: false,
            MuayeneUcreti: 0m,
            ParcaToplami: 0m,
            HizmetToplami: 0m,
            KaporaVeNihai: 0m,
            Iade: 0m);
        Satirlar.Add(satir);
        return satir;
    }
}

/// <summary>İş emri deposu sahtesi: sıra numarası üretir, kayıtları bellekte tutar, garanti kalemlerini sözlükten verir.</summary>
internal sealed class BellekIsEmriDeposu : IIsEmriDeposu
{
    private long _sira;
    private int _sonId;

    public List<IsEmri> Liste { get; } = [];
    public Dictionary<int, List<GarantiKalemi>> Kalemler { get; } = [];
    public Exception? EklemeHatasi { get; set; }
    public Func<Task>? EklemeOncesi { get; set; }

    public IsEmri Tohumla(IsEmri isEmri)
    {
        TestYardimcilari.IdAta(isEmri, ++_sonId);
        Liste.Add(isEmri);
        return isEmri;
    }

    public Task<IsEmri?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(Liste.FirstOrDefault(i => i.Id == id));

    public Task<IReadOnlyList<IsEmri>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<IsEmri>>([.. Liste]);

    public async Task<IsEmri> AddAsync(IsEmri varlik, CancellationToken ct = default)
    {
        if (EklemeOncesi is not null)
        {
            await EklemeOncesi();
        }

        return EklemeHatasi is { } hata ? throw hata : Tohumla(varlik);
    }

    public Task UpdateAsync(IsEmri varlik, CancellationToken ct = default) => Task.CompletedTask;

    public Task<long> SiradakiNumaraAsync(CancellationToken ct = default) => Task.FromResult(++_sira);

    public Task<IReadOnlyList<GarantiKalemi>> GarantiKalemleriAsync(int isEmriId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<GarantiKalemi>>(Kalemler.GetValueOrDefault(isEmriId) ?? []);
}
