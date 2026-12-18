// MisaKayit — Misa Online için PASİF ağ kaydı + ön analiz.
// Yalnız dinler: oyuna paket göndermez, paket değiştirmez, oyun belleğine dokunmaz.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace MisaKayit;

record struct Anahtar(ulong A, ulong B, byte Pr);

sealed class Paket
{
    public long Us; public bool Giden; public byte Pr;
    public uint Lip, Rip; public ushort Lport, Rport;
    public byte[] Ip; public int YukOff, YukLen; public Anahtar Key;
}

static class N
{
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool SetDllDirectory(string p);
    [DllImport("kernel32")] public static extern uint GetCurrentThreadId();
    [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32")] public static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
    [DllImport("user32")] public static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("iphlpapi")] public static extern uint GetExtendedTcpTable(IntPtr p, ref int size, bool sort, int af, int cls, uint res);
    [DllImport("iphlpapi")] public static extern uint GetExtendedUdpTable(IntPtr p, ref int size, bool sort, int af, int cls, uint res);

    [DllImport("wpcap", CharSet = CharSet.Ansi)] public static extern int pcap_findalldevs(out IntPtr all, StringBuilder err);
    [DllImport("wpcap")] public static extern void pcap_freealldevs(IntPtr all);
    [DllImport("wpcap", CharSet = CharSet.Ansi)] public static extern IntPtr pcap_open_live(string dev, int snap, int promisc, int ms, StringBuilder err);
    [DllImport("wpcap")] public static extern int pcap_next_ex(IntPtr p, out IntPtr hdr, out IntPtr data);
    [DllImport("wpcap")] public static extern int pcap_datalink(IntPtr p);
    [DllImport("wpcap", CharSet = CharSet.Ansi)] public static extern int pcap_compile(IntPtr p, IntPtr fp, string s, int opt, uint mask);
    [DllImport("wpcap")] public static extern int pcap_setfilter(IntPtr p, IntPtr fp);
    [DllImport("wpcap")] public static extern void pcap_freecode(IntPtr fp);
    [DllImport("wpcap")] public static extern void pcap_close(IntPtr p);

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam; public IntPtr lParam; public uint time; public int x, y, pad; }
}

static class Program
{
    static readonly string[] ETIKET = { "Kaydı bitir", "Yaratık öldü", "Eşya/altın topladı", "Beceri kullandı", "İksir içti",
        "Işınlandı / harita değişti", "Sohbete misatest yazdı", "Karakter öldü / dirildi", "Boşta duruyorum", "Diğer" };
    static readonly string[] HARIC = { "misabot", "misayardimci", "misakayit", "chrome", "msedge", "firefox", "opera", "brave",
        "discord", "python", "explorer", "code", "obs", "steam" };
    const long GECIKME = 1_500_000, AZAMI_SURE_SN = 600;

    static volatile bool durdu;
    static readonly object kilit = new();
    static readonly ConcurrentQueue<Paket> bekleyen = new();
    static readonly HashSet<Anahtar> tcpSet = new();
    static readonly HashSet<ushort> udpPort = new();
    static readonly HashSet<uint> yerel = new();
    static readonly List<Paket> kayit = new();
    static readonly List<(long Us, int No)> etiketler = new();
    static readonly List<string> baglantiLog = new();
    static HashSet<int> pidler = new();
    static long baslaUs;
    static uint kisayolTid;
    static string klasor;
    static StreamWriter etiketYaz, olayYaz;
    static readonly Dictionary<string, (int Adet, long Ilk, bool Giden)> adlar = new();
    static int kare, kareAtla;

    static long SimdiUs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000;
    static string Sure(long us) { var s = Math.Max(0, (us - baslaUs) / 1_000_000); return $"{s / 60:00}:{s % 60:00}"; }
    static void Yaz(string s) { lock (kilit) Console.WriteLine(s); }
    static string Ip(uint x) => $"{x & 255}.{(x >> 8) & 255}.{(x >> 16) & 255}.{x >> 24}";
    static ushort Port(uint p) => (ushort)(((p & 0xFF) << 8) | ((p >> 8) & 0xFF));
    static Anahtar Norm(uint a, ushort ap, uint b, ushort bp, byte pr)
    {
        ulong x = ((ulong)a << 16) | ap, y = ((ulong)b << 16) | bp;
        return x <= y ? new Anahtar(x, y, pr) : new Anahtar(y, x, pr);
    }

