using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class MusteriConfiguration : IEntityTypeConfiguration<Musteri>
{
    public void Configure(EntityTypeBuilder<Musteri> builder)
    {
        builder.ToTable("Musteri");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.AdSoyad).HasMaxLength(200).IsRequired();
        builder.Property(m => m.Telefon).HasMaxLength(40).IsRequired();
        builder.Property(m => m.TelefonNorm).HasMaxLength(40).IsRequired();
        builder.Property(m => m.AramaAdi).HasMaxLength(200).IsRequired();
        builder.Property(m => m.Eposta).HasMaxLength(254);
        builder.Property(m => m.Not).HasMaxLength(2000);
        builder.Property(m => m.Aktif).IsRequired();

        // Benzersiz değil: tekrarda uyarı verilir (M3).
        builder.HasIndex(m => m.TelefonNorm);
        builder.HasIndex(m => m.AramaAdi);
    }
}
