using System.Drawing;
using System.Drawing.Imaging;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace MiSABoT;

/// <summary>Teşhis dosyalarını (beceri okumaları, özet, hata ve günlük sonu, anahtarsız ayarlar) GitHub deposunun ayrı "teshis" dalına
/// tek commit'te yükler (eski botun raporlar/RAPOR.md yöntemi, Git Data API ile; dal kodla ilgisiz, derleme tetiklemez).
/// Erdem 18 Ara: "şimdilik mevcut depoya yükle. sonra depoyu dışarıya kapatırız." Anahtar yalnız ayar dosyasında durur.
/// Paket arşivi ve veritabanı yüklenmez.</summary>
public static class Teshis
{
    public static string Durum = "";
    public static HttpClient h = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(60) }; // testte sahte sunucu
    static int calisiyor;
    static TeshisAyar T => Ayarlar.A.Teshis;
    public static bool Hazir => T.Aktif && Regex.IsMatch(T.Depo ?? "", @"^[\w.-]+/[\w.-]+$") && !string.IsNullOrWhiteSpace(T.Anahtar);
    static string Ornekler => Path.Combine(Ayarlar.Klasor, "ornekler");

    static JsonElement Api(HttpMethod m, string yol, object govde = null, bool yok404 = false)
    {
        var r = new HttpRequestMessage(m, $"https://api.github.com/repos/{T.Depo.Trim()}/{yol}");
        r.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json"); r.Headers.TryAddWithoutValidation("User-Agent", "MiSABoT-teshis");
        r.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28"); r.Headers.TryAddWithoutValidation("Authorization", "Bearer " + T.Anahtar.Trim());
        if (govde != null) r.Content = new StringContent(JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json");
        using var y = h.SendAsync(r).GetAwaiter().GetResult(); var s = y.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        int k = (int)y.StatusCode;
        if (yok404 && (k == 404 || k == 409)) return default;
        if (k == 401) throw new Exception("erişim anahtarı geçersiz ya da süresi dolmuş");
        if (k == 403 || k == 404) throw new Exception($"depo bulunamadı ya da anahtarın yazma izni yok (HTTP {k})");
        if (k >= 300) throw new Exception($"GitHub HTTP {k}");
        return string.IsNullOrEmpty(s) ? default : JsonDocument.Parse(s).RootElement.Clone();
    }

    /// <summary>Depoya erişimi ve özel olduğunu denetler.</summary>
    public static string Dene()
    {
        if (!Hazir) return "Depo (kullanıcı/depo) ve erişim anahtarını girin.";
        try
        {
            var ozel = Api(HttpMethod.Get, "").GetProperty("private").GetBoolean();
            return "Bağlantı tamam" + (ozel ? "" : " (depo herkese açık)") + ". " + Yukle();
        }
        catch (Exception e) { return "Bağlanamadı: " + e.Message; }
    }

    /// <summary>Arka planda yükler (zaten çalışıyorsa ya da ayar yoksa hiçbir şey yapmaz).</summary>
    public static void Arkada(int gecikmeSn = 0)
    {
        if (!Hazir) return;
        Task.Run(() => { if (gecikmeSn > 0) Thread.Sleep(gecikmeSn * 1000); try { Yukle(); } catch { } });
    }

    public static string Yukle()
    {
        if (!Hazir) return Durum = "Teşhis yükleme kapalı (depo ya da anahtar yok).";
        if (Interlocked.Exchange(ref calisiyor, 1) == 1) return Durum;
        try
        {
            var dosyalar = new Dictionary<string, byte[]>(); var bekleyen = new List<string>();
            if (Directory.Exists(Ornekler))
                foreach (var d in new DirectoryInfo(Ornekler).GetDirectories().Where(d => d.Name.StartsWith("beceri_") || d.Name.StartsWith("alan_") || d.Name.StartsWith("mini_")).OrderBy(d => d.Name))
                {
                    if (File.Exists(Path.Combine(d.FullName, ".yuklendi"))) continue;
                    foreach (var f in d.GetFiles().Where(f => !f.Name.StartsWith(".")))
                        if (f.Name == "v_sayfasi.png") dosyalar[$"{d.Name.Split('_')[0]}/{d.Name}/v_sayfasi.jpg"] = Jpeg(f.FullName);
                        else if (f.Length < 3_000_000) dosyalar[$"{d.Name.Split('_')[0]}/{d.Name}/{f.Name}"] = File.ReadAllBytes(f.FullName);
                    bekleyen.Add(d.FullName);
                }
            void Son(string ad, string hedef, int satir)
            {
                var p = Path.Combine(Ayarlar.Klasor, ad); if (!File.Exists(p)) return;
                try { string[] l; using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var sr = new StreamReader(fs, Encoding.UTF8)) l = sr.ReadToEnd().Replace("\r", "").Split('\n'); dosyalar[hedef] = Encoding.UTF8.GetBytes(string.Join("\n", l.Skip(Math.Max(0, l.Length - satir))) + "\n"); } catch { }
            }
            Son("misabot_ozet.md", "rapor/OZET.md", 400); Son("hatalar.txt", "rapor/hatalar.txt", 300); Son("gunluk.txt", "rapor/gunluk.txt", 300); Son("alan_olcum.txt", "rapor/alan_olcum.txt", 900); Son("gemini_son.md", "rapor/gemini_son.md", 400); Son("gemini_bilgi.json", "rapor/gemini_bilgi.json", 200);
            var ayar = JsonSerializer.Deserialize<Ayar>(JsonSerializer.Serialize(Ayarlar.A, Ayarlar.J), Ayarlar.J);
            ayar.Gemini.Anahtar = ""; ayar.Uzak.Konu = ""; ayar.Teshis.Anahtar = "";
            dosyalar["rapor/ayarlar.json"] = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ayar, Ayarlar.J));
            dosyalar["rapor/surum.txt"] = Encoding.UTF8.GetBytes($"MiSABoT v{Guncelleme.Surum}\n{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n");
            int n = Gonder(dosyalar, $"Teşhis v{Guncelleme.Surum} {DateTime.Now:yyyy-MM-dd HH:mm}" + (bekleyen.Count > 0 ? $" (+{bekleyen.Count} teşhis klasörü)" : ""));
            foreach (var b in bekleyen) try { File.WriteAllText(Path.Combine(b, ".yuklendi"), DateTime.Now.ToString("s")); } catch { }
            return Durum = $"Teşhis yüklendi {DateTime.Now:HH:mm}" + (n == 0 ? " (değişiklik yok)" : bekleyen.Count > 0 ? $": {bekleyen.Count} yeni teşhis klasörü" : "");
        }
        catch (Exception e) { return Durum = "Teşhis yüklenemedi: " + e.Message; }
        finally { Interlocked.Exchange(ref calisiyor, 0); }
    }

    /// <summary>Tüm dosyaları tek commit'te yazar; ağaç değişmediyse commit atmaz. Boş depoyu README ile başlatır.</summary>
    static int Gonder(Dictionary<string, byte[]> dosyalar, string mesaj)
    {
        string dal = string.IsNullOrWhiteSpace(T.Dal) ? "teshis" : T.Dal.Trim();
        if (dal is "main" or "master" or "onizleme") throw new Exception("teşhis için ayrı bir dal girin (ör. teshis)");
        var r = Api(HttpMethod.Get, $"git/ref/heads/{dal}", yok404: true);
        string ust = null, agac = null;
        if (r.ValueKind == JsonValueKind.Object)
        {
            ust = r.GetProperty("object").GetProperty("sha").GetString();
            agac = Api(HttpMethod.Get, $"git/commits/{ust}").GetProperty("tree").GetProperty("sha").GetString();
        }
        else dosyalar["README.md"] = Encoding.UTF8.GetBytes("# MiSABoT teşhis\n\nBotun kendi yüklediği teşhis dosyaları. Kodla ilgisiz ayrı dal.\n");
        var girdi = dosyalar.Select(kv => new { path = kv.Key, mode = "100644", type = "blob",
            sha = Api(HttpMethod.Post, "git/blobs", new { content = Convert.ToBase64String(kv.Value), encoding = "base64" }).GetProperty("sha").GetString() }).ToList();
        var yeni = Api(HttpMethod.Post, "git/trees", agac == null ? new { tree = girdi } : (object)new { base_tree = agac, tree = girdi }).GetProperty("sha").GetString();
        if (yeni == agac) return 0;
        var c = Api(HttpMethod.Post, "git/commits", new { message = mesaj, tree = yeni, parents = ust == null ? new string[0] : new[] { ust } }).GetProperty("sha").GetString();
        if (ust == null) Api(HttpMethod.Post, "git/refs", new { @ref = "refs/heads/" + dal, sha = c });
        else Api(new HttpMethod("PATCH"), $"git/refs/heads/{dal}", new { sha = c });
        return dosyalar.Count;
    }

    static byte[] Jpeg(string png)
    {
        try
        {
            using var b = new Bitmap(png); using var ms = new MemoryStream();
            var kod = ImageCodecInfo.GetImageEncoders().First(e => e.FormatID == ImageFormat.Jpeg.Guid);
            using var p = new EncoderParameters(1); p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L);
            b.Save(ms, kod, p); return ms.ToArray();
        }
        catch { return File.ReadAllBytes(png); }
    }
}
