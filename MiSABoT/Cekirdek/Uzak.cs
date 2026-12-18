using System.Net.Http.Headers;
using System.Text.Json;
namespace MiSABoT;

/// <summary>Telefondan izleme/komut: ntfy (uygulama ya da tarayıcı). Bildirim konusu "misabot-xxxx", komut konusu "...-komut".
/// Eski Android uygulamasının yerini alır: bildirimlerde Durdur/Başlat/Ekran düğmeleri, komutlar 5 sn'de bir okunur.</summary>
public static class Uzak
{
    static readonly HttpClient h = new() { Timeout = TimeSpan.FromSeconds(20) };
    public static Action<string> KomutGeldi;
    public static string Sunucu => Ayarlar.A.Uzak.Sunucu.TrimEnd('/');
    public static string Konu => Ayarlar.A.Uzak.Konu;
    public static string KomutKonu => Konu + "-komut";
    public static string Link => $"{Sunucu}/{Konu}";
    public static string SonHata;
    static string sonId; static double baslangic;

    static HttpRequestMessage Istek(HttpMethod m, string konu, HttpContent c, string baslik, string etiket, bool dugme)
    {
        var r = new HttpRequestMessage(m, $"{Sunucu}/{konu}") { Content = c };
        if (baslik != null) r.Headers.Add("Title", Utf(baslik));
        if (etiket != null) r.Headers.Add("Tags", etiket);
        if (dugme)
        {
            var k = $"{Sunucu}/{KomutKonu}";
            r.Headers.Add("Actions", $"http, Durdur, {k}, body=dur, clear=true; http, Başlat, {k}, body=baslat, clear=true; http, Ekran, {k}, body=ekran".Replace("Başlat", "Baslat"));
        }
        return r;
    }
    static string Utf(string s) => new string(s.Select(ch => ch > 127 ? Metin.TrSade(ch.ToString()).FirstOrDefault('?') : ch).ToArray());

    public static void Bildir(string metin, string etiket = "robot", bool dugme = true, string baslik = "MiSABoT")
    {
        if (!Ayarlar.A.Uzak.Aktif || !Ayarlar.A.Uzak.Bildirim || string.IsNullOrEmpty(Konu)) return;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try { using var r = Istek(HttpMethod.Post, Konu, new StringContent(metin, System.Text.Encoding.UTF8), baslik, etiket, dugme); h.Gonder(r).Dispose(); SonHata = null; }
            catch (Exception e) { SonHata = e.Message; }
        });
    }
    /// <summary>Resim (PNG) gönderir: ekran görüntüsü ya da istatistik grafiği.</summary>
    public static bool Resim(byte[] png, string ad, string mesaj)
    {
        if (string.IsNullOrEmpty(Konu)) return false;
        try
        {
            var c = new ByteArrayContent(png); c.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            using var r = Istek(HttpMethod.Put, Konu, c, "MiSABoT", "camera", true);
            r.Headers.Add("Filename", ad); r.Headers.Add("Message", Utf(mesaj));
            using var o = h.Gonder(r); SonHata = o.IsSuccessStatusCode ? null : o.StatusCode.ToString(); return o.IsSuccessStatusCode;
        }
        catch (Exception e) { SonHata = e.Message; return false; }
    }
    public static bool Test()
    {
        try { using var r = Istek(HttpMethod.Post, Konu, new StringContent("Bağlantı denemesi: çalışıyor ✓", System.Text.Encoding.UTF8), "MiSABoT", "white_check_mark", true); using var o = h.Gonder(r); return o.IsSuccessStatusCode; }
        catch (Exception e) { SonHata = e.Message; return false; }
    }
    /// <summary>Komut konusundaki yeni mesajları okur.</summary>
    public static List<string> Komutlar()
    {
        var l = new List<string>(); if (string.IsNullOrEmpty(Konu)) return l;
        if (baslangic == 0) baslangic = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 2;
        var since = sonId ?? ((long)baslangic).ToString();
        using var o = h.GetAsync($"{Sunucu}/{KomutKonu}/json?poll=1&since={since}").GetAwaiter().GetResult();
        if (!o.IsSuccessStatusCode) return l;
        foreach (var satir in o.Content.ReadAsStringAsync().GetAwaiter().GetResult().Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                using var j = JsonDocument.Parse(satir); var r = j.RootElement;
                if (r.GetProperty("event").GetString() != "message") continue;
                sonId = r.GetProperty("id").GetString();
                if (r.TryGetProperty("message", out var m)) l.Add(m.GetString() ?? "");
            }
            catch { }
        }
        return l;
    }
    public static void Dongu()
    {
        while (D.Calis)
        {
            Zaman.Uyu(5);
            if (!Ayarlar.A.Uzak.Aktif) continue;
            try { foreach (var k in Komutlar()) { Gunluk.Yaz("Telefon komutu: " + k); KomutGeldi?.Invoke(k.Trim()); } SonHata = null; }
            catch (Exception e) { SonHata = e.Message; Zaman.Uyu(25); }
        }
    }
}
