using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ServisTakip.Application.Ai;

namespace ServisTakip.Infrastructure.Ai;

/// <summary>
/// Google Gemini <c>generateContent</c> (v1beta) istemcisi. Çıktı, izin verilen değerlerle sınırlı bir JSON şemasına
/// zorlanır; yine de dönen metin uygulama katmanında doğrulanır. Anahtar URL'ye değil başlığa konur ve hata mesajına
/// yazılmaz. Tüm ağ/kimlik/kota/engelleme sorunları <see cref="AiHatasi"/> olarak döner (uygulama AI kapalıymış gibi çalışır).
/// </summary>
public sealed class GeminiAiService(HttpClient http, GeminiSecenekleri secenekler) : IAiService
{
    private const string AnahtarBasligi = "x-goog-api-key";
    private const int EnCokDeneme = 2;

    public bool Etkin => !string.IsNullOrWhiteSpace(secenekler.ApiKey);

    public async Task<string> JsonUretAsync(AiIstegi istek, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(istek);
        if (!Etkin)
        {
            throw new AiHatasi("AI kapalı: Gemini anahtarı yapılandırılmamış.");
        }

        var govde = GovdeOlustur(istek);
        try
        {
            for (var deneme = 1; ; deneme++)
            {
                using var mesaj = new HttpRequestMessage(HttpMethod.Post, Adres()) { Content = JsonContent.Create(govde) };
                mesaj.Headers.Add(AnahtarBasligi, secenekler.ApiKey);

                using var yanit = await http.SendAsync(mesaj, ct);
                if (yanit.IsSuccessStatusCode)
                {
                    return MetniOku(await yanit.Content.ReadAsStringAsync(ct));
                }

                // Sunucu yoğunluğu ya da kota geçici olabilir: bir kez yeniden denenir. Kalıcı hatalar (400, 401, 403, 404) denenmez.
                if (deneme < EnCokDeneme && GeciciMi(yanit.StatusCode))
                {
                    await Task.Delay(secenekler.YenidenDenemeBeklemeMs, ct);
                    continue;
                }

                // Gövde bilerek okunmaz/yazılmaz: sağlayıcı hata metninde ayrıntı ya da anahtar parçası olabilir.
                throw new AiHatasi($"Gemini isteği başarısız oldu (HTTP {(int)yanit.StatusCode}).");
            }
        }
        catch (HttpRequestException ex)
        {
            throw new AiHatasi("Gemini'ye ulaşılamadı.", ex);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new AiHatasi("Gemini yanıtı zaman aşımına uğradı.", ex);
        }
    }

    private static bool GeciciMi(HttpStatusCode kod) =>
        kod is HttpStatusCode.TooManyRequests or HttpStatusCode.InternalServerError or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;

    private string Adres() =>
        $"{secenekler.TemelAdres.TrimEnd('/')}/v1beta/models/{Uri.EscapeDataString(secenekler.Model)}:generateContent";

    private static JsonObject GovdeOlustur(AiIstegi istek) => new()
    {
        ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = istek.Talimat }) },
        ["contents"] = new JsonArray(new JsonObject
        {
            ["role"] = "user",
            ["parts"] = new JsonArray(new JsonObject { ["text"] = istek.KullaniciMetni }),
        }),
        ["generationConfig"] = new JsonObject
        {
            ["responseMimeType"] = "application/json",
            ["temperature"] = 0,
            ["responseSchema"] = new JsonObject
            {
                ["type"] = "OBJECT",
                ["properties"] = new JsonObject
                {
                    ["kategori"] = new JsonObject
                    {
                        ["type"] = "STRING",
                        ["enum"] = new JsonArray([.. istek.IzinliDegerler.Select(d => (JsonNode?)JsonValue.Create(d))]),
                    },
                },
                ["required"] = new JsonArray("kategori"),
            },
        },
    };

    /// <summary>İlk adayın düşünce olmayan metin parçalarını birleştirir; boş ya da engellenmiş yanıt hata sayılır.</summary>
    private static string MetniOku(string govde)
    {
        try
        {
            using var belge = JsonDocument.Parse(govde);
            var metin = new StringBuilder();
            if (belge.RootElement.ValueKind == JsonValueKind.Object
                && belge.RootElement.TryGetProperty("candidates", out var adaylar)
                && adaylar.ValueKind == JsonValueKind.Array
                && adaylar.GetArrayLength() > 0
                && adaylar[0].TryGetProperty("content", out var icerik)
                && icerik.TryGetProperty("parts", out var parcalar)
                && parcalar.ValueKind == JsonValueKind.Array)
            {
                foreach (var parca in parcalar.EnumerateArray())
                {
                    var dusunce = parca.TryGetProperty("thought", out var d) && d.ValueKind == JsonValueKind.True;
                    if (!dusunce && parca.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                    {
                        metin.Append(t.GetString());
                    }
                }
            }

            var sonuc = metin.ToString().Trim();
            return sonuc.Length > 0 ? sonuc : throw new AiHatasi("Gemini yanıt üretmedi (içerik engellenmiş olabilir).");
        }
        catch (JsonException ex)
        {
            throw new AiHatasi("Gemini yanıtı okunamadı.", ex);
        }
    }
}
