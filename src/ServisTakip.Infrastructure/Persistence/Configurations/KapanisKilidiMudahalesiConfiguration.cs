using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class KapanisKilidiMudahalesiConfiguration : IEntityTypeConfiguration<KapanisKilidiMudahalesi>
{
    public void Configure(EntityTypeBuilder<KapanisKilidiMudahalesi> builder)
    {
        builder.ToTable("KapanisKilidiMudahalesi");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Tarih).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(m => m.Islem).HasMaxLength(AlanSinirlari.KilitIslemi).IsRequired();
        builder.Property(m => m.Neden).HasMaxLength(AlanSinirlari.KilitNedeni).IsRequired();

        builder.HasOne<Kullanici>().WithMany().HasForeignKey(m => m.KullaniciId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.IsEmriId, m.Tarih });
    }
}