    static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "MisaKayit - ag kaydi";
        Console.CancelKeyPress += (s, e) => { e.Cancel = true; durdu = true; };
        Yaz("MisaKayit v0.2 — oyun trafiğini yalnız DİNLER (paket göndermez, oyuna dokunmaz).\n");
        try { return Calis(); }
        catch (Exception e) { Yaz("\nHATA: " + e.Message + "\nKapatmak için Enter."); Console.ReadLine(); return 1; }
    }

    static int Calis()
    {
        string npDir = Path.Combine(Environment.SystemDirectory, "Npcap");
        if (!File.Exists(Path.Combine(npDir, "wpcap.dll")))
        {
            Yaz("Npcap kurulu değil. Açılan sayfadan Npcap'i indirip varsayılan ayarlarla kur.");
            Yaz("Kurulum bitince burası kendiliğinden devam eder.");
            try { Process.Start(new ProcessStartInfo("https://npcap.com/#download") { UseShellExecute = true }); } catch { }
            while (!File.Exists(Path.Combine(npDir, "wpcap.dll"))) Thread.Sleep(2000);
            Thread.Sleep(3000);
        }
        N.SetDllDirectory(npDir);

        while ((pidler = OyunPidleri()).Count == 0) { Yaz("Misa Online bekleniyor... (oyunu aç)"); Thread.Sleep(3000); }
        Yaz("Oyun bulundu, kayıt başlıyor. Normal oyna; 10 dakika sonra kendiliğinden biter.");

        klasor = Path.Combine(AppContext.BaseDirectory, "kayitlar", DateTime.Now.ToString("yyyyMMdd_HHmm"));
        Directory.CreateDirectory(klasor);
        etiketYaz = new StreamWriter(Path.Combine(klasor, "etiketler.csv"), false, new UTF8Encoding(true)) { AutoFlush = true };
        etiketYaz.WriteLine("zaman_us;sure;no;etiket");
        olayYaz = new StreamWriter(Path.Combine(klasor, "olaylar.csv"), false, new UTF8Encoding(true)) { AutoFlush = true };
        olayYaz.WriteLine("zaman_us;sure;yon;ad");
        Directory.CreateDirectory(Path.Combine(klasor, "kareler"));

        var aygitlar = Aygitlar();
        if (aygitlar.Count == 0) throw new Exception("Ağ bağdaştırıcısı bulunamadı (Npcap). Bilgisayarı yeniden başlatıp tekrar dene.");
        foreach (var a in aygitlar) foreach (var ip in a.Ipler) yerel.Add(ip);

        baslaUs = SimdiUs();
        var yazici = new PcapYazici(Path.Combine(klasor, "oyun.pcap"));
        TabloYenile();
        var dinleyiciler = aygitlar.Select(a => new Thread(() => Dinle(a.Ad, a.Aciklama)) { IsBackground = true }).ToList();
        dinleyiciler.ForEach(t => t.Start());
        var karar = new Thread(() => Karar(yazici)) { IsBackground = true }; karar.Start();
        var kisa = new Thread(Kisayollar) { IsBackground = true }; kisa.Start();
        var ekran = new Thread(Kareler) { IsBackground = true }; ekran.Start();

        Yaz("\nKAYIT BAŞLADI. Etiket gerekmez: trafik + saniyede 1 oyun karesi birlikte kaydediliyor.");
        Yaz("Işınlan, saldır, öldür, eşya topla, iksir iç... ne yaparsan. Erken bitirmek için Ctrl+Alt+0.");
        Yaz("Oyun penceresi önde olmalı (pencereli ya da kenarlıksız tam ekran). Aşağıda pakette görülen yeni oyun adları canlı yazılır.\n");

        long sonDurum = SimdiUs();
        while (!durdu)
        {
            while (Console.KeyAvailable)
            {
                var k = Console.ReadKey(true);
                if (k.KeyChar >= '0' && k.KeyChar <= '9') Etiket(k.KeyChar - '0');
            }
            Thread.Sleep(50);
            long t = SimdiUs();
            if (t - sonDurum > 30_000_000)
            {
                sonDurum = t; int n; lock (kayit) n = kayit.Count;
                Yaz($"[{Sure(t)}] oyun paketi: {n} · ekran karesi: {kare} · tanınan ad: {adlar.Count} · kalan {Math.Max(0, AZAMI_SURE_SN - (t - baslaUs) / 1_000_000) / 60} dk");
            }
            if ((t - baslaUs) / 1_000_000 > AZAMI_SURE_SN) { Yaz("Süre doldu, kayıt bitiriliyor."); durdu = true; }
        }

        Yaz("\nKayıt bitiriliyor...");
        if (kisayolTid != 0) N.PostThreadMessage(kisayolTid, 0x0012, IntPtr.Zero, IntPtr.Zero);
        karar.Join(5000); ekran.Join(3000);
        yazici.Dispose(); etiketYaz.Dispose(); olayYaz.Dispose();
        File.WriteAllLines(Path.Combine(klasor, "baglantilar.txt"), baglantiLog);
        string rapor = Analiz.Yap(kayit, etiketler, ETIKET, Sure);
        var ad = new StringBuilder($"\n=== Paketlerde görülen oyun adları ({adlar.Count}) · ekran karesi {kare} ===\n");
        foreach (var kv in adlar.OrderBy(k => k.Value.Ilk).Take(300)) ad.AppendLine($"[{Sure(kv.Value.Ilk)}] {(kv.Value.Giden ? "→" : "←")} {kv.Key} ×{kv.Value.Adet}");
        rapor += ad.ToString();
        File.WriteAllText(Path.Combine(klasor, "rapor.txt"), rapor, new UTF8Encoding(true));
        Yaz("\n" + rapor);

        string zip = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"MisaKayit_{Path.GetFileName(klasor)}.zip");
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(klasor, zip);
        Yaz($"\nHAZIR: Masaüstünde {Path.GetFileName(zip)} ({new FileInfo(zip).Length / 1024} KB).");
        Yaz("Bu dosyayı Claude'a sohbete sürükle. Kapatmak için Enter.");
        try { Process.Start("explorer.exe", $"/select,\"{zip}\""); } catch { }
        Console.ReadLine();
        return 0;
    }

    static void Etiket(int no)
    {
        if (no == 0) { durdu = true; return; }
        long t = SimdiUs();
        lock (etiketler) etiketler.Add((t, no));
        try { lock (etiketYaz) etiketYaz.WriteLine($"{t};{Sure(t)};{no};{ETIKET[no]}"); } catch { }
        int adet; lock (etiketler) adet = etiketler.Count(e => e.No == no);
        Yaz($"[{Sure(t)}] etiket {no}: {ETIKET[no]} ({adet}. kez)");
        Task.Run(() => { try { Console.Beep(600 + no * 120, 120); } catch { } });
    }

    static void Kisayollar()
    {
        kisayolTid = N.GetCurrentThreadId();
        int ok = 0;
        for (int i = 0; i <= 9; i++) if (N.RegisterHotKey(IntPtr.Zero, 100 + i, 0x1 | 0x2 | 0x4000, (uint)(0x30 + i))) ok++;
        if (ok < 10) Yaz("! Bazı Ctrl+Alt kısayolları alınamadı (başka program kullanıyor). Bu pencerede rakam tuşları çalışır.");
        while (N.GetMessage(out var m, IntPtr.Zero, 0, 0) > 0)
            if (m.message == 0x0312) { int i = (int)m.wParam - 100; if (i >= 0 && i <= 9) Etiket(i); }
    }

    static void AdTara(Paket p)
    {
        foreach (var a in Adlar.Bul(p.Ip, p.YukOff, p.YukLen))
        {
            try { olayYaz.WriteLine($"{p.Us};{Sure(p.Us)};{(p.Giden ? ">" : "<")};{a}"); } catch { }
            if (adlar.TryGetValue(a, out var v)) { adlar[a] = (v.Adet + 1, v.Ilk, v.Giden); continue; }
            adlar[a] = (1, p.Us, p.Giden);
            Yaz($"[{Sure(p.Us)}] {(p.Giden ? "→" : "←")} {a}");
        }
    }

    static void Kareler()
    {
        var dir = Path.Combine(klasor, "kareler");
        while (!durdu)
        {
            long t = SimdiUs();
            try
            {
                var h = Ekran.Pencere(pidler);
                int r = Ekran.Kaydet(h, Path.Combine(dir, $"{t / 1000}.jpg"), 960, 55);
                if (r == 0) kare++;
                else if (r == 2 && !Ekran.SiyahUyarildi) { Ekran.SiyahUyarildi = true; Yaz("! Ekran karesi siyah geliyor: oyunu 'Kenarlıksız pencere' ya da 'Pencereli' moda al."); }
                else kareAtla++;
            }
            catch (Exception e) { if (kareAtla++ == 0) Yaz("! Ekran karesi alınamadı: " + e.Message); }
            long bekle = 1000 - (SimdiUs() - t) / 1000;
            if (bekle > 0) Thread.Sleep((int)bekle);
        }
    }

    static bool Haric(string n) => HARIC.Any(n.Contains);

    static HashSet<int> OyunPidleri()
    {
        var s = new HashSet<int>();
        foreach (var p in Process.GetProcesses())
        {
            try { var n = p.ProcessName.ToLowerInvariant(); if (n.StartsWith("misa") && !Haric(n)) s.Add(p.Id); }
            catch { }
            finally { p.Dispose(); }
        }
        N.EnumProc f = (h, l) =>
        {
            if (!N.IsWindowVisible(h)) return true;
            var sb = new StringBuilder(256); N.GetWindowText(h, sb, 256);
            if (sb.ToString().Contains("Misa Online", StringComparison.OrdinalIgnoreCase))
            {
                N.GetWindowThreadProcessId(h, out uint pid);
                try { using var pr = Process.GetProcessById((int)pid); if (!Haric(pr.ProcessName.ToLowerInvariant())) s.Add((int)pid); } catch { }
            }
            return true;
        };
        N.EnumWindows(f, IntPtr.Zero);
        GC.KeepAlive(f);
        return s;
    }

    // Oyun süreçlerinin bağlantılarını Windows tablosundan alır; görülen bağlantı oturum boyunca "oyun" sayılır.
    static void TabloYenile()
    {
        int size = 0;
        N.GetExtendedTcpTable(IntPtr.Zero, ref size, false, 2, 5, 0);
        size += 8192; IntPtr buf = Marshal.AllocHGlobal(size);
        try
        {
            if (N.GetExtendedTcpTable(buf, ref size, false, 2, 5, 0) == 0)
            {
                int n = Marshal.ReadInt32(buf);
                for (int i = 0; i < n; i++)
                {
                    IntPtr r = IntPtr.Add(buf, 4 + i * 24);
                    uint la = (uint)Marshal.ReadInt32(r, 4), lp = (uint)Marshal.ReadInt32(r, 8);
                    uint ra = (uint)Marshal.ReadInt32(r, 12), rp = (uint)Marshal.ReadInt32(r, 16);
                    int pid = Marshal.ReadInt32(r, 20);
                    if (ra == 0 || !pidler.Contains(pid)) continue;
                    var k = Norm(la, Port(lp), ra, Port(rp), 6);
                    bool yeni; lock (tcpSet) yeni = tcpSet.Add(k);
                    if (yeni) { var s = $"[{Sure(SimdiUs())}] yeni bağlantı TCP {Ip(ra)}:{Port(rp)} (yerel port {Port(lp)})"; baglantiLog.Add(s); Yaz(s); }
                }
            }
        }
        finally { Marshal.FreeHGlobal(buf); }

        size = 0;
        N.GetExtendedUdpTable(IntPtr.Zero, ref size, false, 2, 1, 0);
        size += 8192; buf = Marshal.AllocHGlobal(size);
        try
        {
            if (N.GetExtendedUdpTable(buf, ref size, false, 2, 1, 0) == 0)
            {
                int n = Marshal.ReadInt32(buf);
                for (int i = 0; i < n; i++)
                {
                    IntPtr r = IntPtr.Add(buf, 4 + i * 12);
                    uint lp = (uint)Marshal.ReadInt32(r, 4); int pid = Marshal.ReadInt32(r, 8);
                    if (!pidler.Contains(pid)) continue;
                    bool yeni; lock (udpPort) yeni = udpPort.Add(Port(lp));
                    if (yeni) { var s = $"[{Sure(SimdiUs())}] oyun UDP portu {Port(lp)}"; baglantiLog.Add(s); Yaz(s); }
                }
            }
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    static List<(string Ad, string Aciklama, List<uint> Ipler)> Aygitlar()
    {
        var err = new StringBuilder(512);
        if (N.pcap_findalldevs(out IntPtr all, err) != 0) throw new Exception("Npcap: " + err);
        var l = new List<(string, string, List<uint>)>();
        for (IntPtr d = all; d != IntPtr.Zero; d = Marshal.ReadIntPtr(d))
        {
            string ad = Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(d, 8));
            string ac = Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(d, 16)) ?? "";
            IntPtr adr = Marshal.ReadIntPtr(d, 24);
            uint flags = (uint)Marshal.ReadInt32(d, 32);
            var ips = new List<uint>();
            for (IntPtr a = adr; a != IntPtr.Zero; a = Marshal.ReadIntPtr(a))
            {
                IntPtr sa = Marshal.ReadIntPtr(a, 8);
                if (sa != IntPtr.Zero && Marshal.ReadInt16(sa) == 2) ips.Add((uint)Marshal.ReadInt32(sa, 4));
            }
            if ((flags & 1) != 0 || ips.Count == 0 || ad == null) continue;
            l.Add((ad, ac, ips));
        }
        N.pcap_freealldevs(all);
        return l;
    }

    static void Dinle(string ad, string ac)
    {
        var err = new StringBuilder(512);
        IntPtr p = N.pcap_open_live(ad, 65535, 0, 100, err);
        if (p == IntPtr.Zero) { Yaz($"! {ac}: açılamadı ({err})"); return; }
        int dl = N.pcap_datalink(p);
        IntPtr fp = Marshal.AllocHGlobal(16);
        if (N.pcap_compile(p, fp, "ip and (tcp or udp)", 1, 0xffffffff) == 0) { N.pcap_setfilter(p, fp); N.pcap_freecode(fp); }
        Marshal.FreeHGlobal(fp);
        while (!durdu)
        {
            int r = N.pcap_next_ex(p, out IntPtr h, out IntPtr data);
            if (r == 0) continue;
            if (r < 0) { Yaz($"! {ac}: dinleme durdu ({r})"); break; }
            uint sec = (uint)Marshal.ReadInt32(h, 0), usec = (uint)Marshal.ReadInt32(h, 4);
            int cap = Marshal.ReadInt32(h, 8);
            int off;
            if (dl == 1)
            {
                if (cap < 34) continue;
                int et = Marshal.ReadByte(data, 12) << 8 | Marshal.ReadByte(data, 13); off = 14;
                if (et == 0x8100) { et = Marshal.ReadByte(data, 16) << 8 | Marshal.ReadByte(data, 17); off = 18; }
                if (et != 0x0800) continue;
            }
            else off = dl switch { 0 => 4, 12 or 101 or 228 => 0, 113 => 16, _ => -1 };
            if (off < 0 || cap - off < 20) continue;
            var b = new byte[cap - off];
            Marshal.Copy(IntPtr.Add(data, off), b, 0, b.Length);
            var pk = Ayristir(b, (long)sec * 1_000_000 + usec);
            if (pk != null) bekleyen.Enqueue(pk);
        }
        N.pcap_close(p);
    }

    static Paket Ayristir(byte[] b, long us)
    {
        if ((b[0] >> 4) != 4) return null;
        int ihl = (b[0] & 15) * 4, top = b[2] << 8 | b[3];
        if (top > b.Length || top < ihl + 8) top = b.Length;
        if ((((b[6] & 0x1F) << 8) | b[7]) != 0) return null;   // parça paketi
        byte pr = b[9];
        uint s = BitConverter.ToUInt32(b, 12), d = BitConverter.ToUInt32(b, 16);
        if (ihl + 8 > top) return null;
        ushort sp = (ushort)(b[ihl] << 8 | b[ihl + 1]), dp = (ushort)(b[ihl + 2] << 8 | b[ihl + 3]);
        int yo;
        if (pr == 6) { if (ihl + 20 > top) return null; yo = ihl + (b[ihl + 12] >> 4) * 4; }
        else if (pr == 17) yo = ihl + 8;
        else return null;
        yo = Math.Min(yo, top);
        bool giden = yerel.Contains(s);
        if (top < b.Length) Array.Resize(ref b, top);
        return new Paket
        {
            Us = us, Giden = giden, Pr = pr, Ip = b, YukOff = yo, YukLen = top - yo,
            Lip = giden ? s : d, Rip = giden ? d : s, Lport = giden ? sp : dp, Rport = giden ? dp : sp,
            Key = Norm(s, sp, d, dp, pr)
        };
    }

    static bool Oyunun(Paket p)
    {
        if (p.Pr == 6) lock (tcpSet) return tcpSet.Contains(p.Key);
        if (!yerel.Contains(p.Lip)) return false;
        lock (udpPort) return udpPort.Contains(p.Lport);
    }

    // Paketler 1,5 sn bekletilir; bu sürede yeni açılan bağlantılar da tabloda görünür, böylece ilk paketler kaybolmaz.
    static void Karar(PcapYazici yazici)
    {
        long sonTablo = 0, sonPid = SimdiUs(), sonFlush = 0;
        while (true)
        {
            bool son = durdu;
            long t = SimdiUs();
            if (t - sonPid > 5_000_000) { sonPid = t; var yeni = OyunPidleri(); if (yeni.Count > 0) pidler = yeni; }
            if (t - sonTablo > 500_000 || son) { sonTablo = t; try { TabloYenile(); } catch { } }
            while (bekleyen.TryPeek(out var p) && (son || t - p.Us > GECIKME))
            {
                bekleyen.TryDequeue(out p);
                if (!Oyunun(p)) continue;
                yazici.Yaz(p);
                lock (kayit) kayit.Add(p);
                if (p.Pr == 17 && p.YukLen > 8) AdTara(p);
            }
            if (t - sonFlush > 1_000_000) { sonFlush = t; yazici.Flush(); }
            if (son) { Thread.Sleep(300); while (bekleyen.TryDequeue(out var p)) if (Oyunun(p)) { yazici.Yaz(p); lock (kayit) kayit.Add(p); } return; }
            Thread.Sleep(100);
        }
    }
}

sealed class PcapYazici : IDisposable
{
    readonly BinaryWriter w;
    public PcapYazici(string yol)
    {
        w = new BinaryWriter(new FileStream(yol, FileMode.Create, FileAccess.Write, FileShare.Read));
        w.Write(0xa1b2c3d4u); w.Write((ushort)2); w.Write((ushort)4); w.Write(0); w.Write(0u); w.Write(65535u); w.Write(101u); // LINKTYPE_RAW
    }
    public void Yaz(Paket p)
    {
        lock (w) { w.Write((uint)(p.Us / 1_000_000)); w.Write((uint)(p.Us % 1_000_000)); w.Write((uint)p.Ip.Length); w.Write((uint)p.Ip.Length); w.Write(p.Ip); }
    }
    public void Flush() { lock (w) w.Flush(); }
    public void Dispose() { lock (w) w.Dispose(); }
}
