using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

public class CihazTests
{
    [Fact]
    public void Telefon_ctor_normalizesImeiAndSerialAndSetsType()
    {
        var telefon = new Telefon(
            musteriId: 5, marka: "Apple", model: "iPhone 13",
            imei1: "35-209900-176148-1", imei2: " 352099001761499 ", seriNo: " f2lxyz ");

        Assert.Equal(CihazTuru.Telefon, telefon.Tur);
        Assert.Equal(5, telefon.MusteriId);
        Assert.Equal("352099001761481", telefon.Imei1);
        Assert.Equal("352099001761499", telefon.Imei2);
        Assert.Equal("F2LXYZ", telefon.SeriNo);
        Assert.True(telefon.Aktif);
    }

    [Fact]
    public void Telefon_ctor_optionalIdentifiersMayBeMissing()
    {
        var telefon = new Telefon(5, "Samsung", "A54");

        Assert.Null(telefon.Imei1);
        Assert.Null(telefon.Imei2);
        Assert.Null(telefon.SeriNo);
    }

    [Fact]
    public void Bilgisayar_ctor_setsTypeAndHardwareNote()
    {
        var pc = new Bilgisayar(7, "Lenovo", "T14", seriNo: "pf3abc", donanimNotu: " 16 GB RAM, 512 GB SSD ");

        Assert.Equal(CihazTuru.Bilgisayar, pc.Tur);
        Assert.Equal("PF3ABC", pc.SeriNo);
        Assert.Equal("16 GB RAM, 512 GB SSD", pc.DonanimNotu);
    }

    [Theory]
    [InlineData("", "Model")]
    [InlineData("Marka", " ")]
    public void Ctor_blankBrandOrModel_throws(string marka, string model)
    {
        Assert.Throws<DomainKuraliException>(() => new Telefon(1, marka, model));
        Assert.Throws<DomainKuraliException>(() => new Bilgisayar(1, marka, model));
    }

    [Fact]
    public void BilgiGuncelle_changesBrandModelAndNormalizedSerial()
    {
        Cihaz cihaz = new Bilgisayar(1, "Asus", "X1");

        cihaz.BilgiGuncelle("Dell", "XPS", "  sn9 ");

        Assert.Equal("Dell", cihaz.Marka);
        Assert.Equal("XPS", cihaz.Model);
        Assert.Equal("SN9", cihaz.SeriNo);
    }

    [Fact]
    public void BilgiGuncelle_blankModel_throwsAndKeepsOldValues()
    {
        Cihaz cihaz = new Bilgisayar(1, "Asus", "X1", seriNo: "a1");

        Assert.Throws<DomainKuraliException>(() => cihaz.BilgiGuncelle("Dell", " ", "b2"));

        Assert.Equal("Asus", cihaz.Marka);
        Assert.Equal("X1", cihaz.Model);
        Assert.Equal("A1", cihaz.SeriNo);
    }

    [Fact]
    public void ImeiGuncelle_normalizesBothImeis()
    {
        var telefon = new Telefon(1, "Apple", "iPhone");

        telefon.ImeiGuncelle("352099001761481", "35-2099-001761499");

        Assert.Equal("352099001761481", telefon.Imei1);
        Assert.Equal("352099001761499", telefon.Imei2);
    }

    [Fact]
    public void PasiflestirAndAktiflestir_toggleActiveFlag()
    {
        Cihaz cihaz = new Telefon(1, "Apple", "iPhone");

        cihaz.Pasiflestir();
        Assert.False(cihaz.Aktif);

        cihaz.Aktiflestir();
        Assert.True(cihaz.Aktif);
    }
}
