using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace MiSABoT;

/// <summary>
/// Veri arşivi (yalnız PASİF dinleme): oyun sürecinin tüm IPv4 UDP/TCP trafiğini arka planda toplar, etiketler ve
/// kayitlar/arsiv/&lt;oturum&gt;/parca_NNNN.pcapng.gz olarak sıkıştırıp saklar. Her pakete pcapng yorumu olarak
/// "durum sınıf ayrıntı" yazılır (durum: cozuldu / kismen / bilinmeyen / sifreli). Oturum klasöründe akislar.csv ve oturum.json.
/// Toplam boyut Ayarlar.ArsivMB'yi geçince en eski parçalar silinir. Veri bilgisayardan dışarı gönderilmez.
/// Paket göndermez/değiştirmez, oyun belleğine dokunmaz, şifreli trafiği çözmeye çalışmaz (olduğu gibi saklar).
/// </summary>
public static class Arsiv
{
    public static volatile string Durum = "kapalı";
    public static long Dusen;
    public static ArsivYazici Yazici;
    public static string Kok => Path.Combine(Ayarlar.Klasor, "kayitlar", "arsiv");
    const long BEKLE_US = 1_500_000;   // yeni bağlantının ilk paketleri tablo yenilenmeden gelebilir: 1,5 sn bekletilir

    static readonly ConcurrentQueue<(long us, byte[] b)> kuyruk = new(); static int say; static volatile bool kapatIste; static Thread th; static readonly object tk = new();

    /// <summary>Yakalama iş parçacığından çağrılır; ağır iş yapmaz.</summary>
    public static void Ekle(long us, byte[] b)
    {
        if (Interlocked.Increment(ref say) > 100_000) { Interlocked.Decrement(ref say); Interlocked.Increment(ref Dusen); return; }
        kuyruk.Enqueue((us, b));
        if (th == null) lock (tk) if (th == null) { th = new Thread(Dongu) { IsBackground = true, Name = "arsiv", Priority = ThreadPriority.BelowNormal }; th.Start(); }
    }

    /// <summary>Program kapanırken: kuyruğu boşaltıp açık parçayı düzgün kapatır.</summary>
    public static void Kapat() { try { th?.Join(4000); } catch { } }

    static void Dongu()
    {
        double tablo = 0;
        try
        {
            while (true)
            {
                if (Zaman.Simdi - tablo >= 1) { tablo = Zaman.Simdi; try { Baglantilar.Yenile(); } catch (Exception e) { Durum = "tablo: " + e.Message; } }
                long simdi = ArsivYazici.SimdiUs(); bool bitir = !D.Calis;
                if (Yazici == null && !kuyruk.IsEmpty) Yazici = new ArsivYazici(Kok, () => Ayarlar.A.ArsivMB);
                while (kuyruk.TryPeek(out var x) && (bitir || simdi - x.us > BEKLE_US || simdi - x.us < -5_000_000))
                {
                    kuyruk.TryDequeue(out x); Interlocked.Decrement(ref say);
                    int yon = Baglantilar.Yon(x.b); if (yon != 0) Yazici.Yaz(x.us, x.b, yon > 0);
                }
                Yazici?.Bakim(simdi);
                if (kapatIste) { Yazici?.Kapat(); kapatIste = false; }
                if (Yazici != null && (bitir || !Ayarlar.A.AgKayit) && kuyruk.IsEmpty) Yazici.Kapat();
                Durum = Yazici?.Ozet() ?? "bekliyor";
                if (bitir) break;
                Thread.Sleep(200);
            }
        }
        catch (Exception e) { Durum = "hata: " + e.Message; Gunluk.Yaz("Arşiv: " + e); try { Yazici?.Kapat(); } catch { } }
        lock (tk) th = null;
    }

    // ---------------- Sınıflandırma ----------------
    static readonly string[] ADLAR = { "PL_", "Msg_", "IA_", "W_", "BP_", "Misa" };

    public struct Ip { public int Proto, Sport, Dport, Yo, Yl, Ihl; public uint Kaynak, Hedef; public bool Parca, Ilk; public byte Bayrak; }

