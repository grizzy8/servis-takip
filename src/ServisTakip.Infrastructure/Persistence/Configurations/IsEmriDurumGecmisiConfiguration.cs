using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class IsEmriDurumGecmisiConfiguration : IEntityTypeConfiguration<IsEmriDurumGecmisi>
{
    public void Configure(EntityTypeBuilder<IsEmriDurumGecmisi> builder)
    {
        builder.ToTable("IsEmriDurumGecmisi", t =>
        {
            t.HasCheckConstraint("CK_IsEmriDurumGecmisi_EskiDurum", KisitSql.EnumIcinde<IsEmriDurumu>("EskiDurum"));
            t.HasCheckConstraint("CK_IsEmriDurumGecmisi_YeniDurum", KisitSql.EnumIcinde<IsEmriDurumu>("YeniDurum"));
            t.HasCheckConstraint(
                "CK_IsEmriDurumGecmisi_DurumFarkli",
                "\"EskiDurum\" IS NULL OR \"EskiDurum\" <> \"YeniDurum\"");
            t.HasCheckConstraint(
                "CK_IsEmriDurumGecmisi_MudahaleNedeni",
                "\"YoneticiMudahalesi\" = FALSE OR \"Neden\" IS NOT NULL");
        });

        builder.HasKey(g => g.Id);
        builder.Property(g => g.EskiDurum).HasConversion<string>().HasMaxLength(32);
        builder.Property(g => g.YeniDurum).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(g => g.Tarih).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(g => g.Neden).HasMaxLength(AlanSinirlari.DurumNedeni);

        builder.HasOne<Kullanici>().WithMany().HasForeignKey(g => g.KullaniciId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(g => new { g.IsEmriId, g.Tarih });
        builder.HasIndex(g => new { g.YeniDurum, g.Tarih });
    }
}
