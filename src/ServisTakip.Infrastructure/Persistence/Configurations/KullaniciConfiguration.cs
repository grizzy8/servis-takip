using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class KullaniciConfiguration : IEntityTypeConfiguration<Kullanici>
{
    public void Configure(EntityTypeBuilder<Kullanici> builder)
    {
        builder.ToTable("Kullanici", t =>
            t.HasCheckConstraint("CK_Kullanici_Rol", KisitSql.EnumIcinde<Rol>("Rol")));

        builder.HasKey(k => k.Id);
        builder.Property(k => k.KullaniciAdi).HasMaxLength(AlanSinirlari.KullaniciAdi).IsRequired();
        builder.Property(k => k.ParolaHash).HasMaxLength(AlanSinirlari.ParolaOzeti).IsRequired();
        builder.Property(k => k.AdSoyad).HasMaxLength(AlanSinirlari.AdSoyad).IsRequired();
        builder.Property(k => k.Rol).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(k => k.Aktif).IsRequired();
        builder.Property(k => k.Surum).IsRowVersion();

        builder.HasIndex(k => k.KullaniciAdi).IsUnique();
    }
}