    /// <summary>IPv4 + UDP/TCP başlığını ayrıştırır.</summary>
    public static bool Ayristir(byte[] b, out Ip p)
    {
        p = default; if (b.Length < 20 || (b[0] >> 4) != 4) return false;
        p.Ihl = (b[0] & 15) * 4; p.Proto = b[9]; if (p.Ihl < 20 || b.Length < p.Ihl) return false;
        p.Kaynak = (uint)(b[12] << 24 | b[13] << 16 | b[14] << 8 | b[15]); p.Hedef = (uint)(b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19]);
        int fo = ((b[6] & 0x1F) << 8) | b[7]; p.Parca = fo != 0 || (b[6] & 0x20) != 0; p.Ilk = fo == 0;
        if (!p.Ilk) { p.Yo = p.Ihl; p.Yl = b.Length - p.Ihl; return true; }
        if (p.Proto == 17 && b.Length >= p.Ihl + 8) { p.Yo = p.Ihl + 8; }
        else if (p.Proto == 6 && b.Length >= p.Ihl + 20) { p.Yo = p.Ihl + Math.Max(20, (b[p.Ihl + 12] >> 4) * 4); p.Bayrak = b[p.Ihl + 13]; if (p.Yo > b.Length) p.Yo = b.Length; }
        else return false;
        p.Sport = b[p.Ihl] << 8 | b[p.Ihl + 1]; p.Dport = b[p.Ihl + 2] << 8 | b[p.Ihl + 3]; p.Yl = b.Length - p.Yo; return true;
    }

    /// <summary>Paketi etiketler: (durum, sınıf, ayrıntı). Durum: cozuldu / kismen / bilinmeyen / sifreli.</summary>
    public static (string durum, string sinif, string ayrinti) Siniflandir(byte[] b)
    {
        if (!Ayristir(b, out var p)) return ("bilinmeyen", "ip", "");
        if (!p.Ilk) return ("bilinmeyen", "parca", "");
        if (p.Proto == 17)
        {
            if (p.Sport == AgDestek.SUNUCU_PORT || p.Dport == AgDestek.SUNUCU_PORT)
            {
                if (!AgDestek.UeBaslik(b, p.Yo, p.Yl, out int seq, out int ack)) return ("bilinmeyen", "ue-kisa", $"yuk={p.Yl}");
                var a = $"seq={seq} ack={ack}";
                var adlar = p.Yl >= 8 ? AgDestek.Adlar(b, p.Yo, p.Yl, ADLAR) : new HashSet<string>();
                if (adlar.Count > 0) return ("kismen", "ue-ad", a + " ad=" + string.Join(",", adlar.OrderBy(x => x).Take(12)));
                if (p.Yl <= 16) return ("cozuldu", "ue-onay", a);
                return ("bilinmeyen", "ue-iris", a + $" yuk={p.Yl}");
            }
            return Entropi(b, p.Yo, p.Yl) > 7.2 && p.Yl >= 64 ? ("sifreli", "udp-sifreli", $"yuk={p.Yl}") : ("bilinmeyen", "udp", $"yuk={p.Yl}");
        }
        if (p.Yl == 0) return ("cozuldu", "tcp-kontrol", Bayraklar(p.Bayrak));
        int o = p.Yo;
        if (p.Yl >= 5 && b[o] >= 20 && b[o] <= 23 && b[o + 1] == 3 && b[o + 2] <= 4)
        {
            if (b[o] == 22 && p.Yl > 5 && b[o + 5] == 1) { var s = Sni(b, o, p.Yl); return ("sifreli", "tls-merhaba", s != null ? "sni=" + s : ""); }
            return ("sifreli", "tls", $"kayit={b[o]} yuk={p.Yl}");
        }
        var bas = Encoding.ASCII.GetString(b, o, Math.Min(p.Yl, 8));
        if (bas.StartsWith("GET ") || bas.StartsWith("POST ") || bas.StartsWith("HTTP/") || bas.StartsWith("PUT ") || bas.StartsWith("HEAD "))
        {
            int n = 0; while (n < Math.Min(p.Yl, 100) && b[o + n] != '\r' && b[o + n] != '\n') n++;
            return ("cozuldu", "http", Encoding.ASCII.GetString(b, o, n).Replace(' ', '_'));
        }
        return Entropi(b, o, p.Yl) > 7.2 && p.Yl >= 64 ? ("sifreli", "tcp-sifreli", $"yuk={p.Yl}") : ("bilinmeyen", "tcp", $"yuk={p.Yl}");
    }

    static string Bayraklar(byte f) { var s = ""; if ((f & 2) != 0) s += "SYN,"; if ((f & 16) != 0) s += "ACK,"; if ((f & 1) != 0) s += "FIN,"; if ((f & 4) != 0) s += "RST,"; return s.TrimEnd(','); }

    public static double Entropi(byte[] b, int o, int n)
    {
        if (n <= 0) return 0; var c = new int[256]; for (int i = 0; i < n; i++) c[b[o + i]]++;
        double e = 0; foreach (var x in c) if (x > 0) { double q = (double)x / n; e -= q * Math.Log(q, 2); }
        return e;
    }

    /// <summary>TLS ClientHello'dan sunucu adını (SNI) okur; yoksa null.</summary>
    public static string Sni(byte[] b, int o, int n)
    {
        try
        {
            int e = o + n, i = o + 5 + 4 + 2 + 32; if (i >= e) return null;
            i += 1 + b[i]; i += 2 + (b[i] << 8 | b[i + 1]); i += 1 + b[i]; int ue = i + 2 + (b[i] << 8 | b[i + 1]); i += 2; ue = Math.Min(ue, e);
            while (i + 4 <= ue)
            {
                int t = b[i] << 8 | b[i + 1], l = b[i + 2] << 8 | b[i + 3]; i += 4;
                if (t == 0 && i + 5 <= ue) { int sl = b[i + 3] << 8 | b[i + 4]; if (i + 5 + sl <= ue) return Encoding.ASCII.GetString(b, i + 5, sl); }
                i += l;
            }
        }
        catch { }
        return null;
    }

    public static string IpYazi(uint a) => $"{a >> 24}.{(a >> 16) & 255}.{(a >> 8) & 255}.{a & 255}";

    // ---------------- Oyun bağlantıları (Windows tablosundan, PID ile) ----------------
    public static class Baglantilar
    {
        static readonly string[] HARIC = { "misabot", "misayardimci", "misakayit", "chrome", "msedge", "firefox", "opera", "brave", "discord", "python", "explorer", "code", "obs", "steam" };
        [DllImport("iphlpapi")] static extern uint GetExtendedTcpTable(IntPtr p, ref int size, bool sort, int af, int cls, uint res);
        [DllImport("iphlpapi")] static extern uint GetExtendedUdpTable(IntPtr p, ref int size, bool sort, int af, int cls, uint res);
        [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        // anahtar → son görülme (Zaman.Simdi). TCP: yerelPort|uzakIp|uzakPort, UDP: yerelPort. Kapanan bağlantı 60 sn daha sayılır.
        static readonly Dictionary<string, double> tcp = new(), udp = new(); static readonly Dictionary<uint, double> uzakIp = new();
        /// <summary>Başka süreçlerin yerel portları (yakalamada erken eleme için; yalnız değiştirilerek yayınlanır).</summary>
        public static volatile HashSet<int> Diger = new(), Oyun = new();
        static HashSet<int> pid = new(); static double pidT;

        public static void TcpEkle(int lp, uint ra, int rp) { lock (tcp) tcp[$"{lp}|{ra}|{rp}"] = Zaman.Simdi; }
        public static void UdpEkle(int lp) { lock (tcp) udp[lp.ToString()] = Zaman.Simdi; }

        /// <summary>+1 giden, -1 gelen, 0 oyuna ait değil.</summary>
        public static int Yon(byte[] b)
        {
            if (!Ayristir(b, out var p)) return 0;
            lock (tcp)
            {
                if (!p.Ilk) { if (uzakIp.ContainsKey(p.Hedef)) return 1; if (uzakIp.ContainsKey(p.Kaynak)) return -1; return 0; }
                int y = 0;
                if (p.Proto == 17) y = p.Dport == AgDestek.SUNUCU_PORT ? 1 : p.Sport == AgDestek.SUNUCU_PORT ? -1 : udp.ContainsKey(p.Sport.ToString()) ? 1 : udp.ContainsKey(p.Dport.ToString()) ? -1 : 0;
                else if (p.Proto == 6) y = tcp.ContainsKey($"{p.Sport}|{p.Hedef}|{p.Dport}") ? 1 : tcp.ContainsKey($"{p.Dport}|{p.Kaynak}|{p.Sport}") ? -1 : 0;
                if (y != 0) uzakIp[y > 0 ? p.Hedef : p.Kaynak] = Zaman.Simdi;
                return y;
            }
        }

        public static void Yenile()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            double t = Zaman.Simdi;
            if (t - pidT > 5) { pidT = t; pid = OyunPidleri(); }
            var oy = new HashSet<int>(); var di = new HashSet<int>();
            Tablo(true, (lp, ra, rp, pi, st) => { if (pid.Contains(pi)) { if (ra != 0) TcpEkle(lp, ra, rp); oy.Add(lp); } else if (st != 2) di.Add(lp); });
            Tablo(false, (lp, _, _, pi, _) => { if (pid.Contains(pi)) { UdpEkle(lp); oy.Add(lp); } else di.Add(lp); });
            lock (tcp)
            {
                foreach (var s in new[] { tcp, udp }) foreach (var k in s.Where(x => t - x.Value > 60).Select(x => x.Key).ToList()) s.Remove(k);
                foreach (var k in uzakIp.Where(x => t - x.Value > 120).Select(x => x.Key).ToList()) uzakIp.Remove(k);
                foreach (var k in udp.Keys) oy.Add(int.Parse(k)); foreach (var k in tcp.Keys) oy.Add(int.Parse(k.Substring(0, k.IndexOf('|'))));
            }
            di.ExceptWith(oy); Oyun = oy; Diger = di;
        }

        /// <summary>Yakalama iş parçacığında erken eleme: başka sürecin bilinen portu ise ve oyunla ilgisi yoksa at.</summary>
        public static bool Ele(int sp, int dp)
        {
            if (sp == AgDestek.SUNUCU_PORT || dp == AgDestek.SUNUCU_PORT) return false;
            var o = Oyun; if (o.Contains(sp) || o.Contains(dp)) return false;
            var d = Diger; return d.Contains(sp) || d.Contains(dp);
        }

        static void Tablo(bool tcpMi, Action<int, uint, int, int, int> f)
        {
            int size = 0; if (tcpMi) GetExtendedTcpTable(IntPtr.Zero, ref size, false, 2, 5, 0); else GetExtendedUdpTable(IntPtr.Zero, ref size, false, 2, 1, 0);
            size += 8192; IntPtr buf = Marshal.AllocHGlobal(size);
            try
            {
                if ((tcpMi ? GetExtendedTcpTable(buf, ref size, false, 2, 5, 0) : GetExtendedUdpTable(buf, ref size, false, 2, 1, 0)) != 0) return;
                int n = Marshal.ReadInt32(buf);
                for (int i = 0; i < n; i++)
                {
                    if (tcpMi)
                    {
                        IntPtr r = IntPtr.Add(buf, 4 + i * 24);
                        uint ra = (uint)Marshal.ReadInt32(r, 12);
                        f(Port(Marshal.ReadInt32(r, 8)), (ra & 255) << 24 | ((ra >> 8) & 255) << 16 | ((ra >> 16) & 255) << 8 | ra >> 24, Port(Marshal.ReadInt32(r, 16)), Marshal.ReadInt32(r, 20), Marshal.ReadInt32(r));
                    }
                    else { IntPtr r = IntPtr.Add(buf, 4 + i * 12); f(Port(Marshal.ReadInt32(r, 4)), 0, 0, Marshal.ReadInt32(r, 8), 0); }
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
        static int Port(int v) => ((v & 255) << 8) | ((v >> 8) & 255);

        static HashSet<int> OyunPidleri()
        {
            var s = new HashSet<int>();
            if (D.Hwnd != IntPtr.Zero) { GetWindowThreadProcessId(D.Hwnd, out uint p); if (p != 0) s.Add((int)p); }
            foreach (var pr in Process.GetProcesses())
            {
                try { var n = pr.ProcessName.ToLowerInvariant(); if (n.StartsWith("misa") && !HARIC.Any(n.Contains)) s.Add(pr.Id); } catch { }
                finally { pr.Dispose(); }
            }
            return s;
        }
    }

    // ---------------- Dışa aktarma / ayıklama ----------------
    /// <summary>
    /// Arşivden seçilen oturumları tek klasöre çıkarır: trafik.pcap (LINKTYPE_RAW, arac/analiz araçlarıyla uyumlu),
    /// etiketler.csv (her paket: zaman, yön, protokol, uç, boy, durum, sınıf, ayrıntı), akislar.csv ve ozet.txt.
    /// durumFiltre: null = hepsi, ör. "bilinmeyen" ya da "bilinmeyen,kismen". sinifFiltre: ör. "ue-iris".
    /// </summary>
    public static string Ayikla(string kok, string hedef, DateTime? bas = null, string durumFiltre = null, string sinifFiltre = null, long sinirBayt = 1L << 30)
    {
        Directory.CreateDirectory(hedef);
        var durumlar = durumFiltre?.Split(',').Select(x => x.Trim()).Where(x => x != "").ToHashSet(); var siniflar = sinifFiltre?.Split(',').Select(x => x.Trim()).Where(x => x != "").ToHashSet();
        var oturumlar = Directory.Exists(kok) ? new DirectoryInfo(kok).GetDirectories().Where(d => bas == null || d.LastWriteTime >= bas).OrderBy(d => d.Name).ToList() : new();
        long paket = 0, bayt = 0; var say = new Dictionary<string, long>();
        using var pc = new FileStream(Path.Combine(hedef, "trafik.pcap"), FileMode.Create);
        using var csv = new StreamWriter(Path.Combine(hedef, "etiketler.csv"), false, new UTF8Encoding(false));
        var h = new byte[24]; BitConverter.GetBytes(0xa1b2c3d4).CopyTo(h, 0); BitConverter.GetBytes((ushort)2).CopyTo(h, 4); BitConverter.GetBytes((ushort)4).CopyTo(h, 6); BitConverter.GetBytes(65535).CopyTo(h, 16); BitConverter.GetBytes(101).CopyTo(h, 20); pc.Write(h, 0, 24);
        csv.WriteLine("no,oturum,zaman_utc,unix_us,yon,proto,yerel,uzak,boy,durum,sinif,ayrinti");
        var akis = new StringBuilder("oturum,proto,yerel_port,uzak,ilk_utc,son_utc,giden_paket,giden_bayt,gelen_paket,gelen_bayt,sinif,sni\n");
        bool dolu = false;
        foreach (var o in oturumlar)
        {
            var af = Path.Combine(o.FullName, "akislar.csv");
            if (File.Exists(af)) foreach (var l in File.ReadAllLines(af).Skip(1)) akis.Append(o.Name).Append(',').AppendLine(l);
            foreach (var f in o.GetFiles("parca_*.pcapng.gz").OrderBy(f => f.Name))
            {
                foreach (var k in ArsivYazici.Oku(f.FullName))
                {
                    var parca = k.Yorum.Split(new[] { ' ' }, 3); string du = parca[0], si = parca.Length > 1 ? parca[1] : "", ay = parca.Length > 2 ? parca[2] : "";
                    if (durumlar != null && !durumlar.Contains(du)) continue; if (siniflar != null && !siniflar.Contains(si)) continue;
                    if (bayt + k.Veri.Length > sinirBayt) { dolu = true; break; }
                    var r = new byte[16]; BitConverter.GetBytes((uint)(k.Us / 1_000_000)).CopyTo(r, 0); BitConverter.GetBytes((uint)(k.Us % 1_000_000)).CopyTo(r, 4); BitConverter.GetBytes(k.Veri.Length).CopyTo(r, 8); BitConverter.GetBytes(k.Veri.Length).CopyTo(r, 12);
                    pc.Write(r, 0, 16); pc.Write(k.Veri, 0, k.Veri.Length); paket++; bayt += k.Veri.Length;
                    Ayristir(k.Veri, out var p); bool g = k.Giden;
                    string yerel = g ? $"{p.Sport}" : $"{p.Dport}", uzak = g ? $"{IpYazi(p.Hedef)}:{p.Dport}" : $"{IpYazi(p.Kaynak)}:{p.Sport}";
                    csv.WriteLine($"{paket},{o.Name},{DateTimeOffset.FromUnixTimeMilliseconds(k.Us / 1000).UtcDateTime:yyyy-MM-dd HH:mm:ss.fff},{k.Us},{(g ? "giden" : "gelen")},{(p.Proto == 6 ? "tcp" : p.Proto == 17 ? "udp" : p.Proto.ToString())},{yerel},{uzak},{k.Veri.Length},{du},{si},\"{ay.Replace("\"", "'")}\"");
                    say[du + " " + si] = say.TryGetValue(du + " " + si, out var v) ? v + 1 : 1;
                }
                if (dolu) break;
            }
            if (dolu) break;
        }
        File.WriteAllText(Path.Combine(hedef, "akislar.csv"), akis.ToString(), new UTF8Encoding(false));
        var oz = new StringBuilder($"MiSABoT arşiv dışa aktarımı {DateTime.Now:yyyy-MM-dd HH:mm}\nOturum: {oturumlar.Count}  Paket: {paket}  Bayt: {bayt}" + (dolu ? "  (boyut sınırında kesildi)" : "") + $"\nFiltre: durum={durumFiltre ?? "hepsi"} sınıf={sinifFiltre ?? "hepsi"}\n\n");
        foreach (var kv in say.OrderByDescending(x => x.Value)) oz.AppendLine($"{kv.Value,10}  {kv.Key}");
        File.WriteAllText(Path.Combine(hedef, "ozet.txt"), oz.ToString(), new UTF8Encoding(false));
        return $"{oturumlar.Count} oturum, {paket} paket";
    }

    /// <summary>Arayüz düğmesi: son 24 saati dışa aktarıp Masaüstüne zip koyar.</summary>
    public static string MasaustuneAktar(double saat = 24)
    {
        // Açık parça da okunabilsin: yazıcı parçayı kapatır, sonraki pakette yenisini açar.
        if (th != null) { kapatIste = true; for (int i = 0; i < 30 && kapatIste && th != null; i++) Thread.Sleep(100); }
        var gecici = Path.Combine(Path.GetTempPath(), "misabot_arsiv_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        var s = Ayikla(Kok, gecici, DateTime.Now.AddHours(-saat));
        var zip = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"MiSABoT_arsiv_{DateTime.Now:yyyyMMdd_HHmm}.zip");
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(gecici, zip, CompressionLevel.Optimal, false);
        try { Directory.Delete(gecici, true); } catch { }
        try { Process.Start("explorer.exe", $"/select,\"{zip}\""); } catch { }
        return $"Masaüstüne kondu: {Path.GetFileName(zip)} ({s}, {new FileInfo(zip).Length / 1048576.0:0.0} MB)";
    }

    /// <summary>Komut satırı: MiSABoT.exe --arsiv-ayikla &lt;hedef&gt; [saat=0 hepsi] [durum] [sınıf]</summary>
    public static void Komut(string[] a)
    {
        double saat = a.Length > 2 ? double.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture) : 0;
        var s = Ayikla(Kok, a[1], saat > 0 ? DateTime.Now.AddHours(-saat) : null, a.Length > 3 && a[3] != "hepsi" ? a[3] : null, a.Length > 4 ? a[4] : null);
        File.AppendAllText(Path.Combine(a[1], "ozet.txt"), "\n" + s + "\n");
    }
}

