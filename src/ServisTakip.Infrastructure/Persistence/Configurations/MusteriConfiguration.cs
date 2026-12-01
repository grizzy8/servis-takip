using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class MusteriConfiguration : IEntityTypeConfiguration<Musteri>
{
    public void Configure(EntityTypeBuilder<Musteri> builder)
    {
        builder.ToTable("Musteri");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.AdSoyad).HasMaxLength(AlanSinirlari.AdSoyad).IsRequired();
        builder.Property(m => m.Telefon).HasMaxLength(AlanSinirlari.Telefon).IsRequired();
        builder.Property(m => m.TelefonNorm).HasMaxLength(AlanSinirlari.Telefon).IsRequired();
        builder.Property(m => m.AramaAdi).HasMaxLength(AlanSinirlari.AdSoyad).IsRequired();
        builder.Property(m => m.Eposta).HasMaxLength(AlanSinirlari.Eposta);
        builder.Property(m => m.Not).HasMaxLength(AlanSinirlari.MusteriNotu);
        builder.Property(m => m.Aktif).IsRequired();
        builder.Property(m => m.Surum).IsRowVersion();

        // Benzersiz değil: tekrarda uyarı verilir (M3).
        builder.HasIndex(m => m.TelefonNorm);
        builder.HasIndex(m => m.AramaAdi);
    }
}
