using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace MiSABoT;

/// <summary>Google Gemini yardımcısı. Anahtar yalnız bu bilgisayardaki ayarda durur (rapor/teşhis yüklemelerinde silinir).
/// Model: "otomatik" ise anahtarın erişebildiği modeller listelenir ve en iyisi seçilir (adında "hydrogen" geçen en yeni model,
/// yoksa en yeni kararlı flash, sonra gemini-flash-latest). Bir model hata verirse (bulunamadı, kota, sunucu) sıradakine geçilir.
/// Elle seçilen model hata verirse de flash modellere düşülür.</summary>
public static class Gemini
{
    public static HttpClient h = new() { Timeout = TimeSpan.FromSeconds(90) };
    const string API = "https://generativelanguage.googleapis.com/v1beta/";
    static double son; static readonly object kilit = new();
    public static string SonHata = "";
    public static bool Hazir => Ayarlar.A.Gemini.Aktif && !string.IsNullOrWhiteSpace(Ayarlar.A.Gemini.Anahtar);
    public static string Kullanilan => Ayarlar.A.Gemini.Kullanilan ?? "";

    static HttpRequestMessage Istek(HttpMethod m, string yol, string govde = null)
    {
        var r = new HttpRequestMessage(m, API + yol); r.Headers.Add("x-goog-api-key", Ayarlar.A.Gemini.Anahtar.Trim());
        if (govde != null) r.Content = new StringContent(govde, Encoding.UTF8, "application/json");
        return r;
    }

    /// <summary>Anahtarın metin üretebildiği modeller (ad, "models/" öneki olmadan). Ayara da yazılır.</summary>
    public static List<string> Modeller()
    {
        var l = new List<string>(); string sayfa = null;
        for (int i = 0; i < 10; i++)
        {
            using var o = h.Gonder(Istek(HttpMethod.Get, "models?pageSize=1000" + (sayfa != null ? "&pageToken=" + Uri.EscapeDataString(sayfa) : "")));
            var s = o.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if (!o.IsSuccessStatusCode) { SonHata = $"Model listesi alınamadı ({(int)o.StatusCode}): {HataMetni(s)}"; return l; }
            using var j = JsonDocument.Parse(s);
            if (j.RootElement.TryGetProperty("models", out var ms))
                foreach (var m in ms.EnumerateArray())
                {
                    var ad = m.GetProperty("name").GetString()?.Replace("models/", "");
                    bool uret = m.TryGetProperty("supportedGenerationMethods", out var y) && y.EnumerateArray().Any(x => x.GetString() == "generateContent");
                    if (ad != null && uret) l.Add(ad);
                }
            sayfa = j.RootElement.TryGetProperty("nextPageToken", out var p) ? p.GetString() : null; if (string.IsNullOrEmpty(sayfa)) break;
        }
        if (l.Count > 0) { var g = Ayarlar.A.Gemini; g.Modeller = l.Distinct().OrderBy(x => x).ToList(); g.ModelT = Zaman.Unix; Ayarlar.Kaydet(); }
        return l;
    }

