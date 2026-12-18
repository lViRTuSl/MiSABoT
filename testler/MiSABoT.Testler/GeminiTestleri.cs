using System.Net;
using Xunit;

namespace MiSABoT.Testler;

/// <summary>Gemini: model sırası (hydrogen > flash), hata olunca sıradakine geçme, elle seçim, analiz yanıtının işlenmesi, ayar sınırları.</summary>
public class GeminiTestleri
{
    class Sahte : HttpMessageHandler
    {
        public readonly List<string> Istenen = new(); public Func<string, (HttpStatusCode, string)> Cevap;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
        {
            var u = r.RequestUri.ToString(); Istenen.Add(u); var (k, s) = Cevap(u);
            return Task.FromResult(new HttpResponseMessage(k) { Content = new StringContent(s) });
        }
    }
    const string LISTE = "{\"models\":[" +
        "{\"name\":\"models/gemini-2.5-flash\",\"supportedGenerationMethods\":[\"generateContent\"]}," +
        "{\"name\":\"models/gemini-3.8-flash\",\"supportedGenerationMethods\":[\"generateContent\"]}," +
        "{\"name\":\"models/gemini-3.5-flash-lite\",\"supportedGenerationMethods\":[\"generateContent\"]}," +
        "{\"name\":\"models/gemini-flash-latest\",\"supportedGenerationMethods\":[\"generateContent\"]}," +
        "{\"name\":\"models/gemini-4-hydrogen\",\"supportedGenerationMethods\":[\"generateContent\"]}," +
        "{\"name\":\"models/gemini-3.8-flash-image\",\"supportedGenerationMethods\":[\"generateContent\"]}," +
        "{\"name\":\"models/text-embedding-004\",\"supportedGenerationMethods\":[\"embedContent\"]}]}";
    static string Yanit(string t) => "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":" + System.Text.Json.JsonSerializer.Serialize(t) + "}]}}]}";

    static Sahte Hazirla()
    {
        Ayarlar.Klasor = Path.Combine(Path.GetTempPath(), "misabot-gemini-" + Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar; Directory.CreateDirectory(Ayarlar.Klasor);
        Ayarlar.A = Ayar.Varsayilan(); Ayarlar.A.Gemini.Aktif = true; Ayarlar.A.Gemini.Anahtar = "deneme-anahtar";
        var s = new Sahte(); Gemini.h = new HttpClient(s); return s;
    }

    [Fact]
    public void SiralamaHydrogenSonraFlash()
    {
        var l = Gemini.Sirala(new[] { "gemini-2.5-flash", "gemini-3.8-flash", "gemini-3.5-flash-lite", "gemini-flash-latest", "gemini-4-hydrogen", "gemini-3.8-flash-image", "gemini-3-flash-preview", "gemini-4-argon" });
        Assert.Equal(new[] { "gemini-4-hydrogen", "gemini-3.8-flash", "gemini-2.5-flash", "gemini-flash-latest", "gemini-3.5-flash-lite", "gemini-3-flash-preview" }, l);
        Assert.Equal("gemini-3.8-flash", Gemini.Sirala(new[] { "gemini-2.5-flash", "gemini-3.8-flash", "gemini-flash-latest" })[0]);
    }

    [Fact]
    public void HataOlunceFlashaDuserVeModeliKaydeder()
    {
        var s = Hazirla();
        s.Cevap = u => u.Contains("/models?") ? (HttpStatusCode.OK, LISTE)
            : u.Contains("hydrogen") ? ((HttpStatusCode)429, "{\"error\":{\"message\":\"quota\"}}")
            : (HttpStatusCode.OK, Yanit("merhaba"));
        Assert.Equal("merhaba", Gemini.Uret("selam"));
        Assert.Equal("gemini-3.8-flash", Ayarlar.A.Gemini.Kullanilan);
        Assert.Contains("gemini-4-hydrogen", Ayarlar.A.Gemini.Modeller);
        Assert.DoesNotContain("text-embedding-004", Ayarlar.A.Gemini.Modeller);
        Assert.All(s.Istenen, u => Assert.DoesNotContain("deneme-anahtar", u));   // anahtar adreste değil başlıkta
    }

    [Fact]
    public void ElleSecilenModelOnce()
    {
        var s = Hazirla(); Ayarlar.A.Gemini.Model = "gemini-2.5-flash";
        s.Cevap = u => u.Contains("/models?") ? (HttpStatusCode.OK, LISTE) : (HttpStatusCode.OK, Yanit("tamam"));
        Assert.Equal("tamam", Gemini.Uret("x"));
        Assert.Contains("gemini-2.5-flash:generateContent", s.Istenen.Last());
    }

    [Fact]
    public void AnahtarGecersizseDigerModelleriDenemez()
    {
        var s = Hazirla();
        s.Cevap = u => u.Contains("/models?") ? (HttpStatusCode.OK, LISTE) : (HttpStatusCode.Forbidden, "{\"error\":{\"message\":\"API key not valid\"}}");
        Assert.Null(Gemini.Uret("x"));
        Assert.Single(s.Istenen, u => u.Contains(":generateContent"));
    }

    [Fact]
    public void AnalizYanitiIslenirBilgiBirikirOneriSinirlanir()
    {
        var s = Hazirla(); Ayarlar.A.Gemini.Modeller = new() { "gemini-3.8-flash" }; Ayarlar.A.Gemini.ModelT = Zaman.Unix;
        File.WriteAllText(Path.Combine(Ayarlar.Klasor, "alan_olcum.txt"), "12:00:00 %35 (1,2px) skor=0,88 uyan=9/9 disari=0\n12:00:01 %80 (9,9px) skor=0,7 uyan=8/9 disari=1\n");
        var json = "{\"ozet\":\"Alan dönüşleri yerinde.\",\"bulgular\":[" +
            "{\"baslik\":\"Can eşiği düşük\",\"aciklama\":\"İksir geç içiliyor.\",\"onem\":3,\"tur\":\"oneri\",\"ayar\":{\"yol\":\"Hp.Esik\",\"deger\":99}}," +
            "{\"baslik\":\"Yasak ayar\",\"aciklama\":\"x\",\"onem\":1,\"tur\":\"oneri\",\"ayar\":{\"yol\":\"Gemini.Anahtar\",\"deger\":1}}]," +
            "\"bilgi\":[\"Oyuncu Ninja, alan yarıçapı 70.\"]}";
        string giden = null;
        s.Cevap = u => (HttpStatusCode.OK, Yanit("```json\n" + json + "\n```"));
        var h = new Sahte { Cevap = s.Cevap }; Gemini.h = new HttpClient(new Yakala(h, b => giden = System.Text.RegularExpressions.Regex.Unescape(b)));
        var oz = Analiz.Calistir("test");
        Assert.Equal("Alan dönüşleri yerinde.", oz);
        Assert.Equal(2, Analiz.Son.Bulgular.Count); Assert.Null(Analiz.Son.Bulgular[1].Ayar);   // izinli olmayan ayar düşürüldü
        Assert.False(Analiz.Son.Bulgular[0].Uygulandi);   // otomatik uygulama kapalı
        Assert.Contains("Oyuncu Ninja", File.ReadAllText(Path.Combine(Ayarlar.Klasor, "gemini_bilgi.json")));
        Assert.True(File.Exists(Path.Combine(Ayarlar.Klasor, "gemini_son.md")));
        Assert.Contains("2 ölçüm, 2 okundu, 0 okunamadı, 1 kez sınır dışında", giden); Assert.DoesNotContain("deneme-anahtar", giden);
        Analiz.Uygula(Analiz.Son.Bulgular[0]);
        Assert.Equal(85, Ayarlar.A.Hp.Esik);   // 99 → izinli üst sınır 85
        // ikinci analizde birikmiş bilgi bağlam olarak gider
        Analiz.Calistir("test2"); Assert.Contains("Önceki analizlerden öğrenilenler", giden);
    }

    class Yakala : DelegatingHandler
    {
        readonly Action<string> f; public Yakala(HttpMessageHandler i, Action<string> f) : base(i) { this.f = f; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c)
        { if (r.Content != null) f(await r.Content.ReadAsStringAsync()); return await base.SendAsync(r, c); }
    }
}
