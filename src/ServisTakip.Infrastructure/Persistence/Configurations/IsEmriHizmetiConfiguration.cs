using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class IsEmriHizmetiConfiguration : IEntityTypeConfiguration<IsEmriHizmeti>
{
    public void Configure(EntityTypeBuilder<IsEmriHizmeti> builder)
    {
        builder.ToTable("IsEmriHizmeti", t =>
        {
            t.HasCheckConstraint("CK_IsEmriHizmeti_Ucret", "\"Ucret\" >= 0");
            t.HasCheckConstraint("CK_IsEmriHizmeti_GarantiGun", "\"GarantiGun\" >= 0");
        });

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Ucret).HasPrecision(12, 2).IsRequired();
        builder.Property(h => h.EklenmeTarihi).HasColumnType("timestamp with time zone").IsRequired();

        builder.HasOne<IsEmri>().WithMany().HasForeignKey(h => h.IsEmriId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HizmetKalemi>().WithMany().HasForeignKey(h => h.HizmetKalemiId).OnDelete(DeleteBehavior.Restrict);
    }
}
