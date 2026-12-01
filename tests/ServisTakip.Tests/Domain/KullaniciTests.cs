using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

public class KullaniciTests
{
    [Fact]
    public void Ctor_lowercasesUserNameAndKeepsFields()
    {
        var kullanici = new Kullanici("  Ahmet.Y_1 ", "hash", "Ahmet Yılmaz", Rol.Teknisyen);

        Assert.Equal("ahmet.y_1", kullanici.KullaniciAdi);
        Assert.Equal("hash", kullanici.ParolaHash);
        Assert.Equal("Ahmet Yılmaz", kullanici.AdSoyad);
        Assert.Equal(Rol.Teknisyen, kullanici.Rol);
        Assert.True(kullanici.Aktif);
    }

    [Theory]
    [InlineData("ışık")]
    [InlineData("ali veli")]
    [InlineData("ali-veli")]
    [InlineData("")]
    [InlineData("   ")]
    public void Ctor_invalidUserName_throws(string kullaniciAdi)
    {
        Assert.Throws<DomainKuraliException>(() =>
            new Kullanici(kullaniciAdi, "hash", "Ad Soyad", Rol.Resepsiyon));
    }

    [Theory]
    [InlineData("", "Ad")]
    [InlineData("hash", " ")]
    public void Ctor_blankHashOrName_throws(string hash, string ad)
    {
        Assert.Throws<DomainKuraliException>(() => new Kullanici("ali", hash, ad, Rol.Resepsiyon));
    }

    [Fact]
    public void ParolaHashDegistir_replacesHash_andRejectsBlank()
    {
        var kullanici = new Kullanici("ali", "eski", "Ali", Rol.Yonetici);

        kullanici.ParolaHashDegistir("yeni");
        Assert.Equal("yeni", kullanici.ParolaHash);

        Assert.Throws<DomainKuraliException>(() => kullanici.ParolaHashDegistir(" "));
        Assert.Equal("yeni", kullanici.ParolaHash);
    }

    [Fact]
    public void PasiflestirAndAktiflestir_toggleActiveFlag()
    {
        var kullanici = new Kullanici("ali", "hash", "Ali", Rol.Yonetici);

        kullanici.Pasiflestir();
        Assert.False(kullanici.Aktif);

        kullanici.Aktiflestir();
        Assert.True(kullanici.Aktif);
    }

    [Theory]
    [InlineData(Rol.Resepsiyon, Rol.Teknisyen)]
    [InlineData(Rol.Teknisyen, Rol.Yonetici)]
    [InlineData(Rol.Yonetici, Rol.Resepsiyon)]
    public void RolDegistir_changesRole(Rol eski, Rol yeni)
    {
        var kullanici = new Kullanici("ali", "hash", "Ali", eski);

        kullanici.RolDegistir(yeni);

        Assert.Equal(yeni, kullanici.Rol);
    }

    [Fact]
    public void RolDegistir_undefinedRole_throwsAndKeepsOldRole()
    {
        var kullanici = new Kullanici("ali", "hash", "Ali", Rol.Teknisyen);

        Assert.Throws<DomainKuraliException>(() => kullanici.RolDegistir((Rol)99));

        Assert.Equal(Rol.Teknisyen, kullanici.Rol);
    }
}
