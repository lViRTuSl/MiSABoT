using System.Runtime.InteropServices;
using System.Text;

namespace MiSABoT;

/// <summary>
/// Paket okuyan destek sistemi (yalnız PASİF dinleme, Npcap ile). Paket göndermez/değiştirmez, oyun belleğine dokunmaz.
/// Oyunun şifresiz UDP akışından (sunucu portu 10803) okur: bağlantı sağlığı (gecikme, kayıp, kopma), harita adı (PL_*),
/// sunucu mesajları (Msg_*). İsteğe bağlı olarak Iris çözümü için trafiği yerel diske kaydeder (boyut sınırlı).
/// Npcap kurulu değilse kendini kapatır; bot ekrandan okumaya devam eder.
/// </summary>
public static class AgDestek
{
    const int SUNUCU_PORT = 10803;
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool SetDllDirectory(string p);
    [DllImport("wpcap", CharSet = CharSet.Ansi)] static extern int pcap_findalldevs(out IntPtr all, StringBuilder err);
    [DllImport("wpcap")] static extern void pcap_freealldevs(IntPtr all);
    [DllImport("wpcap", CharSet = CharSet.Ansi)] static extern IntPtr pcap_open_live(string dev, int snap, int promisc, int ms, StringBuilder err);
    [DllImport("wpcap")] static extern int pcap_next_ex(IntPtr p, out IntPtr hdr, out IntPtr data);
    [DllImport("wpcap")] static extern int pcap_datalink(IntPtr p);
    [DllImport("wpcap", CharSet = CharSet.Ansi)] static extern int pcap_compile(IntPtr p, IntPtr fp, string s, int opt, uint mask);
    [DllImport("wpcap")] static extern int pcap_setfilter(IntPtr p, IntPtr fp);
    [DllImport("wpcap")] static extern void pcap_freecode(IntPtr fp);
    [DllImport("wpcap")] static extern void pcap_close(IntPtr p);

    public static volatile string Durum = "kapalı";
    public static volatile bool Dinliyor, Kopuk;
    public static double SonGelen, SonGiden, Gecikme = -1, Kayip; public static int GelenHiz, GidenHiz;
    public static string Harita = "", SonMesaj = ""; public static double SonMesajT;

    static readonly object kilit = new();
    static readonly Dictionary<int, double> giden = new();   // seq → gönderim zamanı
    static readonly Kuyruk<double> rtt = new(64);
    static int sonAck = -1, sonGelenSeq = -1; static long gelenSay, kayipSay; static int gSay, cSay; static double hizT;
    static PcapYaz kayit;

    public static void Baslat() => new Thread(Dongu) { IsBackground = true, Name = "ag", Priority = ThreadPriority.BelowNormal }.Start();

    static void Dongu()
    {
        var dir = Path.Combine(Environment.SystemDirectory, "Npcap");
        while (D.Calis)
        {
            if (!Ayarlar.A.AgDestek) { Durum = "kapalı"; Dinliyor = false; Thread.Sleep(2000); continue; }
            if (!File.Exists(Path.Combine(dir, "wpcap.dll"))) { Durum = "Npcap kurulu değil"; Thread.Sleep(10000); continue; }
            try
            {
                SetDllDirectory(dir);
                var ayg = Aygitlar(); if (ayg.Count == 0) { Durum = "ağ bağdaştırıcısı yok"; Thread.Sleep(10000); continue; }
                Durum = "dinliyor"; Dinliyor = true;
                var th = ayg.Select(a => new Thread(() => Dinle(a)) { IsBackground = true, Name = "ag-" + a }).ToList();
                th.ForEach(t => t.Start());
                while (D.Calis && Ayarlar.A.AgDestek && th.Any(t => t.IsAlive)) { Thread.Sleep(500); Izle(); }
                Dinliyor = false; th.ForEach(t => t.Join(1000));
            }
            catch (Exception e) { Durum = "hata: " + e.Message; Dinliyor = false; Gunluk.Yaz("Ağ destek: " + e.Message); Thread.Sleep(15000); }
        }
        lock (kilit) { kayit?.Dispose(); kayit = null; }
    }

    static void Izle()
    {
        double t = Zaman.Simdi;
        lock (kilit) if (t - hizT >= 1) { GelenHiz = (int)(gSay / (t - hizT)); GidenHiz = (int)(cSay / (t - hizT)); gSay = cSay = 0; hizT = t; }
        // Oyun açıkken gelen trafik 5 sn kesilirse ve giden sürüyorsa bağlantı kopmuş olabilir.
        bool k = D.Hwnd != IntPtr.Zero && SonGelen > 0 && t - SonGelen > 5;
        if (k && !Kopuk) { Gunluk.Yaz("Ağ: sunucudan 5 sn veri yok"); Vt.Olay("ag", "kopuk"); }
        Kopuk = k;
        if (Ayarlar.A.AgKayit) KayitDonder(); else lock (kilit) { kayit?.Dispose(); kayit = null; }
    }

