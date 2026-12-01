using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Infrastructure.Persistence.Configurations;

internal sealed class OdemeConfiguration : IEntityTypeConfiguration<Odeme>
{
    public void Configure(EntityTypeBuilder<Odeme> builder)
    {
        builder.ToTable("Odeme", t =>
        {
            t.HasCheckConstraint("CK_Odeme_Tutar", "\"Tutar\" > 0");
            t.HasCheckConstraint("CK_Odeme_Tur", KisitSql.EnumIcinde<OdemeTuru>("Tur"));
            t.HasCheckConstraint("CK_Odeme_Yontem", KisitSql.EnumIcinde<OdemeYontemi>("Yontem"));
        });

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Tur).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(o => o.Yontem).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(o => o.Tutar).HasPrecision(12, 2).IsRequired();
        builder.Property(o => o.Tarih).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(o => o.Not).HasMaxLength(AlanSinirlari.OdemeNotu);

        builder.HasOne<IsEmri>().WithMany().HasForeignKey(o => o.IsEmriId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Kullanici>().WithMany().HasForeignKey(o => o.KullaniciId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(o => o.Tarih);
    }
}
