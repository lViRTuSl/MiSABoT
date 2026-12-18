namespace MiSABoT;

/// <summary>İşletim sistemi ile tek temas noktası. Windows'ta Windows/WinPlatform; testlerde sahte.</summary>
public interface IPlatform
{
    IntPtr OyunPenceresi(string baslik);
    Dikdortgen? PencereRect(IntPtr h);
    IntPtr OndekiPencere();
    bool OnePlana(IntPtr h);
    Goruntu Yakala(Dikdortgen r);
    bool TusBasili(int vk);
    (int x, int y) Fare();
    void FareMutlak(double x, double y);
    void FareDugme(bool sag, bool yukari);
    void ImlecKoy(int x, int y);
    /// <summary>Tuşları (sanal tuş kodu) tarama kodu olarak basar ya da bırakır.</summary>
    void TusGonder(IList<int> vk, bool yukari);
    bool EkranGorunur(IEnumerable<Dikdortgen> bolgeler);
    /// <summary>Oyun penceresinin içeriği (üstü kapalıyken de) okunabiliyor mu.</summary>
    bool PencereOkunur(IntPtr h);
    void SesCal(byte[] wav);
    void Bip(int hz, int ms);
}

public static class P
{
    public static IPlatform I;
    /// <summary>İnsan gibi tıklama: imleç birkaç adımda yumuşakça gider, kısa durur, basar-bırakır.</summary>
    public static readonly object FareKilit = new();
    /// <summary>Fare işi oyun öndeyken yapılabilir: oyun arka plandaysa kısa süre öne alınır, iş bitince önceki pencere ve imleç geri gelir.</summary>
    static void Onde(Action is_)
    {
        var once = I.OndekiPencere(); bool al = D.Hwnd != IntPtr.Zero && once != D.Hwnd; var (ix, iy) = I.Fare();
        if (al && !I.OnePlana(D.Hwnd)) return;
        try { is_(); }
        finally { if (al) { Zaman.Uyu(0.1); if (once != IntPtr.Zero) I.OnePlana(once); I.ImlecKoy(ix, iy); } }
    }
    public static void Tikla(double x, double y, bool sag = false) => Onde(() => TiklaOnde(x, y, sag));
    static void TiklaOnde(double x, double y, bool sag)
    {
        D.SonAracFare = Zaman.Simdi;
        var (px, py) = I.Fare(); int n = Zaman.RastInt(7, 11); x += Zaman.Rast(-2, 2); y += Zaman.Rast(-2, 2);
        lock (FareKilit)
        {
            for (int i = 1; i <= n; i++)
            {
                double f = (double)i / n; f = f * f * (3 - 2 * f);
                I.FareMutlak(px + (x - px) * f + Zaman.Rast(-1.5, 1.5), py + (y - py) * f + Zaman.Rast(-1.5, 1.5)); Zaman.Uyu(Zaman.Rast(0.012, 0.028));
            }
            I.FareMutlak(x, y); Zaman.Uyu(Zaman.Rast(0.07, 0.14));
            I.FareDugme(sag, false); Zaman.Uyu(Uyum.Clamp(Zaman.Gauss(0.08, 0.015), 0.05, 0.13)); I.FareDugme(sag, true);
        }
    }
    public static void Surukle(double x1, double y1, double x2, double y2, bool yavas = false) => Onde(() => SurukleOnde(x1, y1, x2, y2, yavas));
    static void SurukleOnde(double x1, double y1, double x2, double y2, bool yavas)
    {
        D.SonAracFare = Zaman.Simdi;
        lock (FareKilit)
        {
            I.FareMutlak(x1, y1); Zaman.Uyu(0.15); I.FareDugme(false, false); Zaman.Uyu(yavas ? 0.35 : 0.18);
            int n = yavas ? 30 : 16;
            for (int i = 1; i <= n; i++) { double f = (double)i / n; f = f * f * (3 - 2 * f); I.FareMutlak(x1 + (x2 - x1) * f, y1 + (y2 - y1) * f); Zaman.Uyu(yavas ? 0.03 : 0.015); }
            Zaman.Uyu(yavas ? 0.35 : 0.15); I.FareDugme(false, true);
        }
    }
    /// <summary>Kuyruksuz tek tuş (ör. sayfa kapatma).</summary>
    public static void TusBir(string t)
    {
        var vk = Tuslar.Vkler(t); if (vk.Count == 0) return;
        lock (Klavye.GonderKilit) { I.TusGonder(vk, false); Zaman.Uyu(Zaman.Rast(0.05, 0.1)); I.TusGonder(vk, true); }
    }
}

