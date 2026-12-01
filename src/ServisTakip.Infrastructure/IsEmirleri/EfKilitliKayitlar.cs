using Microsoft.EntityFrameworkCore;
using ServisTakip.Application.IsEmirleri;
using ServisTakip.Domain.Varliklar;
using ServisTakip.Infrastructure.Persistence;

namespace ServisTakip.Infrastructure.IsEmirleri;

/// <summary>Kilitli iş emri transaction'ının bağlamı üzerinde çalışan yazma işlemleri.</summary>
internal sealed class EfKilitliKayitlar(ServisTakipDbContext baglam) : IKilitliKayitlar
{
    public Parca? ParcaKilitleVeGetir(int parcaId)
    {
        baglam.Database.ExecuteSqlInterpolated($"SELECT \"Id\" FROM \"Parca\" WHERE \"Id\" = {parcaId} FOR UPDATE");
        return baglam.Parcalar.AsNoTracking().SingleOrDefault(p => p.Id == parcaId);
    }

    public bool StokDus(int parcaId, int adet) =>
        baglam.Parcalar
            .Where(p => p.Id == parcaId && p.StokMiktari >= adet)
            .ExecuteUpdate(s => s.SetProperty(p => p.StokMiktari, p => p.StokMiktari - adet)) > 0;

    public void StokArttir(int parcaId, int adet) =>
        baglam.Parcalar
            .Where(p => p.Id == parcaId)
            .ExecuteUpdate(s => s.SetProperty(p => p.StokMiktari, p => p.StokMiktari + adet));

    public void Ekle(KullanilanParca satir) => baglam.KullanilanParcalar.Add(satir);

    public void Ekle(StokHareketi hareket) => baglam.StokHareketleri.Add(hareket);

    public void Kaldir(KullanilanParca satir) => baglam.KullanilanParcalar.Remove(satir);

    public HizmetKalemi? HizmetKalemiGetir(int hizmetKalemiId) =>
        baglam.HizmetKalemleri.AsNoTracking().SingleOrDefault(h => h.Id == hizmetKalemiId);

    public void Ekle(IsEmriHizmeti satir) => baglam.IsEmriHizmetleri.Add(satir);

    public void Kaldir(IsEmriHizmeti satir) => baglam.IsEmriHizmetleri.Remove(satir);

    public void Ekle(Odeme odeme) => baglam.Odemeler.Add(odeme);
}
