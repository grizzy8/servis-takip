using System.Net;
using System.Text;
using System.Text.Json;
using ServisTakip.Application.Ai;
using ServisTakip.Infrastructure.Ai;

namespace ServisTakip.Tests.Infrastructure;

/// <summary>D4: Gemini istemcisi sahte HTTP işleyicisiyle sınanır (ağ gerekmez). Gerçek biçim canlı çağrıyla doğrulandı.</summary>
public class GeminiAiServiceTests
{
    private const string Anahtar = "TEST-ANAHTAR-GIZLI-123";

    private sealed class SahteIsleyici(Func<HttpRequestMessage, Task<HttpResponseMessage>> islem) : HttpMessageHandler
    {
        public HttpRequestMessage? SonIstek { get; private set; }

        public string? SonGovde { get; private set; }

        public int CagriSayisi { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken ct)
        {
            CagriSayisi++;
            SonIstek = istek;
            SonGovde = istek.Content is null ? null : await istek.Content.ReadAsStringAsync(ct);
            return await islem(istek);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode kod, string icerik) =>
        new(kod) { Content = new StringContent(icerik, Encoding.UTF8, "application/json") };

    private static string Yanit(string metin) =>
        JsonSerializer.Serialize(new
        {
            candidates = new[] { new { content = new { parts = new[] { new { text = metin } }, role = "model" }, finishReason = "STOP" } },
        });

    private static (GeminiAiService Servis, SahteIsleyici Isleyici) Kur(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> islem, string? anahtar = Anahtar, string model = "gemini-test-model")
    {
        var isleyici = new SahteIsleyici(islem);
        var servis = new GeminiAiService(
            new HttpClient(isleyici), new GeminiSecenekleri { ApiKey = anahtar, Model = model, YenidenDenemeBeklemeMs = 0 });
        return (servis, isleyici);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task JsonUret_transientError_isRetriedOnce(HttpStatusCode gecici)
    {
        var sira = 0;
        var (servis, isleyici) = Kur(_ => Task.FromResult(++sira == 1
            ? Json(gecici, "{}")
            : Json(HttpStatusCode.OK, Yanit("""{"kategori":"Ekran"}"""))));

        var cevap = await servis.JsonUretAsync(Istek);

        Assert.Equal("""{"kategori":"Ekran"}""", cevap);
        Assert.Equal(2, isleyici.CagriSayisi);
    }

    [Fact]
    public async Task JsonUret_transientErrorTwice_failsAfterExactlyTwoAttempts()
    {
        var (servis, isleyici) = Kur(_ => Task.FromResult(Json(HttpStatusCode.ServiceUnavailable, "{}")));

        var hata = await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));

        Assert.Contains("503", hata.Message);
        Assert.Equal(2, isleyici.CagriSayisi);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task JsonUret_permanentError_isNotRetried(HttpStatusCode kalici)
    {
        var (servis, isleyici) = Kur(_ => Task.FromResult(Json(kalici, "{}")));

        await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));