/// <summary>İnsan gibi klavye: tüm tuşlar tek gönderici iş parçacığından, sırayla ve insan hızında basılır.
/// Öncelik: -1 dönüş · 0 pot · 1 hedef/portal · 2 sürekli (Z,R,E,Q) · 3 beceri/buff.</summary>
public static class Klavye
{
    public const int DONUS = -1, POT = 0, HEDEF = 1, SUREKLI = 2, BECERI = 3;
    static readonly Dictionary<int, double> BAYAT = new() { [HEDEF] = 1.5, [SUREKLI] = 1.0, [BECERI] = 1.2 };
    public static readonly object GonderKilit = new();
    record Is(int Onc, long Sira, double T0, string Anahtar, List<List<string>> Adimlar);
    static readonly PriorityQueue<Is, (int, long)> yigin = new(); static readonly HashSet<string> bekleyen = new(); static long sira; static double sonBirakma;
    static readonly object k = new();
    public static readonly HashSet<string> OyIzinli = new() { "y", "c" };

    public static bool OyKapi(IEnumerable<string> tuslar) => !(D.OyBekle || D.OyKontrol) || D.GirisEkrani != null || tuslar.All(t => OyIzinli.Contains(t.ToLowerInvariant()));
    public static bool Ekle(List<List<string>> adimlar, int onc, string anahtar)
    {
        lock (k)
        {
            if (bekleyen.Contains(anahtar)) return false;
            sira++; bekleyen.Add(anahtar); yigin.Enqueue(new Is(onc, sira, Zaman.Simdi, anahtar, adimlar), (onc, sira)); Monitor.PulseAll(k); return true;
        }
    }
    public static void Temizle() { lock (k) { yigin.Clear(); bekleyen.Clear(); } }
    public static bool Bas(int onc, params string[] tuslar)
    {
        var l = tuslar.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        if (l.Count == 0 || !OyKapi(l)) return false;
        return Ekle(new() { l }, onc, string.Join("+", l.Select(x => x.ToLowerInvariant()).OrderBy(x => x)));
    }
    public static bool Bas(string tus) => Bas(BECERI, tus);
    public static bool Seri(IEnumerable<string> tuslar, int onc = HEDEF, string anahtar = null)
    {
        var l = tuslar.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        if (l.Count == 0 || !OyKapi(l)) return false;
        return Ekle(l.Select(x => new List<string> { x }).ToList(), onc, anahtar ?? string.Join(">", l.Select(x => x.ToLowerInvariant())));
    }
    public static bool Uygun(int onc)
    {
        if (D.Donus && onc != DONUS) return false;
        if (D.GirisEkrani != null || D.GirisAday) return false;
        return D.Calis && D.Acik && D.Oyunda && !D.Sohbet && !D.Gozlem && !D.Kalibrasyonda;
    }
    static void BekleBosluk(double a, double b) { var kalan = sonBirakma + Zaman.Rast(a, b) - Zaman.Simdi; if (kalan > 0) Zaman.Uyu(kalan); }
    static void BasBirak(List<int> sc)
    {
        if (sc.Count == 1) P.I.TusGonder(sc, false);
        else foreach (var x in sc) { P.I.TusGonder(new[] { x }, false); Zaman.Uyu(Zaman.Rast(0.02, 0.05)); }
        Zaman.Uyu(Uyum.Clamp(Zaman.Gauss(0.07, 0.015), 0.045, 0.13));
        if (sc.Count == 1) P.I.TusGonder(sc, true);
        else for (int i = sc.Count - 1; i >= 0; i--) { P.I.TusGonder(new[] { sc[i] }, true); Zaman.Uyu(Zaman.Rast(0.01, 0.03)); }
        sonBirakma = Zaman.Simdi;
    }
    public static void Dongu()
    {
        while (D.Calis)
        {
            Is x;
            lock (k)
            {
                while (yigin.Count == 0 && D.Calis) Monitor.Wait(k, 200);
                if (yigin.Count == 0) continue;
                x = yigin.Dequeue(); bekleyen.Remove(x.Anahtar);
            }
            if (!Uygun(x.Onc)) continue;
            if (BAYAT.TryGetValue(x.Onc, out var b) && Zaman.Simdi - x.T0 > b) continue;
            for (int i = 0; i < x.Adimlar.Count; i++)
            {
                var adim = x.Adimlar[i];
                if (!Uygun(x.Onc) || !OyKapi(adim)) break;
                if (i == 0) BekleBosluk(0.09, 0.16); else BekleBosluk(0.12, 0.22);
                if (!Uygun(x.Onc) || !OyKapi(adim)) break;
                var vk = new List<int>(); foreach (var t in adim) foreach (var v in Tuslar.Vkler(t)) if (!vk.Contains(v)) vk.Add(v);
                if (vk.Count == 0) continue;
                lock (GonderKilit) BasBirak(vk);
            }
        }
    }
}
