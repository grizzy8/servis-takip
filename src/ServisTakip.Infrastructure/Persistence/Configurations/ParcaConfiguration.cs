using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class ParcaConfiguration : IEntityTypeConfiguration<Parca>
{
    public void Configure(EntityTypeBuilder<Parca> builder)
    {
        builder.ToTable("Parca", t =>
        {
            t.HasCheckConstraint("CK_Parca_StokMiktari", "\"StokMiktari\" >= 0");
            t.HasCheckConstraint("CK_Parca_BirimFiyat", "\"BirimFiyat\" >= 0");
            t.HasCheckConstraint("CK_Parca_KritikStokEsigi", "\"KritikStokEsigi\" >= 0");
            t.HasCheckConstraint("CK_Parca_VarsayilanGarantiGun", "\"VarsayilanGarantiGun\" >= 0");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Ad).HasMaxLength(200).IsRequired();
        builder.Property(p => p.ParcaTuru).HasMaxLength(64).IsRequired();
        builder.Property(p => p.UyumluModelNotu).HasMaxLength(500);
        builder.Property(p => p.BirimFiyat).HasPrecision(12, 2).IsRequired();
        builder.Property(p => p.Surum).IsRowVersion();
    }
}