/// <summary>Oturumlara bölünmüş, sıkıştırılmış pcapng arşiv yazıcısı (test edilebilir; Windows'a bağımlı değil).</summary>
public sealed class ArsivYazici
{
    public const long OTURUM_ARA_US = 300_000_000, PARCA_US = 300_000_000, PARCA_BAYT = 64L << 20;
    readonly string kok; readonly Func<int> sinirMB;
    string oturum; Stream gz; FileStream dosya; int parcaNo; long parcaBas, parcaBayt, sonUs, oturumBas;
    readonly Dictionary<string, Akis> akislar = new(); readonly Dictionary<string, long> siniflar = new(), durumlar = new();
    public long Paket, Bayt, Bilinmeyen;
    public string Oturum => oturum ?? "";

    class Akis { public string Proto, Uzak, Sinif = "", Sni = ""; public int Yerel; public long Ilk, Son, GP, GB, CP, CB; }

    public ArsivYazici(string kok, Func<int> sinirMB) { this.kok = kok; this.sinirMB = sinirMB; }
    public static long SimdiUs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000;

    public void Yaz(long us, byte[] b, bool giden)
    {
        if (oturum != null && us - sonUs > OTURUM_ARA_US) OturumKapat();
        if (oturum == null) { oturum = DateTimeOffset.FromUnixTimeMilliseconds(us / 1000).LocalDateTime.ToString("yyyy-MM-dd_HH-mm-ss"); parcaNo = 0; oturumBas = us; Paket = Bayt = Bilinmeyen = 0; akislar.Clear(); siniflar.Clear(); durumlar.Clear(); }
        if (gz != null && (us - parcaBas > PARCA_US || parcaBayt > PARCA_BAYT)) ParcaKapat();
        if (gz == null) ParcaAc(us);
        var (du, si, ay) = Arsiv.Siniflandir(b);
        EpbYaz(us, b, giden, $"{du} {si} {ay}".TrimEnd());
        sonUs = Math.Max(sonUs, us); Paket++; Bayt += b.Length; parcaBayt += b.Length; if (du == "bilinmeyen") Bilinmeyen++;
        siniflar[si] = siniflar.TryGetValue(si, out var x) ? x + 1 : 1; durumlar[du] = durumlar.TryGetValue(du, out var y) ? y + 1 : 1;
        if (Arsiv.Ayristir(b, out var p) && p.Ilk)
        {
            int yp = giden ? p.Sport : p.Dport; var uz = giden ? $"{Arsiv.IpYazi(p.Hedef)}:{p.Dport}" : $"{Arsiv.IpYazi(p.Kaynak)}:{p.Sport}"; var pr = p.Proto == 6 ? "tcp" : "udp";
            var k = $"{pr}|{yp}|{uz}";
            if (!akislar.TryGetValue(k, out var a)) akislar[k] = a = new Akis { Proto = pr, Yerel = yp, Uzak = uz, Ilk = us };
            a.Son = us; if (giden) { a.GP++; a.GB += b.Length; } else { a.CP++; a.CB += b.Length; }
            if (a.Sinif == "" && si != "tcp-kontrol") a.Sinif = si;
            if (si == "tls-merhaba" && ay.StartsWith("sni=")) a.Sni = ay.Substring(4);
        }
    }

