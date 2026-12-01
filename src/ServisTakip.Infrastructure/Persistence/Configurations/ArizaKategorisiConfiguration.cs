using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class ArizaKategorisiConfiguration : IEntityTypeConfiguration<ArizaKategorisi>
{
    public void Configure(EntityTypeBuilder<ArizaKategorisi> builder)
    {
        builder.ToTable("ArizaKategorisi", t =>
            t.HasCheckConstraint("CK_ArizaKategorisi_TahminiSureSaat", "\"TahminiSureSaat\" > 0"));

        builder.HasKey(k => k.Id);
        builder.Property(k => k.Ad).HasMaxLength(AlanSinirlari.KategoriAdi).IsRequired();
        builder.Property(k => k.TahminiSureSaat).IsRequired();
        builder.Property(k => k.Aktif).IsRequired();

        builder.HasIndex(k => k.Ad).IsUnique();
    }
}
