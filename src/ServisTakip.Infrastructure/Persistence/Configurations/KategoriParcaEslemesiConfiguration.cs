using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class KategoriParcaEslemesiConfiguration : IEntityTypeConfiguration<KategoriParcaEslemesi>
{
    public void Configure(EntityTypeBuilder<KategoriParcaEslemesi> builder)
    {
        builder.ToTable("KategoriParcaEslemesi");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.ParcaTuru).HasMaxLength(AlanSinirlari.ParcaTuru).IsRequired();

        builder.HasOne<ArizaKategorisi>().WithMany().HasForeignKey(e => e.ArizaKategorisiId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.ArizaKategorisiId, e.ParcaTuru }).IsUnique();
    }
}
