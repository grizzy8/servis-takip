using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class IsEmriConfiguration : IEntityTypeConfiguration<IsEmri>
{
    private const string ZamanTuru = "timestamp with time zone";

    public void Configure(EntityTypeBuilder<IsEmri> builder)
    {
        builder.ToTable("IsEmri", TabloKisitlari);

        builder.HasKey(i => i.Id);

        // Bileşik FK'nın (OncekiIsEmriId, CihazId) hedefi: önceki iş emri aynı cihaza ait olmak zorunda (docs/veri-modeli.md §7).
        builder.HasAlternateKey(i => new { i.Id, i.CihazId });

        builder.Property(i => i.IsEmriNo).HasMaxLength(AlanSinirlari.IsEmriNo).IsRequired();
        builder.Property(i => i.Durum).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(i => i.Sonuc).HasConversion<string>().HasMaxLength(32);
        builder.Property(i => i.AiSonucDurumu).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(i => i.AcilisTarihi).HasColumnType(ZamanTuru).IsRequired();
        builder.Property(i => i.TeslimTarihi).HasColumnType(ZamanTuru);
        builder.Property(i => i.ArizaSikayeti).HasMaxLength(AlanSinirlari.ArizaSikayeti).IsRequired();
        builder.Property(i => i.Aksesuarlar).HasMaxLength(AlanSinirlari.Aksesuarlar);
        builder.Property(i => i.OnDurum).HasMaxLength(AlanSinirlari.OnDurum);
        builder.Property(i => i.ArizaTespiti).HasMaxLength(AlanSinirlari.ArizaTespiti);
        builder.Property(i => i.TahminiUcret).HasPrecision(12, 2);
        builder.Property(i => i.MuayeneUcreti).HasPrecision(12, 2).IsRequired();

        // PostgreSQL xmin (docs/gereksinimler.md B4): uint + IsRowVersion Npgsql tarafından xmin'e eşlenir.
        builder.Property(i => i.Surum).IsRowVersion();

        builder.HasIndex(i => i.IsEmriNo).IsUnique();
        builder.HasIndex(i => new { i.Durum, i.AcilisTarihi });
        builder.HasIndex(i => new { i.TeknisyenId, i.Durum });

        builder.HasOne<Cihaz>().WithMany().HasForeignKey(i => i.CihazId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Kullanici>().WithMany().HasForeignKey(i => i.TeknisyenId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Kullanici>().WithMany().HasForeignKey(i => i.OlusturanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ArizaKategorisi>().WithMany().HasForeignKey(i => i.OnayliKategoriId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ArizaKategorisi>().WithMany().HasForeignKey(i => i.AiOnerilenKategoriId).OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<IsEmri>()
            .WithMany()
            .HasForeignKey(i => new { i.OncekiIsEmriId, i.CihazId })
            .HasPrincipalKey(i => new { i.Id, i.CihazId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.DurumGecmisi)
            .WithOne()
            .HasForeignKey(g => g.IsEmriId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(i => i.DurumGecmisi).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(i => i.KilitMudahaleleri)
            .WithOne()
            .HasForeignKey(m => m.IsEmriId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(i => i.KilitMudahaleleri).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void TabloKisitlari(Microsoft.EntityFrameworkCore.Metadata.Builders.TableBuilder<IsEmri> t)
    {
        t.HasCheckConstraint("CK_IsEmri_Durum", KisitSql.EnumIcinde<IsEmriDurumu>("Durum"));
        t.HasCheckConstraint("CK_IsEmri_Sonuc", KisitSql.EnumIcinde<IsEmriSonucu>("Sonuc"));
        t.HasCheckConstraint("CK_IsEmri_AiSonucDurumu", KisitSql.EnumIcinde<AiSonucDurumu>("AiSonucDurumu"));

        t.HasCheckConstraint(
            "CK_IsEmri_TeslimTutarliligi",
            "(\"Durum\" = 'TeslimEdildi' AND \"Sonuc\" IS NOT NULL AND \"TeslimTarihi\" IS NOT NULL) "
            + "OR (\"Durum\" <> 'TeslimEdildi' AND \"Sonuc\" IS NULL AND \"TeslimTarihi\" IS NULL)");

        t.HasCheckConstraint("CK_IsEmri_KendisiOncekiOlamaz", "\"OncekiIsEmriId\" IS NULL OR \"OncekiIsEmriId\" <> \"Id\"");

        t.HasCheckConstraint(
            "CK_IsEmri_AiOneriTutarliligi",
            "(\"AiSonucDurumu\" = 'Onerildi') = (\"AiOnerilenKategoriId\" IS NOT NULL)");

        t.HasCheckConstraint("CK_IsEmri_MuayeneUcreti", "\"MuayeneUcreti\" >= 0");
        t.HasCheckConstraint("CK_IsEmri_TahminiUcret", "\"TahminiUcret\" IS NULL OR \"TahminiUcret\" >= 0");
    }
}