    /// <summary>Boşta kalan oturumu ve süresi dolan parçayı kapatır.</summary>
    public void Bakim(long simdiUs)
    {
        if (oturum != null && simdiUs - sonUs > OTURUM_ARA_US) OturumKapat();
        else if (gz != null && simdiUs - parcaBas > PARCA_US) ParcaKapat();
    }

    public void Kapat() { if (gz != null) ParcaKapat(); }
    public void OturumKapat() { if (gz != null) ParcaKapat(); oturum = null; }
    public string Ozet() => oturum == null ? "bekliyor" : $"oturum {oturum} · {Paket} paket · {Bayt / 1048576.0:0.0} MB · bilinmeyen %{(Paket > 0 ? 100.0 * Bilinmeyen / Paket : 0):0}";

    void ParcaAc(long us)
    {
        var d = Path.Combine(kok, oturum); Directory.CreateDirectory(d);
        string yol; do yol = Path.Combine(d, $"parca_{++parcaNo:0000}.pcapng.gz"); while (File.Exists(yol));
        dosya = new FileStream(yol, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 1 << 16);
        gz = new BufferedStream(new GZipStream(dosya, CompressionLevel.Fastest), 1 << 16); parcaBas = us; parcaBayt = 0;
        // SHB + IDB (LINKTYPE_RAW 101)
        var app = Encoding.UTF8.GetBytes("MiSABoT v" + Guncelleme.Surum + " pasif arşiv");
        var shb = new MemoryStream(); var w = new BinaryWriter(shb);
        int ol = 4 + Pad(app.Length) + 4, sl = 28 + ol;
        w.Write(0x0A0D0D0A); w.Write(sl); w.Write(0x1A2B3C4D); w.Write((ushort)1); w.Write((ushort)0); w.Write(-1L);
        w.Write((ushort)4); w.Write((ushort)app.Length); w.Write(app); w.Write(new byte[Pad(app.Length) - app.Length]); w.Write(0); w.Write(sl);
        w.Write(1); w.Write(20); w.Write((ushort)101); w.Write((ushort)0); w.Write(0); w.Write(20);
        gz.Write(shb.ToArray(), 0, (int)shb.Length);
    }

