using Npgsql;
using ServisTakip.Infrastructure;

namespace ServisTakip.Tests.Infrastructure;

public class BaglantiDizesiCozucuTests
{
    [Fact]
    public void Coz_cloudAddress_mapsHostUserDatabaseAndSsl()
    {
        var sonuc = new NpgsqlConnectionStringBuilder(BaglantiDizesiCozucu.Coz(
            "postgresql://kul:ornekparola@ep-ornek.eu-central-1.aws.neon.tech/neondb?sslmode=require&channel_binding=require"));

        Assert.Equal("ep-ornek.eu-central-1.aws.neon.tech", sonuc.Host);
        Assert.Equal(5432, sonuc.Port);
        Assert.Equal("neondb", sonuc.Database);
        Assert.Equal("kul", sonuc.Username);
        Assert.Equal("ornekparola", sonuc.Password);
        Assert.Equal(SslMode.Require, sonuc.SslMode);
        Assert.Equal(ChannelBinding.Require, sonuc.ChannelBinding);
    }

    [Fact]
    public void Coz_remoteHost_dropsIdleConnectionsQuickly()
    {
        var sonuc = new NpgsqlConnectionStringBuilder(BaglantiDizesiCozucu.Coz("postgres://k:p@uzak.example.com/db"));

        Assert.Equal(BaglantiDizesiCozucu.UzakBosBaglantiOmruSaniye, sonuc.ConnectionIdleLifetime);
    }

    [Fact]
    public void Coz_localhost_keepsDefaultPoolSettings()
    {
        var varsayilan = new NpgsqlConnectionStringBuilder().ConnectionIdleLifetime;

        var sonuc = new NpgsqlConnectionStringBuilder(BaglantiDizesiCozucu.Coz("postgresql://k:p@localhost:5433/db"));

        Assert.Equal(varsayilan, sonuc.ConnectionIdleLifetime);
        Assert.Equal(5433, sonuc.Port);
    }

    [Fact]
    public void Coz_percentEncodedPassword_isDecoded()
    {
        var sonuc = new NpgsqlConnectionStringBuilder(BaglantiDizesiCozucu.Coz("postgresql://k:p%40ss%3Aw%2Frd@h.example.com/db"));

        Assert.Equal("p@ss:w/rd", sonuc.Password);
    }

    [Fact]
    public void Coz_keywordStyleString_passesThroughUnchanged()
    {
        const string anahtarDegerBicimi = "Host=localhost;Port=5432;Database=x;Username=u;Password=p";

        Assert.Equal(anahtarDegerBicimi, BaglantiDizesiCozucu.Coz("  " + anahtarDegerBicimi + " "));
    }

    [Fact]
    public void Coz_unknownSslMode_throwsReadableError()
    {
        var hata = Assert.Throws<InvalidOperationException>(() => BaglantiDizesiCozucu.Coz("postgresql://k:p@h.example.com/db?sslmode=bogus"));

        Assert.Contains("sslmode", hata.Message);
    }

    [Fact]
    public void Coz_blank_throws() =>
        Assert.ThrowsAny<ArgumentException>(() => BaglantiDizesiCozucu.Coz("   "));
}