    static readonly Regex Uygunsuz = new(@"tts|image|imagen|embedding|live|audio|transcribe|robotics|computer|veo|lyria|aqa|banana|learnlm|gemma|research|antigravity|translate", RegexOptions.IgnoreCase);
    static double Surum(string ad) { var m = Regex.Match(ad, @"(\d+(?:\.\d+)?)"); return m.Success ? double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture) : 0; }
    static bool Deneysel(string ad) => Regex.IsMatch(ad, @"preview|exp|\d{2}-\d{4}|\d{3,}$", RegexOptions.IgnoreCase);

    /// <summary>Otomatik seçim sırası: hydrogen > kararlı flash (yeni sürüm önce) > gemini-flash-latest > flash-lite > deneysel flash.</summary>
    public static List<string> Sirala(IEnumerable<string> liste)
    {
        var l = liste.Where(x => !Uygunsuz.IsMatch(x)).Distinct().ToList();
        int Puan(string ad)
        {
            var k = ad.ToLowerInvariant();
            if (k.Contains("hydrogen")) return Deneysel(k) ? 1 : 0;
            if (k == "gemini-flash-latest") return 3;
            if (k.Contains("flash") && !k.Contains("lite")) return Deneysel(k) ? 5 : 2;
            if (k.Contains("flash")) return Deneysel(k) ? 6 : 4;
            return 9;
        }
        return l.Where(x => Puan(x) < 9).OrderBy(Puan).ThenByDescending(Surum).ThenBy(x => x.Length).ToList();
    }

    /// <summary>Denenecek modeller, sırayla.</summary>
    public static List<string> Adaylar()
    {
        var g = Ayarlar.A.Gemini; var liste = g.Modeller ?? new();
        if ((liste.Count == 0 || Zaman.Unix - g.ModelT > 86400) && !string.IsNullOrWhiteSpace(g.Anahtar)) { try { var y = Modeller(); if (y.Count > 0) liste = y; } catch (Exception e) { SonHata = "Model listesi: " + e.Message; } }
        var sira = Sirala(liste); if (sira.Count == 0) sira = new() { "gemini-flash-latest", "gemini-2.5-flash" };
        var son = new List<string>();
        bool oto = string.IsNullOrWhiteSpace(g.Model) || g.Model == "otomatik";
        if (!oto) son.Add(g.Model);
        else if (!string.IsNullOrEmpty(g.Kullanilan) && sira.Take(1).Contains(g.Kullanilan)) son.Add(g.Kullanilan);
        son.AddRange(sira);
        return son.Distinct().Take(6).ToList();
    }

    static string HataMetni(string s) { try { using var j = JsonDocument.Parse(s); return j.RootElement.GetProperty("error").GetProperty("message").GetString(); } catch { return s?.Length > 200 ? s.Substring(0, 200) : s; } }

    /// <summary>Üretim isteği; model hata verirse sıradakine geçer. json=true: yanıt JSON istenir.</summary>
    public static string Uret(string metin, byte[] png = null, int azamiToken = 600, bool json = false, double sicaklik = 0.2)
    {
        if (string.IsNullOrWhiteSpace(Ayarlar.A.Gemini.Anahtar)) { SonHata = "Anahtar yok"; return null; }
        var parca = new List<object> { new { text = metin } };
        if (png != null) parca.Add(new { inline_data = new { mime_type = "image/png", data = Convert.ToBase64String(png) } });
        object ayar = json ? new { maxOutputTokens = azamiToken, temperature = sicaklik, responseMimeType = "application/json" } : new { maxOutputTokens = azamiToken, temperature = sicaklik };
        var govde = JsonSerializer.Serialize(new { contents = new[] { new { role = "user", parts = parca } }, generationConfig = ayar });
        var hatalar = new List<string>();
        foreach (var model in Adaylar())
        {
            try
            {
                using var o = h.Gonder(Istek(HttpMethod.Post, $"models/{model}:generateContent", govde)); var s = o.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (!o.IsSuccessStatusCode)
                {
                    hatalar.Add($"{model}: {(int)o.StatusCode} {HataMetni(s)}");
                    if ((int)o.StatusCode is 401 or 403 && !HataMetni(s).Contains("model", StringComparison.OrdinalIgnoreCase)) break;   // anahtar geçersiz: diğerleri de olmaz
                    continue;
                }
                using var j = JsonDocument.Parse(s);
                if (!j.RootElement.TryGetProperty("candidates", out var c) || c.GetArrayLength() == 0) { hatalar.Add(model + ": boş yanıt"); continue; }
                var yanit = string.Concat(c[0].GetProperty("content").GetProperty("parts").EnumerateArray()
                    .Where(p => !(p.TryGetProperty("thought", out var th) && th.ValueKind == JsonValueKind.True))
                    .Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : "")).Trim();
                if (yanit == "") { hatalar.Add(model + ": boş yanıt"); continue; }
                if (Ayarlar.A.Gemini.Kullanilan != model) { Ayarlar.A.Gemini.Kullanilan = model; Ayarlar.Kaydet(); Gunluk.Yaz("Gemini modeli: " + model); }
                SonHata = hatalar.Count > 0 ? string.Join(" | ", hatalar) : ""; return yanit;
            }
            catch (Exception e) { hatalar.Add(model + ": " + e.Message); }
        }
        SonHata = string.Join(" | ", hatalar); return null;
    }

    /// <summary>Kısa soru (+ isteğe bağlı PNG). En çok 15 sn'de bir.</summary>
    public static string Sor(string soru, byte[] png = null)
    {
        if (!Hazir) return null;
        lock (kilit) { if (Zaman.Simdi - son < 15) return null; son = Zaman.Simdi; }
        return Uret(soru, png, 600) ?? ("Gemini yanıt vermedi: " + SonHata);
    }
    public const string TANI = "Sen Misa Online (MMORPG) oyunu için yazılmış bir ekran okuma botunun tanı yardımcısısın. Ekte oyunun anlık ekran görüntüsü ve botun son günlük satırları var. " +
        "Botun neden takıldığını ya da neyi okuyamadığını Türkçe, en çok 3 kısa maddeyle söyle. Oyunu oynamayı ya da kural dışı yöntem önerme.\n\nGünlük:\n";
}
