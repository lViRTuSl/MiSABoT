using System.Text;
using System.Text.Json;
namespace MiSABoT;

/// <summary>İsteğe bağlı yardımcı (varsayılan kapalı): Google Gemini'nin ücretsiz katmanı. Anahtar yalnız bu bilgisayardaki ayarda durur.
/// Yalnız tanı içindir: okunamayan ekran parçası, takılma ya da hata anında ekran görüntüsü + son günlük satırları gönderilip kısa açıklama istenir.
/// Botun tuş/karar döngüsüne bağlı değildir; yanıtı Günlük'e ve isteğe bağlı telefona düşer.</summary>
public static class Gemini
{
    static readonly HttpClient h = new() { Timeout = TimeSpan.FromSeconds(60) };
    static double son;
    public static bool Hazir => Ayarlar.A.Gemini.Aktif && !string.IsNullOrWhiteSpace(Ayarlar.A.Gemini.Anahtar);

    /// <summary>Metin (+ isteğe bağlı PNG) gönderir, yanıt metnini döndürür. Dakikada en çok 4 istek (ücretsiz kota).</summary>
    public static string Sor(string soru, byte[] png = null)
    {
        if (!Hazir) return null;
        lock (h) { if (Zaman.Simdi - son < 15) return null; son = Zaman.Simdi; }
        var parca = new List<object> { new { text = soru } };
        if (png != null) parca.Add(new { inline_data = new { mime_type = "image/png", data = Convert.ToBase64String(png) } });
        var govde = JsonSerializer.Serialize(new { contents = new[] { new { parts = parca } }, generationConfig = new { maxOutputTokens = 400, temperature = 0.2 } });
        try
        {
            var r = new HttpRequestMessage(HttpMethod.Post, $"https://generativelanguage.googleapis.com/v1beta/models/{Ayarlar.A.Gemini.Model}:generateContent")
            { Content = new StringContent(govde, Encoding.UTF8, "application/json") };
            r.Headers.Add("x-goog-api-key", Ayarlar.A.Gemini.Anahtar.Trim());
            using var o = h.Gonder(r); var s = o.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if (!o.IsSuccessStatusCode) return $"Gemini hata {(int)o.StatusCode}";
            using var j = JsonDocument.Parse(s);
            return string.Concat(j.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts").EnumerateArray()
                .Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : "")).Trim();
        }
        catch (Exception e) { return "Gemini ulaşılamadı: " + e.Message; }
    }
    public const string TANI = "Sen Misa Online (MMORPG) oyunu için yazılmış bir ekran okuma botunun tanı yardımcısısın. Ekte oyunun anlık ekran görüntüsü ve botun son günlük satırları var. " +
        "Botun neden takıldığını ya da neyi okuyamadığını Türkçe, en çok 3 kısa maddeyle söyle. Oyunu oynamayı ya da kural dışı yöntem önerme.\n\nGünlük:\n";
}