        Assert.Equal(1, isleyici.CagriSayisi);
    }

    [Fact]
    public async Task JsonUret_timeout_isNotRetried()
    {
        var (servis, isleyici) = Kur(_ => throw new TaskCanceledException("zaman asimi", new TimeoutException()));

        await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));

        Assert.Equal(1, isleyici.CagriSayisi);
    }

    private static readonly AiIstegi Istek = new("Kategori sec.", "Sikayet metni:\nEkran kirildi", ["Ekran", "Batarya", "EMIN_DEGIL"]);

    [Fact]
    public async Task JsonUret_success_returnsModelText()
    {
        var (servis, _) = Kur(_ => Task.FromResult(Json(HttpStatusCode.OK, Yanit("""{"kategori":"Ekran"}"""))));

        var cevap = await servis.JsonUretAsync(Istek);

        Assert.Equal("""{"kategori":"Ekran"}""", cevap);
    }

    [Fact]
    public async Task JsonUret_sendsKeyInHeaderNotInUrl_toModelEndpoint()
    {
        var (servis, isleyici) = Kur(_ => Task.FromResult(Json(HttpStatusCode.OK, Yanit("{}"))));

        await servis.JsonUretAsync(Istek);

        var istek = isleyici.SonIstek!;
        Assert.Equal(HttpMethod.Post, istek.Method);
        Assert.Equal("generativelanguage.googleapis.com", istek.RequestUri!.Host);
        Assert.EndsWith("/v1beta/models/gemini-test-model:generateContent", istek.RequestUri.AbsolutePath);
        Assert.DoesNotContain(Anahtar, istek.RequestUri.ToString());
        Assert.Equal(Anahtar, Assert.Single(istek.Headers.GetValues("x-goog-api-key")));
    }

    [Fact]
    public async Task JsonUret_bodyConstrainsOutputToAllowedValuesAndCarriesInstruction()
    {
        var (servis, isleyici) = Kur(_ => Task.FromResult(Json(HttpStatusCode.OK, Yanit("{}"))));

        await servis.JsonUretAsync(Istek);

        using var belge = JsonDocument.Parse(isleyici.SonGovde!);
        var kok = belge.RootElement;
        Assert.Equal("Kategori sec.", kok.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
        Assert.Equal("Sikayet metni:\nEkran kirildi", kok.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString());

        var ayar = kok.GetProperty("generationConfig");
        Assert.Equal("application/json", ayar.GetProperty("responseMimeType").GetString());
        Assert.Equal(0, ayar.GetProperty("temperature").GetDouble());
        var izinli = ayar.GetProperty("responseSchema").GetProperty("properties").GetProperty("kategori").GetProperty("enum")
            .EnumerateArray().Select(e => e.GetString()!).ToArray();
        Assert.Equal(["Ekran", "Batarya", "EMIN_DEGIL"], izinli);
    }

    [Fact]
    public async Task JsonUret_ignoresThoughtPartsAndJoinsTextParts()
    {
        const string Govde = """
            {"candidates":[{"content":{"parts":[
              {"text":"dusunuyorum","thought":true},
              {"text":"{\"kategori\":"},
              {"text":"\"Ekran\"}","thoughtSignature":"xyz"}]},"finishReason":"STOP"}]}
            """;
        var (servis, _) = Kur(_ => Task.FromResult(Json(HttpStatusCode.OK, Govde)));

        Assert.Equal("""{"kategori":"Ekran"}""", await servis.JsonUretAsync(Istek));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task JsonUret_httpError_throwsAiHatasiWithoutLeakingKeyOrBody(HttpStatusCode kod)
    {
        var (servis, _) = Kur(_ => Task.FromResult(Json(kod, "{\"error\":{\"message\":\"anahtar " + Anahtar + " gecersiz\"}}")));

        var hata = await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));

        Assert.Contains(((int)kod).ToString(), hata.Message);
        Assert.DoesNotContain(Anahtar, hata.ToString());
    }

    [Theory]
    [InlineData("""{"candidates":[]}""")]
    [InlineData("""{"promptFeedback":{"blockReason":"SAFETY"}}""")]
    [InlineData("""{"candidates":[{"finishReason":"SAFETY"}]}""")]
    [InlineData("""{"candidates":[{"content":{"parts":[]},"finishReason":"STOP"}]}""")]
    [InlineData("""{"candidates":[{"content":{"parts":[{"text":"   "}]},"finishReason":"STOP"}]}""")]
    [InlineData("bu json degil")]
    [InlineData("")]
    public async Task JsonUret_emptyBlockedOrMalformedResponse_throwsAiHatasi(string govde)
    {
        var (servis, _) = Kur(_ => Task.FromResult(Json(HttpStatusCode.OK, govde)));

        await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));
    }

    [Fact]
    public async Task JsonUret_networkFailure_throwsAiHatasi()
    {
        var (servis, _) = Kur(_ => throw new HttpRequestException("baglanti reddedildi"));

        var hata = await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));

        Assert.IsType<HttpRequestException>(hata.InnerException);
    }

    [Fact]
    public async Task JsonUret_httpClientTimeout_throwsAiHatasi()
    {
        var (servis, _) = Kur(_ => throw new TaskCanceledException("zaman asimi", new TimeoutException()));

        await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));
    }

    [Fact]
    public async Task JsonUret_callerCancellation_propagatesAsCancellation()
    {
        using var kaynak = new CancellationTokenSource();
        await kaynak.CancelAsync();
        var (servis, _) = Kur(_ => throw new TaskCanceledException());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => servis.JsonUretAsync(Istek, kaynak.Token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Etkin_withoutKey_isFalse_andNoRequestIsSent(string? anahtar)
    {
        var (servis, isleyici) = Kur(_ => Task.FromResult(Json(HttpStatusCode.OK, Yanit("{}"))), anahtar);

        Assert.False(servis.Etkin);
        await Assert.ThrowsAsync<AiHatasi>(() => servis.JsonUretAsync(Istek));
        Assert.Equal(0, isleyici.CagriSayisi);
    }

    [Fact]
    public void Etkin_withKey_isTrue()
    {
        var (servis, _) = Kur(_ => Task.FromResult(Json(HttpStatusCode.OK, Yanit("{}"))));

        Assert.True(servis.Etkin);
    }

    [Fact]
    public void GeminiSecenekleri_defaultsToFreeTierFlashLiteModel()
    {
        Assert.Equal("gemini-3.5-flash-lite", new GeminiSecenekleri().Model);
    }
}
