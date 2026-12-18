using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
namespace MiSABoT;

/// <summary>GitHub sürümlerinden (lViRTuSl/MiSABoT, "v2.0.X") kendini günceller: kaldığı yerden indirme, SHA-256 doğrulama,
/// dövüş bitince değişim (çalışan exe .eski olur), yeni sürüm 90 sn içinde sağlıklı olmazsa bekçi eskiye döner.</summary>
public static class Guncelleme
{
    public const string DEPO = "lViRTuSl/MiSABoT";
    public static string Surum => typeof(Guncelleme).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "2.0.0";
    public static string Exe => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "MiSABoT.exe");
    public static string YeniExe => Path.Combine(Path.GetDirectoryName(Exe)!, "MiSABoT.yeni.exe");
    public static string EskiExe => Path.Combine(Path.GetDirectoryName(Exe)!, "MiSABoT.eski.exe");
    public static string Hazir, Bulunan, Durum = "";
    static readonly HttpClient h = new() { Timeout = TimeSpan.FromMinutes(10) };
    static Guncelleme() { h.DefaultRequestHeaders.UserAgent.ParseAdd("MiSABoT-guncelleme"); }

    public record Surumbilgi(string Etiket, string ExeUrl, string ShaUrl, long Boyut);
    public static Surumbilgi EnYeni()
    {
        var js = h.GetStringAsync($"https://api.github.com/repos/{DEPO}/releases?per_page=30").GetAwaiter().GetResult();
        using var j = JsonDocument.Parse(js); Surumbilgi en = null;
        foreach (var r in j.RootElement.EnumerateArray())
        {
            var tag = r.GetProperty("tag_name").GetString() ?? "";
            if (!System.Text.RegularExpressions.Regex.IsMatch(tag, @"^v\d+\.\d+\.\d+$") || r.GetProperty("draft").GetBoolean() || r.GetProperty("prerelease").GetBoolean()) continue;
            string exe = null, sha = null; long b = 0;
            foreach (var a in r.GetProperty("assets").EnumerateArray())
            {
                var ad = a.GetProperty("name").GetString(); var u = a.GetProperty("browser_download_url").GetString();
                if (ad == "MiSABoT.exe") { exe = u; b = a.GetProperty("size").GetInt64(); } else if (ad == "MiSABoT.exe.sha256") sha = u;
            }
            if (exe == null || sha == null) continue;
            if (en == null || Metin.SurumSayi(tag) > Metin.SurumSayi(en.Etiket)) en = new Surumbilgi(tag, exe, sha, b);
        }
        return en;
    }
    public static bool YeniMi(string etiket) => Metin.SurumSayi(etiket) > Metin.SurumSayi("v" + Surum);

    /// <summary>Denetler ve gerekiyorsa indirir. Hazır olunca Hazir = etiket.</summary>
    public static bool Kontrol(bool bildir = false)
    {
        try
        {
            var s = EnYeni(); if (s == null || !YeniMi(s.Etiket)) { Durum = $"Güncel (v{Surum})"; return false; }
            if (Hazir == s.Etiket) return true;
            Bulunan = s.Etiket; Durum = $"{s.Etiket} indiriliyor"; if (bildir) Ses.Soyle("Yeni sürüm bulundu. İndiriliyor.");
            var beklenen = h.GetStringAsync(s.ShaUrl).GetAwaiter().GetResult().Trim().Split(' ', '\t')[0].ToLowerInvariant();
            Indir(s.ExeUrl, YeniExe + ".part", s.Boyut);
            using (var f = File.OpenRead(YeniExe + ".part"))
                if (Convert.ToHexString(SHA256.HashData(f)).ToLowerInvariant() != beklenen) { File.Delete(YeniExe + ".part"); Durum = "İndirilen dosya doğrulanamadı"; return false; }
            File.Move(YeniExe + ".part", YeniExe, true); Hazir = s.Etiket; Durum = $"{s.Etiket} hazır, dövüş bitince yüklenecek";
            Vt.Olay("guncelleme", "indirildi " + s.Etiket); Ses.Soyle("Güncelleme indirildi. Dövüş bitince yüklenecek.");
            return true;
        }
        catch (Exception e) { Durum = "Güncelleme denetlenemedi: " + e.Message; return false; }
    }
    /// <summary>Kesilirse kaldığı yerden sürer (Range).</summary>
    static void Indir(string url, string hedef, long boyut)
    {
        for (int deneme = 0; deneme < 5; deneme++)
        {
            long var_ = File.Exists(hedef) ? new FileInfo(hedef).Length : 0;
            if (boyut > 0 && var_ >= boyut) return;
            try
            {
                var r = new HttpRequestMessage(HttpMethod.Get, url); if (var_ > 0) r.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(var_, null);
                using var o = h.Send(r, HttpCompletionOption.ResponseHeadersRead); o.EnsureSuccessStatusCode();
                bool devam = o.StatusCode == System.Net.HttpStatusCode.PartialContent;
                using var f = new FileStream(hedef, devam ? FileMode.Append : FileMode.Create); o.Content.ReadAsStream().CopyTo(f); return;
            }
            catch { Zaman.Uyu(5 * (deneme + 1)); }
        }
        throw new IOException("indirme tamamlanamadı");
    }
    /// <summary>Hazır sürüme geçer: çalışan exe .eski olur, yenisi yerine konup "--guncellendi" ile başlatılır; bekçi sağlığını izler.</summary>
    public static bool Uygula()
    {
        if (Hazir == null || !File.Exists(YeniExe)) return false;
        try
        {
            Ses.Soyle("Güncelleme yükleniyor. Birkaç saniye içinde geri döneceğim.");
            File.Move(Exe, EskiExe, true); File.Move(YeniExe, Exe, true);
            Bekci.Kalp(cikis: "guncelleme");
            var p = Process.Start(new ProcessStartInfo(Exe, $"--guncellendi {Surum}") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(Exe) });
            Bekci.Kalp(cikis: "guncelleme", yeniPid: p?.Id ?? 0);
            return true;
        }
        catch (Exception e)
        {
            Durum = "Güncelleme uygulanamadı: " + e.Message;
            try { if (!File.Exists(Exe) && File.Exists(EskiExe)) File.Move(EskiExe, Exe); } catch { }
            return false;
        }
    }
}

