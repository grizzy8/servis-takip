using ServisTakip.Domain;
using ServisTakip.Domain.Enums;
using ServisTakip.Domain.Varliklar;

namespace ServisTakip.Tests.Domain;

/// <summary>G7: alt sınırlar. Demo verisi (15 haneli IMEI, 10 haneli telefon) geçer; bariz hatalı girişler reddedilir.</summary>
public class VeriGirisiKurallariTests
{
    // --- Telefon: en az 7 rakam ---

    [Theory]
    [InlineData("1234567")]
    [InlineData("0212 555 00 11")]
    [InlineData("+44 7911 123456")]
    [InlineData("(0532) 123-45-67")]
    public void MusteriTelefon_sevenOrMoreDigits_isAccepted(string telefon)
    {
        Assert.NotEmpty(new Musteri("Ali Veli", telefon).TelefonNorm);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("123456")]
    [InlineData("tel: 12 34 56")]
    [InlineData("abc")]
    public void MusteriTelefon_fewerThanSevenDigits_isRejected(string telefon)
    {
        var hata = Assert.Throws<DomainKuraliException>(() => new Musteri("Ali Veli", telefon));

        Assert.Contains("en az 7 rakam", hata.Message);
    }

    [Fact]
    public void MusteriTelefonDegistir_tooShort_isRejectedAndKeepsOldNumber()
    {
        var musteri = new Musteri("Ali Veli", "0532 123 45 67");

        Assert.Throws<DomainKuraliException>(() => musteri.TelefonDegistir("12345"));

        Assert.Equal(("0532 123 45 67", "5321234567"), (musteri.Telefon, musteri.TelefonNorm));
    }

    // --- IMEI: 14-16 hane, iki slot aynı olamaz ---

    [Theory]
    [InlineData("12345678901234")]
    [InlineData("352099001761481")]
    [InlineData("3520990017614812")]
    [InlineData("35-209900-176148-1")]
    public void TelefonImei_fourteenToSixteenDigits_isAccepted(string imei)
    {
        Assert.NotNull(new Telefon(1, "Apple", "iPhone 13", imei).Imei1);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("1234567890123")]
    [InlineData("12345678901234567")]
    public void TelefonImei_outsideRange_isRejectedForBothSlots(string imei)
    {
        var birinci = Assert.Throws<DomainKuraliException>(() => new Telefon(1, "Apple", "iPhone 13", imei));
        Assert.Contains("IMEI 1", birinci.Message);
        Assert.Contains("14 ile 16", birinci.Message);

        var ikinci = Assert.Throws<DomainKuraliException>(() => new Telefon(1, "Apple", "iPhone 13", "352099001761481", imei));
        Assert.Contains("IMEI 2", ikinci.Message);
    }

    [Theory]
    [InlineData("352099001761481", "352099001761481")]
    [InlineData("352099001761481", "35-2099-001761481")]
    public void TelefonImei_sameInBothSlots_isRejected(string imei1, string imei2)
    {
        var hata = Assert.Throws<DomainKuraliException>(() => new Telefon(1, "Apple", "iPhone 13", imei1, imei2));

        Assert.Contains("aynı olamaz", hata.Message);
    }

    [Fact]
    public void TelefonImeiGuncelle_invalid_keepsPreviousValues()
    {
        var telefon = new Telefon(1, "Apple", "iPhone 13", "352099001761481", "352099001761499");

        Assert.Throws<DomainKuraliException>(() => telefon.ImeiGuncelle("352099001761400", "123"));
        Assert.Throws<DomainKuraliException>(() => telefon.ImeiGuncelle("352099001761400", "352099001761400"));

        Assert.Equal(("352099001761481", "352099001761499"), (telefon.Imei1, telefon.Imei2));
    }

    [Fact]
    public void TelefonImei_absent_isAllowed()
    {
        var telefon = new Telefon(1, "Apple", "iPhone 13", null, "  ");

        Assert.Null(telefon.Imei1);
        Assert.Null(telefon.Imei2);
    }

    // --- Kullanıcı adı: en az 3 karakter, en az bir harf/rakam ---

    [Theory]
    [InlineData("abc")]
    [InlineData("a.b")]
    [InlineData("a_1")]
    [InlineData("..a")]
    public void KullaniciAdi_atLeastThreeWithLetterOrDigit_isAccepted(string ad)
    {
        Assert.Equal(ad, new Kullanici(ad, "hash", "Ad Soyad", Rol.Resepsiyon).KullaniciAdi);
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("___")]
    [InlineData("a")]
    [InlineData("ab")]
    [InlineData("1.")]
    public void KullaniciAdi_tooShortOrWithoutLetterOrDigit_isRejected(string ad)
    {
        Assert.Throws<DomainKuraliException>(() => new Kullanici(ad, "hash", "Ad Soyad", Rol.Resepsiyon));
    }

    [Fact]
    public void KullaniciAdi_messagesNameTheViolatedRule()
    {
        var kisa = Assert.Throws<DomainKuraliException>(() => new Kullanici("ab", "hash", "Ad Soyad", Rol.Resepsiyon));
        Assert.Contains("en az 3", kisa.Message);

        var harfsiz = Assert.Throws<DomainKuraliException>(() => new Kullanici("...", "hash", "Ad Soyad", Rol.Resepsiyon));
        Assert.Contains("harf ya da rakam", harfsiz.Message);
    }
}
