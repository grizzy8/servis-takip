using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class KullanilanParcaConfiguration : IEntityTypeConfiguration<KullanilanParca>
{
    public void Configure(EntityTypeBuilder<KullanilanParca> builder)
    {
        builder.ToTable("KullanilanParca", t =>
        {
            t.HasCheckConstraint("CK_KullanilanParca_Adet", "\"Adet\" > 0");
            t.HasCheckConstraint("CK_KullanilanParca_BirimFiyat", "\"BirimFiyat\" >= 0");
            t.HasCheckConstraint("CK_KullanilanParca_GarantiGun", "\"GarantiGun\" >= 0");
        });

        builder.HasKey(k => k.Id);
        builder.Property(k => k.BirimFiyat).HasPrecision(12, 2).IsRequired();
        builder.Property(k => k.EklenmeTarihi).HasColumnType("timestamp with time zone").IsRequired();

        // Satır silinebilir (P4), ama iş emri ve parça silinmez: Restrict.
        builder.HasOne<IsEmri>().WithMany().HasForeignKey(k => k.IsEmriId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Parca>().WithMany().HasForeignKey(k => k.ParcaId).OnDelete(DeleteBehavior.Restrict);
    }
}
