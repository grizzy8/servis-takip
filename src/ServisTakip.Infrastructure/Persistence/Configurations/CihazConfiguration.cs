using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

/// <summary>Telefon ve Bilgisayar tek tabloda (TPH); ayrıştırıcı <see cref="Cihaz.Tur"/> (metin).</summary>
internal sealed class CihazConfiguration : IEntityTypeConfiguration<Cihaz>
{
    public void Configure(EntityTypeBuilder<Cihaz> builder)
    {
        builder.ToTable("Cihaz", t =>
        {
            t.HasCheckConstraint("CK_Cihaz_Tur", KisitSql.EnumIcinde<CihazTuru>("Tur"));
            t.HasCheckConstraint(
                "CK_Cihaz_TureOzguAlanlar",
                "(\"Tur\" <> 'Telefon' OR \"DonanimNotu\" IS NULL) "
                + "AND (\"Tur\" <> 'Bilgisayar' OR (\"Imei1\" IS NULL AND \"Imei2\" IS NULL))");
        });

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Tur).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(c => c.Marka).HasMaxLength(AlanSinirlari.Marka).IsRequired();
        builder.Property(c => c.Model).HasMaxLength(AlanSinirlari.Model).IsRequired();
        builder.Property(c => c.SeriNo).HasMaxLength(AlanSinirlari.SeriNo);
        builder.Property(c => c.Aktif).IsRequired();
        builder.Property(c => c.Surum).IsRowVersion();

        builder.HasDiscriminator(c => c.Tur)
            .HasValue<Telefon>(CihazTuru.Telefon)
            .HasValue<Bilgisayar>(CihazTuru.Bilgisayar);

        builder.HasOne<Musteri>().WithMany().HasForeignKey(c => c.MusteriId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.SeriNo);
    }
}

internal sealed class TelefonConfiguration : IEntityTypeConfiguration<Telefon>
{
    public void Configure(EntityTypeBuilder<Telefon> builder)
    {
        builder.Property(t => t.Imei1).HasMaxLength(AlanSinirlari.Imei);
        builder.Property(t => t.Imei2).HasMaxLength(AlanSinirlari.Imei);

        builder.HasIndex(t => t.Imei1);
        builder.HasIndex(t => t.Imei2);
    }
}

internal sealed class BilgisayarConfiguration : IEntityTypeConfiguration<Bilgisayar>
{
    public void Configure(EntityTypeBuilder<Bilgisayar> builder)
    {
        builder.Property(b => b.DonanimNotu).HasMaxLength(AlanSinirlari.DonanimNotu);
    }
}