    void EpbYaz(long us, byte[] b, bool giden, string yorum)
    {
        var y = Encoding.UTF8.GetBytes(yorum); if (y.Length > 1000) Array.Resize(ref y, 1000);
        int len = 32 + Pad(b.Length) + (4 + Pad(y.Length)) + 8 + 4;
        var m = new byte[len]; int i = 0;
        void I(int v) { BitConverter.GetBytes(v).CopyTo(m, i); i += 4; }
        void S(ushort v) { BitConverter.GetBytes(v).CopyTo(m, i); i += 2; }
        I(6); I(len); I(0); I((int)(us >> 32)); I((int)us); I(b.Length); I(b.Length);
        b.CopyTo(m, i); i += Pad(b.Length);
        S(1); S((ushort)y.Length); y.CopyTo(m, i); i += Pad(y.Length);
        S(2); S(4); I(giden ? 2 : 1);   // epb_flags: 1 gelen, 2 giden
        i += 4;                          // opt_endofopt
        I(len);
        gz.Write(m, 0, len);
    }
    static int Pad(int n) => (n + 3) & ~3;

    void ParcaKapat()
    {
        try { gz?.Dispose(); } catch { }
        gz = null; dosya = null;
        try { OzetYaz(); } catch (Exception e) { Gunluk.Yaz("Arşiv özeti: " + e.Message); }
        try { Sinirla(); } catch (Exception e) { Gunluk.Yaz("Arşiv sınırı: " + e.Message); }
    }