/// <summary>Bekçi: exe'nin bekci/ klasöründeki kopyası "--bekci" ile çalışır. Ana süreç donarsa (60 sn kalp yok) ya da çökerse yeniden başlatır;
/// güncellemeden sonra yeni sürüm 90 sn içinde "sağlıklı" yazmazsa eski sürüme döner ve telefona bildirir.</summary>
public static class Bekci
{
    public static string Klasor => Path.Combine(Path.GetDirectoryName(Guncelleme.Exe)!, "bekci");
    static string KalpDosya => Path.Combine(Klasor, "kalp.json");
    public record KalpBilgi(int Pid, double T, bool Saglikli, string Cikis, int YeniPid, string Surum);
    static bool saglikli;
    public static void Kalp(bool? sag = null, string cikis = null, int yeniPid = 0)
    {
        try
        {
            if (sag != null) saglikli = sag.Value; Directory.CreateDirectory(Klasor);
            var k = new KalpBilgi(Environment.ProcessId, Zaman.Unix, saglikli, cikis, yeniPid, Guncelleme.Surum);
            File.WriteAllText(KalpDosya + ".tmp", JsonSerializer.Serialize(k)); File.Move(KalpDosya + ".tmp", KalpDosya, true);
        }
        catch { }
    }
    public static KalpBilgi Oku() { try { return JsonSerializer.Deserialize<KalpBilgi>(File.ReadAllText(KalpDosya)); } catch { return null; } }

