using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class HizmetKalemiConfiguration : IEntityTypeConfiguration<HizmetKalemi>
{
    public void Configure(EntityTypeBuilder<HizmetKalemi> builder)
    {
        builder.ToTable("HizmetKalemi", t =>
        {
            t.HasCheckConstraint("CK_HizmetKalemi_VarsayilanUcret", "\"VarsayilanUcret\" >= 0");
            t.HasCheckConstraint("CK_HizmetKalemi_VarsayilanGarantiGun", "\"VarsayilanGarantiGun\" >= 0");
        });

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Ad).HasMaxLength(AlanSinirlari.HizmetAdi).IsRequired();
        builder.Property(h => h.VarsayilanUcret).HasPrecision(12, 2).IsRequired();
        builder.Property(h => h.Surum).IsRowVersion();
    }
}