    void OzetYaz()
    {
        var d = Path.Combine(kok, oturum); var sb = new StringBuilder("proto,yerel_port,uzak,ilk_utc,son_utc,giden_paket,giden_bayt,gelen_paket,gelen_bayt,sinif,sni\n");
        string Z(long u) => DateTimeOffset.FromUnixTimeMilliseconds(u / 1000).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss");
        foreach (var a in akislar.Values.OrderBy(x => x.Ilk)) sb.AppendLine($"{a.Proto},{a.Yerel},{a.Uzak},{Z(a.Ilk)},{Z(a.Son)},{a.GP},{a.GB},{a.CP},{a.CB},{a.Sinif},{a.Sni}");
        File.WriteAllText(Path.Combine(d, "akislar.csv"), sb.ToString(), new UTF8Encoding(false));
        var j = new Dictionary<string, object>
        {
            ["surum"] = Guncelleme.Surum, ["baslangic_utc"] = Z(oturumBas), ["son_utc"] = Z(sonUs), ["paket"] = Paket, ["bayt"] = Bayt,
            ["parca"] = parcaNo, ["durumlar"] = durumlar, ["siniflar"] = siniflar, ["akis"] = akislar.Count,
            ["aciklama"] = "Pasif kayıt. Her paketin pcapng yorumu: 'durum sınıf ayrıntı'. durum: cozuldu/kismen/bilinmeyen/sifreli. epb_flags: 1 gelen, 2 giden."
        };
        File.WriteAllText(Path.Combine(d, "oturum.json"), JsonSerializer.Serialize(j, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), new UTF8Encoding(false));
    }

