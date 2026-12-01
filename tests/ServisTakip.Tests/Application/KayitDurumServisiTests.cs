using ServisTakip.Application.Cihazlar;
using ServisTakip.Application.Kimlik;
using ServisTakip.Application.Musteriler;
using ServisTakip.Application.Yonetim;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;
using static ServisTakip.Tests.TestYardimcilari;

namespace ServisTakip.Tests.Application;

public class KayitDurumServisiTests
{
    private static readonly Oturum Resepsiyon = new(5, "resp", "R", Rol.Resepsiyon);
    private static readonly Oturum Yonetici = new(1, "admin", "A", Rol.Yonetici);
    private static readonly Oturum Teknisyen = new(7, "tek", "T", Rol.Teknisyen);

    private sealed class MusteriDeposu(Musteri musteri) : IMusteriDeposu
    {
        public int Guncelleme { get; private set; }
        public Task<Musteri?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(id == musteri.Id ? musteri : null);
        public Task<IReadOnlyList<Musteri>> ListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Musteri> AddAsync(Musteri varlik, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateAsync(Musteri varlik, CancellationToken ct = default) { Guncelleme++; return Task.CompletedTask; }
        public Task<IReadOnlyList<Musteri>> TelefonlaBulAsync(string telefonNorm, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Musteri>> AraAsync(MusteriAramaSorgusu? sorgu, bool yalnizcaAktif, int enCok, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class CihazDeposu(Cihaz cihaz) : ICihazDeposu
    {
        public Task<Cihaz?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(id == cihaz.Id ? cihaz : null);
        public Task<IReadOnlyList<Cihaz>> ListAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Cihaz> AddAsync(Cihaz varlik, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateAsync(Cihaz varlik, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<Cihaz>> TekrarBulAsync(string? imei1, string? imei2, string? seriNo, int? haricCihazId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Cihaz>> MusteriCihazlariAsync(int musteriId, bool yalnizcaAktif, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static (KayitDurumServisi Servis, Musteri Musteri, Cihaz Cihaz, SahteAcikIsEmriSorgusu Acik) Kur()
    {
        var musteri = new Musteri("Ali Veli", "5321112233");
        IdAta(musteri, 10);
        var cihaz = new Bilgisayar(10, "Lenovo", "T14");
        IdAta(cihaz, 20);
        var acik = new SahteAcikIsEmriSorgusu();
        return (new KayitDurumServisi(new MusteriDeposu(musteri), new CihazDeposu(cihaz), acik), musteri, cihaz, acik);
    }

    [Fact]
    public async Task MusteriPasiflestir_withoutOpenOrders_works_andReactivationWorks()
    {
        var (servis, musteri, _, _) = Kur();

        await servis.MusteriPasiflestirAsync(10, Resepsiyon);
        Assert.False(musteri.Aktif);

        await servis.MusteriAktiflestirAsync(10, Yonetici);
        Assert.True(musteri.Aktif);
    }

    [Fact]
    public async Task MusteriPasiflestir_withOpenOrders_isBlockedWithCount()
    {
        var (servis, musteri, _, acik) = Kur();
        acik.Musteri[10] = 3;

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.MusteriPasiflestirAsync(10, Yonetici));

        Assert.Contains("3 açık iş emri", hata.Message);
        Assert.True(musteri.Aktif);
    }

    [Fact]
    public async Task CihazPasiflestir_withOpenOrders_isBlocked_otherwiseWorks()
    {
        var (servis, _, cihaz, acik) = Kur();
        acik.Cihaz[20] = 1;

        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.CihazPasiflestirAsync(20, Resepsiyon));
        Assert.True(cihaz.Aktif);

        acik.Cihaz[20] = 0;
        await servis.CihazPasiflestirAsync(20, Resepsiyon);
        Assert.False(cihaz.Aktif);
        await servis.CihazAktiflestirAsync(20, Resepsiyon);
        Assert.True(cihaz.Aktif);
    }

    [Fact]
    public async Task Technician_isRefused_andUnknownRecordsReportNotFound()
    {
        var (servis, musteri, cihaz, _) = Kur();

        var hata = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.MusteriPasiflestirAsync(10, Teknisyen));
        await Assert.ThrowsAsync<DomainKuraliException>(() => servis.CihazPasiflestirAsync(20, Teknisyen));
        Assert.Contains("Resepsiyon veya Yönetici", hata.Message);
        Assert.True(musteri.Aktif);
        Assert.True(cihaz.Aktif);

        var yok = await Assert.ThrowsAsync<DomainKuraliException>(() => servis.MusteriPasiflestirAsync(404, Yonetici));
        Assert.Contains("bulunamadı", yok.Message);
    }
}