    static List<string> Aygitlar()
    {
        var err = new StringBuilder(512); var l = new List<string>();
        if (pcap_findalldevs(out IntPtr all, err) != 0) throw new Exception("Npcap: " + err);
        for (IntPtr d = all; d != IntPtr.Zero; d = Marshal.ReadIntPtr(d))
        {
            string ad = Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(d, 8)); IntPtr adr = Marshal.ReadIntPtr(d, 24); uint fl = (uint)Marshal.ReadInt32(d, 32);
            bool ip4 = false; for (IntPtr a = adr; a != IntPtr.Zero; a = Marshal.ReadIntPtr(a)) { var sa = Marshal.ReadIntPtr(a, 8); if (sa != IntPtr.Zero && Marshal.ReadInt16(sa) == 2) ip4 = true; }
            if ((fl & 1) == 0 && ip4 && ad != null) l.Add(ad);
        }
        pcap_freealldevs(all); return l;
    }

    static void Dinle(string ad)
    {
        var err = new StringBuilder(512); IntPtr p = pcap_open_live(ad, 4096, 0, 100, err); if (p == IntPtr.Zero) return;
        try
        {
            int dl = pcap_datalink(p); IntPtr fp = Marshal.AllocHGlobal(16);
            if (pcap_compile(p, fp, $"udp port {SUNUCU_PORT}", 1, 0xffffffff) == 0) { pcap_setfilter(p, fp); pcap_freecode(fp); }
            Marshal.FreeHGlobal(fp);
            while (D.Calis && Ayarlar.A.AgDestek)
            {
                int r = pcap_next_ex(p, out IntPtr h, out IntPtr data); if (r == 0) continue; if (r < 0) break;
                int cap = Marshal.ReadInt32(h, 8), off;
                if (dl == 1) { if (cap < 42) continue; int et = Marshal.ReadByte(data, 12) << 8 | Marshal.ReadByte(data, 13); off = 14; if (et == 0x8100) { et = Marshal.ReadByte(data, 16) << 8 | Marshal.ReadByte(data, 17); off = 18; } if (et != 0x0800) continue; }
                else off = dl switch { 0 => 4, 12 or 101 or 228 => 0, 113 => 16, _ => -1 };
                if (off < 0 || cap - off < 28) continue;
                var b = new byte[cap - off]; Marshal.Copy(IntPtr.Add(data, off), b, 0, b.Length);
                Isle(b);
            }
        }
        catch (Exception e) { Gunluk.Yaz("Ağ dinleme: " + e.Message); }
        finally { pcap_close(p); }
    }

    /// <summary>IPv4/UDP paketini işler (testlerden de çağrılır).</summary>
    public static void Isle(byte[] b)
    {
        if (b.Length < 28 || (b[0] >> 4) != 4 || b[9] != 17) return;
        int ihl = (b[0] & 15) * 4; if (b.Length < ihl + 8 || ((((b[6] & 0x1F) << 8) | b[7]) != 0)) return;
        int sp = b[ihl] << 8 | b[ihl + 1], dp = b[ihl + 2] << 8 | b[ihl + 3];
        bool gelen = sp == SUNUCU_PORT; if (!gelen && dp != SUNUCU_PORT) return;
        int yo = ihl + 8, yl = b.Length - yo; double t = Zaman.Simdi;
        lock (kilit)
        {
            kayit?.Yaz(b);
            if (gelen) { SonGelen = t; gSay++; } else { SonGiden = t; cSay++; }
            if (UeBaslik(b, yo, yl, out int seq, out int ack))
            {
                if (gelen)
                {
                    if (sonGelenSeq >= 0) { int fark = (seq - sonGelenSeq) & 0x3FFF; if (fark > 0 && fark < 512) { kayipSay += fark - 1; gelenSay += fark; } }
                    sonGelenSeq = seq; Kayip = gelenSay > 50 ? 100.0 * kayipSay / gelenSay : 0;
                    if (gelenSay > 20000) { gelenSay /= 2; kayipSay /= 2; }
                    if (ack != sonAck && giden.TryGetValue(ack, out var gt)) { var ms = (t - gt) * 1000; if (ms >= 0 && ms < 3000) { rtt.Ekle(ms); Gecikme = Ortanca(rtt.Liste()); } }
                    sonAck = ack;
                }
                else { giden[seq] = t; if (giden.Count > 2048) foreach (var k in giden.Where(x => t - x.Value > 5).Select(x => x.Key).ToList()) giden.Remove(k); }
            }
        }
        if (yl >= 12) foreach (var ad in Adlar(b, yo, yl))
            {
                if (ad.StartsWith("PL_")) Harita = ad;
                else if (gelen && ad.StartsWith("Msg_")) { bool yeni = ad != SonMesaj || t - SonMesajT > 3; SonMesaj = ad; SonMesajT = t; if (yeni) Vt.Olay("ag_mesaj", ad); }
            }
    }

    static double Ortanca(List<double> l) { if (l.Count == 0) return -1; l.Sort(); return l[l.Count / 2]; }

    /// <summary>Unreal paket başlığı: 6 bit işleyici, ardından 32 bit (geçmiş 4 | ack 14 | seq 14). Bitler düşük bitten okunur.</summary>
    public static bool UeBaslik(byte[] b, int o, int n, out int seq, out int ack)
    {
        seq = ack = 0; if (n < 6) return false;
        ulong v = 0; for (int i = 0; i < 6; i++) v |= (ulong)b[o + i] << (8 * i);
        uint h = (uint)(v >> 6);
        seq = (int)(h >> 18) & 0x3FFF; ack = (int)(h >> 4) & 0x3FFF; return true;
    }

    /// <summary>0-7 bit kaymalı Unreal adlarını (PL_..., Msg_...) bulur.</summary>
    public static HashSet<string> Adlar(byte[] b, int off, int len)
    {
        var tek = new HashSet<string>(); var s = new byte[len];
        static bool Harf(int c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
        for (int k = 0; k < 8; k++)
        {
            for (int i = 0; i < len; i++) { int x = b[off + i] >> k; if (k > 0 && i + 1 < len) x |= b[off + i + 1] << (8 - k); s[i] = (byte)x; }
            int bas = -1;
            for (int i = 0; i <= len; i++)
            {
                if (i < len && Harf(s[i])) { if (bas < 0) bas = i; continue; }
                if (bas >= 0 && i - bas >= 6)
                {
                    var t = Encoding.ASCII.GetString(s, bas, Math.Min(i - bas, 64));
                    int j = t.IndexOf("PL_", StringComparison.Ordinal); if (j < 0) j = t.IndexOf("Msg_", StringComparison.Ordinal);
                    if (j >= 0) { t = t.Substring(j); if (t.Length >= 6 && t.Count(char.IsLetter) >= 5) tek.Add(t); }
                }
                bas = -1;
            }
        }
        return tek;
    }

    // ---- Araştırma kaydı (Iris çözümü için): kayitlar/ag/<gün>.pcap, toplam 200 MB'ı geçince en eskiler silinir.
    static string kayitGun;
    static void KayitDonder()
    {
        var gun = DateTime.Now.ToString("yyyyMMdd");
        lock (kilit)
        {
            if (kayit != null && kayitGun == gun) return;
            kayit?.Dispose(); kayitGun = gun;
            var k = Path.Combine(Ayarlar.Klasor, "kayitlar", "ag"); Directory.CreateDirectory(k);
            var l = new DirectoryInfo(k).GetFiles("*.pcap").OrderBy(f => f.LastWriteTimeUtc).ToList(); long top = l.Sum(f => f.Length);
            foreach (var f in l) { if (top < 200L << 20) break; top -= f.Length; try { f.Delete(); } catch { } }
            kayit = new PcapYaz(Path.Combine(k, gun + ".pcap"));
        }
    }

    sealed class PcapYaz : IDisposable
    {
        readonly FileStream f;
        public PcapYaz(string yol)
        {
            bool yeni = !File.Exists(yol); f = new FileStream(yol, FileMode.Append, FileAccess.Write, FileShare.Read);
            if (yeni) { var h = new byte[24]; BitConverter.GetBytes(0xa1b2c3d4).CopyTo(h, 0); BitConverter.GetBytes((ushort)2).CopyTo(h, 4); BitConverter.GetBytes((ushort)4).CopyTo(h, 6); BitConverter.GetBytes(65535).CopyTo(h, 16); BitConverter.GetBytes(101).CopyTo(h, 20); f.Write(h, 0, 24); }
        }
        public void Yaz(byte[] b)
        {
            var us = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000; var h = new byte[16];
            BitConverter.GetBytes((uint)(us / 1_000_000)).CopyTo(h, 0); BitConverter.GetBytes((uint)(us % 1_000_000)).CopyTo(h, 4); BitConverter.GetBytes(b.Length).CopyTo(h, 8); BitConverter.GetBytes(b.Length).CopyTo(h, 12);
            f.Write(h, 0, 16); f.Write(b, 0, b.Length);
        }
        public void Dispose() { try { f.Dispose(); } catch { } }
    }
}
