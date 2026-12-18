using System.Text.Json;

namespace MiSABoT;

/// <summary>Giriş noktası. "--bekci pid exe": bekçi kopyası. "--guncellendi" / "--yeniden": kaldığı durumla (çalışıyor/gizli) devam.</summary>
public static class Program
{
    public record DevamBilgi(bool Acik, bool Gizli, double T);
    static string DevamDosya => Path.Combine(Ayarlar.Klasor, "devam.json");
    public static string CikisSebebi = "normal";

    public static void DevamYaz(bool gizli) { try { File.WriteAllText(DevamDosya, JsonSerializer.Serialize(new DevamBilgi(D.Acik, gizli, Zaman.Unix))); } catch { } }
    static DevamBilgi DevamOku()
    {
        try { var d = JsonSerializer.Deserialize<DevamBilgi>(File.ReadAllText(DevamDosya)); File.Delete(DevamDosya); return Zaman.Unix - d.T < 300 ? d : null; } catch { return null; }
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "--bekci") { P.I = new WinPlatform(); Ayarlar.Klasor = Path.GetDirectoryName(args[2]) + Path.DirectorySeparatorChar; Ayarlar.Yukle(); Bekci.Calis(int.Parse(args[1]), args[2]); return; }
        if (args.Length >= 2 && args[0] == "--arsiv-ayikla") { Arsiv.Komut(args); return; }
        if (args.Length >= 2 && args[0] == "--arayuz-testi") { Environment.ExitCode = Arayuz.AnaForm.ArayuzTesti(args[1]); return; }
        if (args.Length >= 2 && args[0] == "--onizleme") { Arayuz.AnaForm.Onizle(args[1], args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 1f); return; }
        bool devamli = args.Contains("--guncellendi") || args.Contains("--yeniden") || args.Contains("--geri");
        using var mx = new Mutex(true, "Global\\MiSABoT", out bool ilk);
        if (!ilk && devamli) { try { ilk = mx.WaitOne(20000); } catch (AbandonedMutexException) { ilk = true; } }
        if (!ilk)
        {   // Otomatik başlatmada (bekçi/güncelleme) ileti gösterme; yalnız elle ikinci kez açılınca bir kez söyle.
            if (devamli) return;
            MessageBox.Show("MiSABoT zaten çalışıyor (saat yanındaki simgeye bakın).", "MiSABoT", MessageBoxButtons.OK, MessageBoxIcon.Information); return;
        }
        
#if !NETFRAMEWORK
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        try { using var g = Graphics.FromHwnd(IntPtr.Zero); Arayuz.Tema.Olcek(g.DpiX / 96f, false); } catch { }
        Application.ThreadException += (_, e) => Motor.Hata("arayuz", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception x) Motor.Hata("cokme", x); };

        P.I = new WinPlatform(); Ayarlar.Yukle(); Vt.Hazirla();
        var devam = devamli ? DevamOku() : null;
        Gunluk.Yaz($"MiSABoT v{Guncelleme.Surum} açıldı" + (args.Length > 0 ? " " + string.Join(" ", args) : ""));
        if (args.Contains("--guncellendi")) { Vt.Olay("guncelleme", "yuklendi " + Guncelleme.Surum); P.I.Bip(1000, 120); P.I.Bip(1300, 120); Uzak.Bildir($"MiSABoT v{Guncelleme.Surum} yüklendi.", "arrow_up"); }
        if (args.Contains("--geri")) Uzak.Bildir("Yeni sürüm açılamadı, önceki sürüme döndüm.", "warning");
        try { if (File.Exists(Guncelleme.EskiExe) && !args.Contains("--guncellendi")) File.Delete(Guncelleme.EskiExe); } catch { }

        var motor = new Motor(); motor.Baslat(); KlavyeKanca.Baslat(); Bekci.Baslat(); AgDestek.Baslat();
        new Thread(() => GuncellemeDongu(motor)) { IsBackground = true, Name = "guncelleme" }.Start();
        var form = new Arayuz.AnaForm(motor, devam);
        Application.Run(form);
        D.Calis = false; Arsiv.Kapat(); if (CikisSebebi != "guncelleme") Bekci.Kalp(cikis: CikisSebebi); Vt.Bosalt(); Gunluk.Yaz("MiSABoT kapandı (" + CikisSebebi + ")");
    }

    /// <summary>5 dk'da bir yeni sürüme bakar; indirilmişse dövüş/dönüş bitince kendini değiştirir.</summary>
    static void GuncellemeDongu(Motor m)
    {
        Zaman.Uyu(30); double son = 0;
        while (D.Calis)
        {
            if (Ayarlar.A.Guncelleme.Otomatik && Zaman.Simdi - son > 300) { son = Zaman.Simdi; Guncelleme.Kontrol(true); }
            if (Ayarlar.A.Guncelleme.Otomatik && Guncelleme.Hazir != null && Motor.UygunAn() && m.Istek.IsEmpty) m.Istek.Enqueue("guncelle");
            Zaman.Uyu(5);
        }
    }
}
