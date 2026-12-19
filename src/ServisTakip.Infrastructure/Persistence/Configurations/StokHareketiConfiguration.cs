using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class StokHareketiConfiguration : IEntityTypeConfiguration<StokHareketi>
{
    public void Configure(EntityTypeBuilder<StokHareketi> builder)
    {
        builder.ToTable("StokHareketi", t =>
        {
            t.HasCheckConstraint("CK_StokHareketi_Tur", KisitSql.EnumIcinde<StokHareketTuru>("Tur"));
            t.HasCheckConstraint(
                "CK_StokHareketi_MiktarIsareti",
                "(\"Tur\" = 'Giris' AND \"Miktar\" > 0) "
                + "OR (\"Tur\" = 'IsEmriKullanim' AND \"Miktar\" < 0) "
                + "OR (\"Tur\" = 'IsEmriGeriAlma' AND \"Miktar\" > 0) "
                + "OR (\"Tur\" = 'Duzeltme' AND \"Miktar\" <> 0)");

            // Yalnızca iş emri hareketlerinde IsEmriId dolu olur (docs/veri-modeli.md §3 not).
            t.HasCheckConstraint(
                "CK_StokHareketi_IsEmriTutarliligi",
                "(\"Tur\" IN ('IsEmriKullanim', 'IsEmriGeriAlma')) = (\"IsEmriId\" IS NOT NULL)");
        });

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Tur).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(h => h.Tarih).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(h => h.Not).HasMaxLength(AlanSinirlari.StokNotu);

        builder.HasOne<Parca>().WithMany().HasForeignKey(h => h.ParcaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<IsEmri>().WithMany().HasForeignKey(h => h.IsEmriId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Kullanici>().WithMany().HasForeignKey(h => h.KullaniciId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(h => new { h.ParcaId, h.Tarih });
    }
}
