using System.Collections.Concurrent;

namespace MiSABoT;

public record struct Dikdortgen(int X, int Y, int W, int H)
{
    public int Sag => X + W; public int Alt => Y + H;
    public static Dikdortgen Oran(Dikdortgen r, double x1, double y1, double x2, double y2) =>
        new(r.X + (int)(x1 * r.W), r.Y + (int)(y1 * r.H), Math.Max(16, (int)((x2 - x1) * r.W)), Math.Max(12, (int)((y2 - y1) * r.H)));
}

/// <summary>Botun anlık durumu (tüm iş parçacıkları paylaşır). Eski botun D sınıfının karşılığı.</summary>
public static class D
{
    public static volatile bool Calis = true, Acik, Oyunda, Onde, ArkaOkuma, EkranAcik, Sohbet, Gozlem, Kalibrasyonda, Donus, Olu, Binek, Makro;
    public static volatile bool OyBekle, OyKontrol, GirisAday, BaglantiSonrasi, Koyde, KoyYenile, Portal, HedefArkada, KorAktif, Teshis;
    public static double SohbetT;
    public static IntPtr Hwnd; public static Dikdortgen? Rect;
    public static string Mesaj = "Başlıyor…", DurmaSebebi = "", HpKaynak = "renk", GirisEkrani, OcrMotor = "", SonHedefMetin = "";
    public static double Hp, Mp, HpRenk, MpRenk; public static double? HpOcr, MpOcr; public static string HpSayi, MpSayi;
    public static readonly ConcurrentDictionary<string, double> SayiZaman = new() { ["hp"] = 0, ["mp"] = 0 };
    public static readonly ConcurrentDictionary<string, long?> Maks = new() { ["hp"] = null, ["mp"] = null };
    public static readonly ConcurrentDictionary<string, (long? v, int n)> MaksAday = new() { ["hp"] = (null, 0), ["mp"] = (null, 0) };
    public static readonly ConcurrentDictionary<string, Kuyruk<double>> SonOkuma = new() { ["hp"] = new(2), ["mp"] = new(2) };
    public static readonly ConcurrentDictionary<string, double> RenkDusuk = new() { ["hp"] = 0, ["mp"] = 0 };
    public static double SifirT, SonSifirla, OluAdayT, SonAnlik, AracSn;
    public static int? Seviye; public static int SeviyeElle; public static bool SeviyeArtti; public static (int? v, int n) SvAday;
    public static double SonSeviyeBildir;
    public static double? Tp; public static (int? sv, double p)? TpOnceki; public static int TpDusus; public static double TpKazanc, TpTepe;
    public static readonly Kuyruk<(double t, int? sv, double p)> TpGecmis = new(2000);
    // hedef
    public static volatile bool Hedef; public static string HedefAd = "", HedefTur = "normal"; public static int? HedefSv;
    public static double HedefHp = 100, HedefRenkHp, HedefRenkT, HedefOcrT; public static (long a, long b)? HedefHpSayi;
    public static (int x, int y, int tam)? HedefBar;
    public static double? HedefMesafe; public static double MesafeT;
    public static readonly Kuyruk<double> MesafeGecmis = new(2), MesafeHam = new(3);
    public static readonly ConcurrentDictionary<string, ConcurrentDictionary<int, int>> SvSayac = new();
    public static readonly ConcurrentDictionary<string, int> AdSayac = new();
    public static readonly ConcurrentDictionary<string, string> TurOnbellek = new();
    public static double PortalKapaliT; public static double[] PortalIzle;
    // sayaçlar
    public static readonly ConcurrentDictionary<string, double> Son = new();
    public static readonly ConcurrentDictionary<string, int> PotSay = new() { ["hp"] = 0, ["mp"] = 0 };
    public static readonly ConcurrentDictionary<string, int> OyunPot = new() { ["F4"] = 0, ["F5"] = 0 };
    public static readonly ConcurrentDictionary<string, string> PotTus = new();
    public static readonly ConcurrentDictionary<string, int> OcrSay = new() { ["hedef_ok"] = 0, ["hedef_yok"] = 0, ["tp_ok"] = 0, ["tp_yok"] = 0 };
    public static readonly Kuyruk<string> Okunamayan = new(30);
    public static int Oldurme, RedSay; public static double SonOldurmeT, SonHasarT, SonDonus, SonKoyDonus, SonTus, OcrMs, KoyBenzerlik;
    public static string OrnekSebep;
    public static readonly Kuyruk<double> Takilmalar = new(50), UzakTablar = new(50);
    // alan
    public static int AlanOgret; public static double AlanOgretT, AlanDisariT; public static double? AlanSapma; public static bool AlanKayip;
    public static int BinekSay; public static double BinekTaban;
    public static readonly ConcurrentDictionary<string, double> Yuva = new();
    public static readonly ConcurrentDictionary<string, bool> YuvaHazir = new();
    // oyun yardımcısı / C
    public static Metin.OyunYKutu Oy; public static double CSon, FareSon, SonAracFare;
    public static (long a, long b)? TpC; public static List<(double t, long a, long b)> CGecmis = new(), CGecmisTum = new();
    public static (double t, long a, long b)? CAday; public static (double t, double? h5, double? h30, long b)? TpHizSon;
    public static readonly double Baslangic = Zaman.Simdi;

    public static string ModAdi() => Gozlem ? "gozlem" : OyBekle ? "oyun" : Acik ? "arac" : "elle";
    public static void HedefSifirla()
    {
        Portal = false; HedefAd = ""; HedefMesafe = null; HedefHpSayi = null; MesafeGecmis.Temizle(); MesafeHam.Temizle();
    }
}

public static class Zaman
{
    static readonly System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
    static readonly double t0 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
    public static double Unix => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
    /// <summary>Unix saniyesi (tekdüze artar).</summary>
    public static double Simdi => t0 + sw.Elapsed.TotalSeconds;
    public static void Uyu(double sn) { if (sn > 0) Thread.Sleep(TimeSpan.FromSeconds(sn)); }
    public static readonly Random R = new();
    public static double Rast(double a, double b) { lock (R) return a + R.NextDouble() * (b - a); }
    public static int RastInt(int a, int b) { lock (R) return R.Next(a, b + 1); }
    public static double Gauss(double m, double s) { lock (R) { var u = 1 - R.NextDouble(); var v = R.NextDouble(); return m + s * Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); } }
}

/// <summary>Sınırlı, iş parçacığı güvenli kuyruk (deque maxlen).</summary>
public class Kuyruk<T>
{
    readonly LinkedList<T> l = new(); readonly int n;
    public Kuyruk(int n) { this.n = n; }
    public void Ekle(T x) { lock (l) { l.AddLast(x); while (l.Count > n) l.RemoveFirst(); } }
    public void Temizle() { lock (l) l.Clear(); }
    public void SonuSil() { lock (l) if (l.Count > 0) l.RemoveLast(); }
    public List<T> Liste() { lock (l) return l.ToList(); }
    public int Sayi { get { lock (l) return l.Count; } }
}