    /// <summary>Toplam boyut sınırı: en eski parçalardan siler (açık parçaya dokunmaz), boş oturum klasörlerini kaldırır.</summary>
    void Sinirla()
    {
        long sinir = Math.Max(16, sinirMB()) * 1048576L; if (!Directory.Exists(kok)) return;
        var l = new DirectoryInfo(kok).GetFiles("parca_*.pcapng.gz", SearchOption.AllDirectories).OrderBy(f => f.Directory.Name).ThenBy(f => f.Name).ToList();
        long top = l.Sum(f => f.Length);
        foreach (var f in l) { if (top <= sinir) break; if (dosya != null && f.FullName == dosya.Name) continue; top -= f.Length; try { f.Delete(); } catch { } }
        foreach (var d in new DirectoryInfo(kok).GetDirectories())
            if (d.Name != oturum && d.GetFiles("parca_*.pcapng.gz").Length == 0) try { d.Delete(true); } catch { }
    }

    public struct Kayit { public long Us; public bool Giden; public byte[] Veri; public string Yorum; }

    /// <summary>pcapng(.gz) parçasını okur; yarım kalan (kapanmamış) dosyada okunabildiği kadarını verir.</summary>
    public static IEnumerable<Kayit> Oku(string yol)
    {
        using var f = File.Open(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        Stream s = yol.EndsWith(".gz") ? new GZipStream(f, CompressionMode.Decompress) : f;
        using var r = new BinaryReader(s);
        while (true)
        {
            int tip, len; byte[] g;
            try { tip = r.ReadInt32(); len = r.ReadInt32(); if (len < 12 || len > 1 << 20) yield break; g = r.ReadBytes(len - 8); if (g.Length < len - 8) yield break; }
            catch { yield break; }
            if (tip != 6) continue;
            var k = new Kayit { Us = (long)(uint)BitConverter.ToInt32(g, 4) << 32 | (uint)BitConverter.ToInt32(g, 8), Yorum = "" };
            int cap = BitConverter.ToInt32(g, 12); k.Veri = new byte[cap]; Array.Copy(g, 20, k.Veri, 0, cap);
            int i = 20 + Pad(cap);
            while (i + 4 <= g.Length - 4)
            {
                int kod = BitConverter.ToUInt16(g, i), ol = BitConverter.ToUInt16(g, i + 2); i += 4; if (kod == 0) break;
                if (kod == 1) k.Yorum = Encoding.UTF8.GetString(g, i, ol); else if (kod == 2) k.Giden = (BitConverter.ToInt32(g, i) & 3) == 2;
                i += Pad(ol);
            }
            yield return k;
        }
    }
}
