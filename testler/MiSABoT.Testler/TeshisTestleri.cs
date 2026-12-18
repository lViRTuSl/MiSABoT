using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Xunit;

namespace MiSABoT.Testler;

/// <summary>Teşhis yüklemesi sahte GitHub'a karşı: ilk yüklemede ayrı dal (öksüz commit), sonra tek commit, değişiklik yoksa commit yok,
/// anahtar hiçbir dosyaya girmez, beceri klasörü bir kez yüklenir.</summary>
public class TeshisTestleri
{
    class Sahte : HttpMessageHandler
    {
        public readonly List<(string yontem, string yol, string govde)> Istekler = new();
        public string Ref; public readonly Dictionary<string, string> Bloblar = new(); int n;
        public readonly Dictionary<string, Dictionary<string, string>> Agaclar = new() { ["t0"] = new() };
        readonly Dictionary<string, string> commitAgac = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
        {
            var g = r.Content == null ? "" : await r.Content.ReadAsStringAsync();
            var yol = r.RequestUri!.AbsolutePath.Replace("/repos/lViRTuSl/MiSABoT", ""); Istekler.Add((r.Method.Method, yol, g));
            Assert.Equal("Bearer gizli-anahtar", r.Headers.GetValues("Authorization").Single());
            HttpResponseMessage J(object o, HttpStatusCode k = HttpStatusCode.OK) => new(k) { Content = new StringContent(JsonSerializer.Serialize(o)) };
            using var d = g == "" ? null : JsonDocument.Parse(g); var k0 = d?.RootElement;
            switch (r.Method.Method, yol)
            {
                case ("GET", ""): return J(new { @private = false });
                case ("GET", "/git/ref/heads/teshis"): return Ref == null ? J(new { message = "Not Found" }, HttpStatusCode.NotFound) : J(new { @object = new { sha = Ref } });
                case ("POST", "/git/blobs"): { var b = Encoding.UTF8.GetString(Convert.FromBase64String(k0!.Value.GetProperty("content").GetString()!)); var s = "b" + b.GetHashCode(); Bloblar[s] = b; return J(new { sha = s }, HttpStatusCode.Created); }
                case ("POST", "/git/trees"):
                {
                    var t = k0!.Value.TryGetProperty("base_tree", out var bt) ? new Dictionary<string, string>(Agaclar[bt.GetString()!]) : new();
                    foreach (var e in k0.Value.GetProperty("tree").EnumerateArray()) t[e.GetProperty("path").GetString()!] = e.GetProperty("sha").GetString()!;
                    var ad = Agaclar.FirstOrDefault(x => x.Value.Count == t.Count && !x.Value.Except(t).Any()).Key ?? "t" + ++n; Agaclar[ad] = t; return J(new { sha = ad }, HttpStatusCode.Created);
                }
                case ("POST", "/git/commits"): { var s = "c" + ++n; commitAgac[s] = k0!.Value.GetProperty("tree").GetString()!; return J(new { sha = s }, HttpStatusCode.Created); }
                case ("POST", "/git/refs"): Ref = k0!.Value.GetProperty("sha").GetString(); return J(new { }, HttpStatusCode.Created);
                case ("PATCH", "/git/refs/heads/teshis"): Ref = k0!.Value.GetProperty("sha").GetString(); return J(new { });
            }
            if (r.Method.Method == "GET" && yol.StartsWith("/git/commits/")) return J(new { tree = new { sha = commitAgac[yol.Substring(13)] } });
            return J(new { message = "?" }, HttpStatusCode.NotFound);
        }
        public Dictionary<string, string> Icerik => Agaclar[commitAgac[Ref!]].ToDictionary(x => x.Key, x => Bloblar[x.Value]);
    }

    [Fact]
    public void TesisDaliTekCommitAnahtarsiz()
    {
        Ayarlar.Klasor = Path.Combine(Path.GetTempPath(), "misabot-teshis-" + Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar;
        var b1 = Path.Combine(Ayarlar.Klasor, "ornekler", "beceri_20261218_155000"); Directory.CreateDirectory(b1);
        File.WriteAllText(Path.Combine(b1, "okunan.json"), "[{\"ad\":\"Gölge Akını\"}]"); File.WriteAllText(Path.Combine(b1, "kart1_ad.png"), "PNG1");
        File.WriteAllText(Path.Combine(Ayarlar.Klasor, "hatalar.txt"), string.Join("\n", Enumerable.Range(1, 500).Select(i => "hata " + i)));
        Ayarlar.A = Ayar.Varsayilan(); Ayarlar.A.Teshis.Anahtar = "gizli-anahtar"; Ayarlar.A.Gemini.Anahtar = "gemini-gizli";
        var s = new Sahte(); Teshis.h = new HttpClient(s);

        var m = Teshis.Yukle();
        Assert.StartsWith("Teşhis yüklendi", m);
        Assert.Contains(s.Istekler, i => i.yontem == "POST" && i.yol == "/git/refs");                   // ayrı dal öksüz commit ile açıldı
        Assert.Contains(s.Istekler, i => i.yontem == "POST" && i.yol == "/git/commits" && i.govde.Contains("\"parents\":[]"));
        Assert.DoesNotContain(s.Istekler, i => i.yol.Contains("heads/main") || i.yol.Contains("contents"));
        var ic = s.Icerik;
        Assert.Equal("[{\"ad\":\"Gölge Akını\"}]", ic["beceri/beceri_20261218_155000/okunan.json"]);
        Assert.Contains("README.md", ic.Keys); Assert.Contains("rapor/ayarlar.json", ic.Keys);
        Assert.Equal(300, ic["rapor/hatalar.txt"].Trim().Split('\n').Length);                         // yalnız son 300 satır
        Assert.All(ic.Values, v => { Assert.DoesNotContain("gizli-anahtar", v); Assert.DoesNotContain("gemini-gizli", v); });
        Assert.True(File.Exists(Path.Combine(b1, ".yuklendi")));
        Assert.Equal("gizli-anahtar", Ayarlar.A.Teshis.Anahtar);                                     // ayardaki anahtar bozulmadı

        // İkinci yükleme: beceri klasörü yeniden gönderilmez; yalnız surum.txt değişir -> tek commit, PATCH
        int once = s.Istekler.Count; Thread.Sleep(1100); Teshis.Yukle();
        var ikinci = s.Istekler.Skip(once).ToList();
        Assert.DoesNotContain(ikinci, i => i.govde.Contains(Convert.ToBase64String(Encoding.UTF8.GetBytes("PNG1"))));
        Assert.Single(ikinci, i => i.yol == "/git/commits" && i.yontem == "POST");
        Assert.Contains(ikinci, i => i.yontem == "PATCH");
        Assert.Contains("beceri/beceri_20261218_155000/kart1_ad.png", s.Icerik.Keys);                  // eski dosyalar dalda kaldı

        // Yanlış dal adı reddedilir
        Ayarlar.A.Teshis.Dal = "main"; Assert.Contains("ayrı bir dal", Teshis.Yukle());
        Ayarlar.A.Teshis.Anahtar = ""; Assert.False(Teshis.Hazir);
    }
}
