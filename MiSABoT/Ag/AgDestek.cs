using System.Runtime.InteropServices;
using System.Text;

namespace MiSABoT;

/// <summary>
/// Paket okuyan destek sistemi (yalnız PASİF dinleme, Npcap ile). Paket göndermez/değiştirmez, oyun belleğine dokunmaz.
/// Oyunun şifresiz UDP akışından (sunucu portu 10803) okur: bağlantı sağlığı (gecikme, kayıp, kopma), harita adı (PL_*),
/// sunucu mesajları (Msg_*). Veri arşivi açıksa oyunun tüm UDP/TCP trafiğini <see cref="Arsiv"/>e verir (yerel disk, boyut sınırlı).
/// Npcap kurulu değilse kendini kapatır; bot ekrandan okumaya devam eder.
/// </summary>
public static class AgDestek
{
    public const int SUNUCU_PORT = 10803;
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
    }

    static void Izle()
    {
        double t = Zaman.Simdi;
        lock (kilit) if (t - hizT >= 1) { GelenHiz = (int)(gSay / (t - hizT)); GidenHiz = (int)(cSay / (t - hizT)); gSay = cSay = 0; hizT = t; }
        // Oyun açıkken gelen trafik 5 sn kesilirse ve giden sürüyorsa bağlantı kopmuş olabilir.
        bool k = D.Hwnd != IntPtr.Zero && SonGelen > 0 && t - SonGelen > 5;
        if (k && !Kopuk) { Gunluk.Yaz("Ağ: sunucudan 5 sn veri yok"); Vt.Olay("ag", "kopuk"); }
        Kopuk = k;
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
        bool arsiv = Ayarlar.A.AgKayit;   // değişirse dinleme yeniden açılır (süzgeç değişir)
        var err = new StringBuilder(512); IntPtr p = pcap_open_live(ad, arsiv ? 65535 : 4096, 0, 100, err); if (p == IntPtr.Zero) return;
        try
        {
            int dl = pcap_datalink(p); IntPtr fp = Marshal.AllocHGlobal(16);
            if (pcap_compile(p, fp, arsiv ? "ip and (udp or tcp)" : $"udp port {SUNUCU_PORT}", 1, 0xffffffff) == 0) { pcap_setfilter(p, fp); pcap_freecode(fp); }
            Marshal.FreeHGlobal(fp);
            while (D.Calis && Ayarlar.A.AgDestek && Ayarlar.A.AgKayit == arsiv)
            {
                int r = pcap_next_ex(p, out IntPtr h, out IntPtr data); if (r == 0) continue; if (r < 0) break;
                int cap = Marshal.ReadInt32(h, 8), off;
                if (dl == 1) { if (cap < 42) continue; int et = Marshal.ReadByte(data, 12) << 8 | Marshal.ReadByte(data, 13); off = 14; if (et == 0x8100) { et = Marshal.ReadByte(data, 16) << 8 | Marshal.ReadByte(data, 17); off = 18; } if (et != 0x0800) continue; }
                else off = dl switch { 0 => 4, 12 or 101 or 228 => 0, 113 => 16, _ => -1 };
                if (off < 0 || cap - off < 28) continue;
                int n = cap - off;
                if (arsiv)
                {
                    // Başka sürecin bilinen portuysa kopyalamadan at (tarayıcı/indirme trafiği arşive girmesin, yük olmasın).
                    int ihl = (Marshal.ReadByte(data, off) & 15) * 4, sp = -1, dp = -1;
                    if (n >= ihl + 4 && ((Marshal.ReadByte(data, off + 6) & 0x1F) | Marshal.ReadByte(data, off + 7)) == 0)
                    { sp = Marshal.ReadByte(data, off + ihl) << 8 | Marshal.ReadByte(data, off + ihl + 1); dp = Marshal.ReadByte(data, off + ihl + 2) << 8 | Marshal.ReadByte(data, off + ihl + 3); }
                    if (sp >= 0 && Arsiv.Baglantilar.Ele(sp, dp)) continue;
                }
                var b = new byte[n]; Marshal.Copy(IntPtr.Add(data, off), b, 0, n);
                if (arsiv) Arsiv.Ekle((long)(uint)Marshal.ReadInt32(h) * 1_000_000 + (uint)Marshal.ReadInt32(h, 4), b);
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
    static readonly string[] ONEK = { "PL_", "Msg_" };
    public static HashSet<string> Adlar(byte[] b, int off, int len, string[] onekler = null)
    {
        onekler ??= ONEK;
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
                    int j = -1; foreach (var o in onekler) { j = t.IndexOf(o, StringComparison.Ordinal); if (j >= 0) break; }
                    if (j >= 0) { t = t.Substring(j); if (t.Length >= 6 && t.Count(char.IsLetter) >= 5) tek.Add(t); }
                }
                bas = -1;
            }
        }
        return tek;
    }
}