    /// <summary>Ana süreçten: bekçi kopyasını güncel tutar ve çalışmıyorsa başlatır.</summary>
    public static void Baslat()
    {
        try
        {
            Directory.CreateDirectory(Klasor); var kopya = Path.Combine(Klasor, "MiSABoT.exe");
            using var m = new Mutex(false, "Global\\MiSABoT-bekci", out _);
            bool calisiyor = !m.WaitOne(0); if (!calisiyor) m.ReleaseMutex();
            if (calisiyor) return;
            if (!File.Exists(kopya) || new FileInfo(kopya).Length != new FileInfo(Guncelleme.Exe).Length) File.Copy(Guncelleme.Exe, kopya, true);
            Process.Start(new ProcessStartInfo(kopya, $"--bekci {Environment.ProcessId} \"{Guncelleme.Exe}\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Klasor });
        }
        catch (Exception e) { Gunluk.Yaz("Bekçi başlatılamadı: " + e.Message); }
    }

    static bool Yasiyor(int pid) { try { return !Process.GetProcessById(pid).HasExited; } catch { return false; } }
    static void Oldur(int pid) { try { Process.GetProcessById(pid).Kill(true); } catch { } }
    static int Calistir(string exe, string arg) { try { return Process.Start(new ProcessStartInfo(exe, arg) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) })?.Id ?? 0; } catch { return 0; } }

    /// <summary>Bekçi süreci döngüsü.</summary>
    public static void Calis(int pid, string exe)
    {
        using var m = new Mutex(false, "Global\\MiSABoT-bekci", out _);
        if (!m.WaitOne(0)) return;
        var yeniden = new List<double>(); double izBas = Zaman.Unix; bool guncellemeIzle = false;
        while (true)
        {
            Thread.Sleep(3000);
            var k = Oku(); var t = Zaman.Unix;
            if (Yasiyor(pid))
            {
                if (guncellemeIzle && k != null && k.Pid == pid && k.Saglikli) { guncellemeIzle = false; Gunluk.Yaz("Bekçi: yeni sürüm sağlıklı"); }
                if (guncellemeIzle && t - izBas > 90) { Geri(pid, exe); return; }
                if (k != null && k.Pid == pid && t - k.T > 60 && t - izBas > 60)
                {
                    Oldur(pid); Thread.Sleep(2000); pid = Calistir(exe, "--yeniden"); izBas = Zaman.Unix; Bildir("MiSABoT yanıt vermiyordu, yeniden başlattım.");
                }
                continue;
            }
            if (k?.Cikis == "normal") return;
            if (k?.Cikis == "yeniden") { Thread.Sleep(1500); pid = Calistir(exe, "--yeniden"); izBas = Zaman.Unix; if (pid == 0) return; continue; }
            if (k?.Cikis == "guncelleme")
            {
                if (k.YeniPid > 0 && Yasiyor(k.YeniPid)) { pid = k.YeniPid; guncellemeIzle = true; izBas = t; continue; }
                if (guncellemeIzle || t - k.T < 30) { Geri(0, exe); return; }
            }
            if (guncellemeIzle) { Geri(0, exe); return; }
            yeniden.RemoveAll(x => t - x > 3600);
            if (yeniden.Count >= 5) { Bildir("MiSABoT bir saatte 5 kez kapandı, yeniden başlatmayı bıraktım."); return; }
            yeniden.Add(t); pid = Calistir(exe, "--yeniden"); izBas = Zaman.Unix;
            if (pid == 0) return;
            Bildir("MiSABoT beklenmedik şekilde kapandı, yeniden başlattım.");
        }
    }
    static void Geri(int pid, string exe)
    {
        if (pid > 0) Oldur(pid); Thread.Sleep(1500);
        var eski = Path.Combine(Path.GetDirectoryName(exe)!, "MiSABoT.eski.exe");
        try { if (File.Exists(eski)) { File.Move(exe, exe + ".bozuk", true); File.Move(eski, exe, true); } } catch { }
        Calistir(exe, "--geri");
        Bildir("Yeni sürüm açılamadı. Eski sürüme döndüm.");
    }
    static void Bildir(string s) { try { Ayarlar.Klasor = Path.GetDirectoryName(Path.GetDirectoryName(KalpDosya))!; Ayarlar.Yukle(); Uzak.Bildir(s, "warning", false); Thread.Sleep(3000); } catch { } }
}
