using System.Reflection;
namespace MiSABoT;

/// <summary>Gömülü şablon resimleri (Kaynaklar/sablon).</summary>
public static class Sablon
{
    static readonly Dictionary<string, Gri> onbellek = new();
    public static Gri Al(string ad)
    {
        lock (onbellek)
        {
            if (onbellek.TryGetValue(ad, out var g)) return g;
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream($"sablon.{ad}.png");
            if (s == null) return null;
            using var ms = new MemoryStream(); s.CopyTo(ms);
            return onbellek[ad] = Png.GriCoz(ms.ToArray());
        }
    }
}

/// <summary>Alan (av bölgesinde kalma), köy algısı, gözlem, iksir sayımı, binek.</summary>
public partial class Motor
{
    static string Yol(string ad) => Path.Combine(Ayarlar.Klasor, ad);
    Dikdortgen? mini; double miniT; Dikdortgen? miniAday; double miniAdayT; Gri alanRef, haritaRef, dugmeRef; double refT = -1;
    double haritaOlcek = 1;

    // ---------- gözlem: oyuncu kendisi oynarken hangi yuvayı ne zaman kullandığını öğrenir ----------
    void GozlemDongu()
    {
        var gecmis = new Dictionary<string, Kuyruk<double>>(); var taban = new Dictionary<string, double>(); var dusuk = new Dictionary<string, int>();
        while (D.Calis)
        {
            Zaman.Uyu(0.1); D.Gozlem = a.GozlemModu;
            if (!D.Oyunda || D.Rect == null || D.GirisEkrani != null) continue;
            var r = D.Rect.Value; int rr = Math.Max(4, (int)(a_YuvaBoy * r.W));
            var serit = Yakala(r.X + (int)(0.29 * r.W), r.Y + (int)(Karar.YUVA_Y * r.H) - rr - 2, (int)(0.34 * r.W), 2 * rr + 4);
            if (serit == null) continue;
            int ox = r.X + (int)(0.29 * r.W), oy = r.Y + (int)(Karar.YUVA_Y * r.H) - rr - 2;
            foreach (var (k, xo) in Karar.YUVA.Select(x => (x.Key, x.Value)))
            {
                int cx = r.X + (int)(xo * r.W) - ox, cy = rr + 2;
                var p = serit.Kirp(cx - rr, cy - rr, 2 * rr, 2 * rr); double v = Okuma.OrtaParlaklik(p, 0.55);
                if (!gecmis.TryGetValue(k, out var g)) gecmis[k] = g = new Kuyruk<double>(600);
                g.Ekle(v); var l = g.Liste(); if (l.Count < 50) continue;
                var s = l.OrderBy(x => x).ToList(); double tb = s[(int)(s.Count * 0.85)]; taban[k] = tb; if (tb < 25) continue;
                bool hazir = D.YuvaHazir.GetValueOrDefault(k, true); double t = Zaman.Simdi;
                if (hazir && v < 0.62 * tb) { dusuk[k] = dusuk.GetValueOrDefault(k) + 1; if (dusuk[k] >= 2) { D.Yuva[k] = t; D.YuvaHazir[k] = false; dusuk[k] = 0; Vt.Olay("ekran_kullan", k, D.ModAdi()); } }
                else dusuk[k] = 0;
                if (!hazir && v >= 0.85 * tb)
                {
                    D.YuvaHazir[k] = true; double sure = t - D.Yuva.GetValueOrDefault(k, t);
                    if (sure >= 0.5 && sure <= 300) Vt.Olay("ekran_bekleme", $"{k}|{sure:0.0}", D.ModAdi());
                }
            }
        }
    }
    static double a_YuvaBoy => Karar.YUVA_BOY;

    // ---------- iksir: F4/F5 yuvasındaki sayıyı okuyup kaç pot içildiğini sayar ----------
    void IksirDongu()
    {
        var son = new Dictionary<string, int>();
        while (D.Calis)
        {
            Zaman.Uyu(1);
            if (!D.Oyunda || D.Rect == null || !Ocr.Hazir || D.GirisEkrani != null) continue;
            var r = D.Rect.Value; double rr = Math.Max(4, Karar.YUVA_BOY * r.W);
            foreach (var k in new[] { "F4", "F5" })
            {
                double cx = r.X + Karar.YUVA[k] * r.W, y0 = r.Y + Karar.YUVA_Y * r.H - rr;
                var g = Yakala((int)(cx - 0.2 * rr), (int)(y0 + 1.05 * rr), (int)(1.2 * rr), (int)(0.85 * rr)); if (g == null) continue;
                var oy = new List<int>();
                for (int i = 0; i < 3; i++) { var m = System.Text.RegularExpressions.Regex.Match(Ocr.Metin(g, 3), @"\d{1,4}"); if (m.Success) oy.Add(int.Parse(m.Value)); }
                if (oy.Count < 2) continue; int v = oy.GroupBy(x => x).OrderByDescending(x => x.Count()).First().Key;
                if (son.TryGetValue(k, out var o))
                {
                    int d = o - v;
                    if (d >= 1 && d <= 3) { for (int i = 0; i < d; i++) Vt.Olay("ekran_pot", k, D.ModAdi()); D.OyunPot[k] = D.OyunPot.GetValueOrDefault(k) + d; son[k] = v; }
                    else if (Math.Abs(d) <= 3 || v > o) son[k] = v;
                }
                else son[k] = v;
            }
        }
    }

    // ---------- binek: binekteyken beceri yuvaları topluca gri görünür ----------
    readonly Dictionary<string, double> binekGri = new(); double binekT;
    bool BinekOku()
    {
        if (D.Rect == null) return false; var r = D.Rect.Value; int rr = Math.Max(4, (int)(Karar.YUVA_BOY * r.W * 0.7));
        var ol = new List<double>();
        foreach (var k in new[] { "1", "2", "3", "4", "5" })
        {
            var g = Yakala(r.X + (int)(Karar.YUVA[k] * r.W) - rr, r.Y + (int)(Karar.YUVA_Y * r.H) - rr, 2 * rr, 2 * rr); if (g == null) return false;
            var d = new List<int>(); for (int i = 0; i < g.P.Length; i += 4) { int mx = Math.Max(g.P[i], Math.Max(g.P[i + 1], g.P[i + 2])), mn = Math.Min(g.P[i], Math.Min(g.P[i + 1], g.P[i + 2])); d.Add(mx - mn); }
            d.Sort(); ol.Add(d[d.Count / 2]);
        }
        double en = ol.Max(); if (en > D.BinekTaban) D.BinekTaban = D.BinekTaban * 0.9 + en * 0.1; else if (D.BinekTaban == 0) D.BinekTaban = en;
        bool gri = en < 18 || (D.BinekTaban > 25 && en < 0.3 * D.BinekTaban);
        // toplu: 1-5,F1,F2 hepsi aynı anda "hazır değil" olduysa da binek say
        double t = Zaman.Simdi; var anlar = new[] { "1", "2", "3", "4", "5", "F1", "F2" }.Where(k => !D.YuvaHazir.GetValueOrDefault(k, true)).Select(k => D.Yuva.GetValueOrDefault(k)).ToList();
        bool toplu = anlar.Count >= 5 && anlar.Max() - anlar.Min() < 0.6 && t - anlar.Max() > 1;
        D.BinekSay = gri || toplu ? D.BinekSay + 1 : 0; D.Binek = D.BinekSay >= 3; return D.Binek;
    }

    // ---------- mini harita ----------
    Dikdortgen? MiniBolge(bool zorla = false)
    {
        double t = Zaman.Simdi;
        if (!zorla && mini != null && t - miniT < 60) return mini;
        var b = MiniKutuBul(); miniT = t;
        if (b == null) { MiniTeshis("bulunamadi", null); return mini; }
        if (mini != null && (Math.Abs(b.Value.X - mini.Value.X) >= 6 || Math.Abs(b.Value.W - mini.Value.W) >= 6)) MiniTeshis(zorla ? "zorla" : "degisti", b);
        if (mini == null || zorla) { mini = b; miniAday = null; return mini; }
        if (Math.Abs(b.Value.X - mini.Value.X) < 6 && Math.Abs(b.Value.W - mini.Value.W) < 6) { miniAday = null; return mini; }
        if (miniAday is Dikdortgen m && Math.Abs(m.X - b.Value.X) < 6 && Math.Abs(m.W - b.Value.W) < 6 && t - miniAdayT >= 10) { mini = b; miniAday = null; Gunluk.Yaz("Mini harita yeri değişti"); }
        else if (miniAday is not Dikdortgen m2 || Math.Abs(m2.X - b.Value.X) >= 6 || Math.Abs(m2.W - b.Value.W) >= 6) { miniAday = b; miniAdayT = t; }
        return mini;
    }

    /// <summary>Eski botun mini_kutu_bul'u: üç köşe simgesi (ayar sağ alt, boyut sol alt, M sağ üst) her ölçekte birkaç aday olarak aranır,
    /// geometrisi tutan üçlü seçilir (boyut ile ayar altları hizalı, genişlik ≥ 120, en/boy ≈ 1,30, M sağ üstte). Değerler şablonun SOL ÜSTÜNDEN.
    /// (2.4.0'a kadar her simge tek başına en iyi eşleşmeyle alınıyor ve merkez sol üst sanılıyordu: kutu 170/370 px arasında oynuyordu.)</summary>
    Dikdortgen? MiniKutuBul()
    {
        if (D.Rect == null) return null; var r = D.Rect.Value;
        int ox = r.X + r.W / 2, oy = r.Y; var e = Yakala(ox, oy, r.W - r.W / 2, (int)(r.H * 0.6))?.Gri(); if (e == null) return null;
        var e2 = e.Olcekle(0.5);
        List<(double s, double x, double y, double o)> Ara(string ad)
        {
            var t = Sablon.Al(ad); var l = new List<(double, double, double, double)>(); if (t == null) return l;
            foreach (var o in new[] { 0.7, 0.8, 0.9, 1.0, 1.1, 1.25, 1.4 })
            {
                var ts = Math.Abs(o - 1) < 1e-6 ? t : t.Olcekle(o); var t2 = ts.Olcekle(0.5); if (Math.Min(t2.G, t2.Y) < 5) continue;
                foreach (var c in Eslestir.Adaylar(e2, t2, 3, 0.5))
                {
                    var f = Eslestir.Bul(e, ts, null, c.X * 2 - 3, c.Y * 2 - 3, c.X * 2 + 3, c.Y * 2 + 3);
                    if (f.Skor >= 0.6) l.Add((f.Skor, f.X, f.Y, o));
                }
            }
            return l;
        }
        var ay = Ara("mini_ayar"); var bo = Ara("mini_boyut"); var mm = Ara("mini_m");
        string Oz(List<(double s, double x, double y, double o)> l) => l.Count == 0 ? "yok" : string.Join(" ", l.OrderByDescending(v => v.s).Take(4).Select(v => $"{v.s:0.00}@{v.x:0},{v.y:0}x{v.o}"));
        miniSonGri = e; miniSonOzet = $"bolge={ox},{oy} {e.G}x{e.Y}\nayar: {Oz(ay)}\nboyut: {Oz(bo)}\nm: {Oz(mm)}";
        (double sk, double sol, double ust, double sag, double alt, double o)? en = null;
        foreach (var (sa, ax, ayy, oa) in ay)
        {
            if (sa < 0.65) continue; double sag = ax + 21 * oa, alt = ayy + 19 * oa;
            foreach (var (sb, bx, by, ob) in bo)
            {
                double sol = bx + 2 * ob;
                if (sb < 0.65 || Math.Abs(by + 12 * ob - alt) > 6 || sag - sol < 120) continue;
                double ust = alt - (sag - sol) / 1.30, sm = 0, ustM = 0;
                foreach (var (smx, mx, my, om) in mm) if (Math.Abs(mx + 18 * om - sag) <= 8 && Math.Abs(my - ust) <= 14 && smx > sm) { sm = smx; ustM = my; }
                if (sm > 0) ust = ustM; else if (Math.Min(sa, sb) < 0.85) continue;
                if (ust < 0 || sag - sol > 0.42 * e.G * 2) continue;
                double sk = sa + sb + sm; if (en == null || sk > en.Value.sk) en = (sk, sol, ust, sag, alt, (oa + ob) / 2);
            }
        }
        if (en is not { } k) return null; miniOlcek = k.o;
        return new Dikdortgen(ox + (int)Math.Round(k.sol), oy + (int)Math.Round(k.ust), (int)Math.Round(k.sag - k.sol) + 1, (int)Math.Round(k.alt - k.ust) + 1);
    }
    double miniOlcek = 1, miniTeshisT = -1e9; Gri miniSonGri; string miniSonOzet;

    /// <summary>Mini harita bulunamadığında ya da yeri/boyu değiştiğinde aranan bölgeyi ve simge adaylarını ornekler/mini_* klasörüne yazar (5 dk'da bir, son 5).</summary>
    void MiniTeshis(string durum, Dikdortgen? b)
    {
        double t = Zaman.Simdi; if (t - miniTeshisT < 300 || miniSonGri == null) return; miniTeshisT = t;
        try
        {
            var kok = Path.Combine(Ayarlar.Klasor, "ornekler"); var d = Path.Combine(kok, "mini_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")); Directory.CreateDirectory(d);
            foreach (var e in new DirectoryInfo(kok).GetDirectories("mini_*").OrderByDescending(x => x.Name).Skip(5)) e.Delete(true);
            var g = miniSonGri; var rg = new Goruntu(g.G, g.Y); for (int i = 0; i < g.P.Length; i++) rg.Koy(i % g.G, i / g.G, g.P[i], g.P[i], g.P[i]);
            File.WriteAllBytes(Path.Combine(d, "bolge.png"), Png.Kodla(rg));
            File.WriteAllText(Path.Combine(d, "sonuc.txt"), $"durum={durum}\nbulunan={b}\nonceki={mini}\nogretilen={string.Join("x", a.Alan.MiniBoyut ?? new int[0])}\npencere={D.Rect}\n{miniSonOzet}\n");
        }
        catch { }
    }

    /// <summary>Eski botun mini_en_buyuk'u: sol alttaki boyut düğmesi her sol tıkta bir boy büyütür, en büyükten sonra en küçüğe döner.
    /// 1) küçülme görülene dek tıkla (en küçük), 2) büyümeyi doğrulayarak ilerle; bilinen en büyüğe varınca ya da başa dönünce dur.</summary>
    bool MiniEnBuyuk()
    {
        // kayıtlı boy eski (hatalı) tanımadan kalmış olabilir: güvenilmez, döngüden ölçülür
        int say = 0; const int EN_COK = 16; int? bilinen = null;
        bool Yakin(int x, int y) => Math.Abs(x - y) <= 8;
        Dikdortgen? Tikla(Dikdortgen k) { P.Tikla(k.X + 6 * miniOlcek, k.Y + k.H - 5 * miniOlcek); say++; Zaman.Uyu(0.9); return MiniBolge(true); }
        var b = MiniBolge(true); if (b == null) return false; int onceki = b.Value.W; Dikdortgen? sonuc = null; bool buyudu = false;
        while (sonuc == null && say < EN_COK)                           // 1) en küçüğe in; küçülmeden hemen önce büyüdüyse o boy en büyüktür
        {
            var k2 = Tikla(b.Value); if (k2 == null) { b = null; break; }
            if (k2.Value.W < b.Value.W - 8) { if (buyudu) bilinen = b.Value.W; b = k2; break; }
            buyudu = k2.Value.W > b.Value.W + 8; b = k2;
        }
        int artis = 0;
        while (sonuc == null && b != null && say < EN_COK)               // 2) en küçükten büyüt
        {
            var k2 = Tikla(b.Value); if (k2 == null) break;
            if (k2.Value.W < b.Value.W - 8)                              // başa döndü: bir önceki en büyüktü
            {
                b = k2;
                for (int i = 0; i < artis && b != null && say < EN_COK; i++) { var k3 = Tikla(b.Value); b = k3 != null && k3.Value.W > b.Value.W + 8 ? k3 : null; }
                sonuc = b; break;
            }
            if (k2.Value.W <= b.Value.W + 8) break;                      // ne büyüdü ne küçüldü
            b = k2; artis++;
            if (bilinen is int bl3 && Yakin(b.Value.W, bl3)) sonuc = b;
        }
        if (sonuc == null) { Gunluk.Yaz($"Mini harita en büyüğe getirilemedi ({say} tık); elle en büyüğe getirin"); return false; }
        a.Alan.MiniBoyut = new[] { sonuc.Value.W, sonuc.Value.H }; a.Alan.MiniEnBuyuk = true; Ayarlar.Kaydet();
        Gunluk.Yaz($"Mini harita {onceki}→{sonuc.Value.W} px ({say} tık)"); return true;
    }

    Gri MiniGri() { var m = MiniBolge(); return m == null ? null : Yakala(m)?.Gri(); }

    void RefYukle()
    {
        double t = Zaman.Simdi; if (t - refT < 10) return; refT = t;
        Gri Oku(string ad) { try { var y = Yol(ad); return File.Exists(y) ? Png.GriCoz(File.ReadAllBytes(y)) : null; } catch { return null; } }
        alanRef = Oku("alan_mini.png"); haritaRef = Oku("alan_harita.png"); dugmeRef = Oku("alan_dugme.png"); KoyYukle();
    }

    /// <summary>Büyük haritada öğretilmiş yeri bulur; ekran merkezi (x,y) ve skor.</summary>
    (double x, double y, double skor)? HaritaBul()
    {
        if (haritaRef == null || D.Rect == null) return null; var r = D.Rect.Value;
        var g = Yakala(r)?.Gri(); if (g == null) return null; var k = g.Olcekle(0.5).Bulanik(); var t = haritaRef.Olcekle(0.5).Bulanik();
        var olc = new List<double> { haritaOlcek, 1, 0.9, 1.1, 0.8, 1.25 }.Distinct();
        var s = Eslestir.OlcekliBul(k, t, olc, 0.85); if (s.Skor < 0.55) return null; haritaOlcek = s.Olcek;
        return (r.X + s.X * 2.0, r.Y + s.Y * 2.0, s.Skor);
    }

    Dikdortgen DugmeKutu() { var r = D.Rect.Value; int w = (int)(0.045 * r.W), h = (int)(0.016 * r.H); var (x, y) = PxOran(a.Alan.Dugme[0], a.Alan.Dugme[1]); return new((int)x - w / 2, (int)y - h / 2, w, h); }
    bool DugmeVar()
    {
        if (dugmeRef == null || a.Alan.Dugme == null || D.Rect == null) return false; var b = DugmeKutu();
        var g = Yakala(b.X - b.W, b.Y - b.H, b.W * 3, b.H * 3)?.Gri(); if (g == null) return false;
        var t = dugmeRef.G == b.W && dugmeRef.Y == b.H ? dugmeRef : dugmeRef.Boyutla(b.W, b.H);
        return Eslestir.Bul(g, t).Skor >= 0.7;
    }

    // ---------- alan öğretme (3 adım, F12) ----------
    public void AlanOgretBaslat()
    {
        if (D.AlanOgret > 0) { D.AlanOgret = 0; Gunluk.Yaz("Alan öğretme iptal"); return; }
        if (D.Rect == null) return;
        D.AlanOgret = 1; D.AlanOgretT = Zaman.Simdi; Ses.Soyle("Alan öğreniyorum. Av alanının ortasında dur.", 700, 0);
        new Thread(AlanOgretIs) { IsBackground = true, Name = "alan_ogret" }.Start();
    }

    void AlanOgretIs()
    {
        try
        {
            D.Mesaj = "Alan öğretme 1/3: mini harita büyütülüyor"; MiniEnBuyuk(); Zaman.Uyu(1);
            var m = MiniBolge(true); if (m == null) { Gunluk.Yaz("Mini harita bulunamadı, alan öğretilemedi"); D.AlanOgret = 0; return; }
            File.WriteAllBytes(Yol("alan_mini.png"), Png.Kodla(Yakala(m)));
            D.AlanOgret = 2; D.Mesaj = "Alan öğretme 2/3: M ile haritayı aç, kendi yerine SAĞ tıkla"; Ses.Soyle("Haritayı aç ve kendi yerine sağ tıkla.", 700, 0);
            (double t, Goruntu g) kare = (0, null); var r = D.Rect.Value; bool sagO = false, solO = false; double bas = Zaman.Simdi;
            while (D.Calis && D.AlanOgret > 0 && Zaman.Simdi - bas < 600)
            {
                Zaman.Uyu(0.015); double t = Zaman.Simdi;
                if (t - kare.t > 0.3 && !P.I.TusBasili(0x02)) kare = (t, Yakala(r));
                bool sag = P.I.TusBasili(0x02), sol = P.I.TusBasili(0x01);
                if (D.AlanOgret == 2 && sag && !sagO && kare.g != null && t - kare.t < 1.5)
                {
                    var (fx, fy) = P.I.Fare(); int rr = (int)(0.06 * r.W);
                    var p = kare.g.Kirp(fx - r.X - rr, fy - r.Y - rr, 2 * rr, 2 * rr); File.WriteAllBytes(Yol("alan_harita.png"), Png.Kodla(p));
                    D.AlanOgret = 3; D.Mesaj = "Alan öğretme 3/3: OTOMATİK KOŞ düğmesine SOL tıkla"; Ses.Soyle("Şimdi otomatik koş düğmesine tıkla.", 700, 0);
                }
                else if (D.AlanOgret == 3 && sol && !solO)
                {
                    var (fx, fy) = P.I.Fare(); a.Alan.Dugme = new[] { (fx - r.X) / (double)r.W, (fy - r.Y) / (double)r.H };
                    Zaman.Uyu(0.05); var b = DugmeKutu(); var dg = kare.g?.Kirp(b.X - r.X, b.Y - r.Y, b.W, b.H) ?? Yakala(b);
                    if (dg != null) File.WriteAllBytes(Yol("alan_dugme.png"), Png.Kodla(dg));
                    a.Alan.Aktif = true; Ayarlar.Kaydet(); refT = -1; D.AlanOgret = 0; D.Mesaj = "Alan öğrenildi";
                    Gunluk.Yaz("Alan öğrenildi; alan takibi açık"); Vt.Olay("alan_ogret", "tamam"); Ses.Soyle("Alan öğrenildi.", 700, 0); return;
                }
                sagO = sag; solO = sol;
            }
            if (D.AlanOgret > 0) { D.AlanOgret = 0; Gunluk.Yaz("Alan öğretme zaman aşımı"); }
        }
        catch (Exception e) { D.AlanOgret = 0; Hata("alan_ogret", e); }
    }

    // ---------- alana dönüş ----------
    bool Donus(string sebep)
    {
        if (D.Donus || a.Alan.Dugme == null) return false;
        D.Donus = true; Klavye.Temizle(); Gunluk.Yaz($"Alana dönüyorum ({sebep})"); Vt.Olay("donus", sebep); D.Mesaj = "Alana dönüş";
        try
        {
            Klavye.Bas(Klavye.DONUS, a.Alan.HaritaTus); Zaman.Uyu(0.35);
            (double x, double y, double skor)? bul = null, once = null; double bas = Zaman.Simdi;
            while (Zaman.Simdi - bas < 3.5)
            {
                var b = HaritaBul();
                if (b != null && once != null && Math.Abs(b.Value.x - once.Value.x) <= 4 && Math.Abs(b.Value.y - once.Value.y) <= 4 && b.Value.skor >= 0.55) { bul = b; break; }
                once = b; Zaman.Uyu(0.2);
            }
            if (!DugmeVar())
            {
                if (bul == null) { Gunluk.Yaz("Haritada alan bulunamadı"); Klavye.Bas(Klavye.DONUS, a.Alan.HaritaTus); return false; }
                P.Tikla(bul.Value.x, bul.Value.y, sag: true); Zaman.Uyu(Zaman.Rast(0.35, 0.5));
            }
            var (dx, dy) = PxOran(a.Alan.Dugme[0], a.Alan.Dugme[1]); P.Tikla(dx, dy); Zaman.Uyu(2);
            Klavye.Bas(Klavye.DONUS, a.Alan.HaritaTus); Zaman.Uyu(0.3);
            double hp0 = D.Hp, s0 = Zaman.Simdi, sure = sebep == "koy" ? 20 : 5;
            while (Zaman.Simdi - s0 < sure && D.Calis) { Zaman.Uyu(0.25); if (sebep == "koy" && hp0 - D.Hp >= 3) break; }
            return true;
        }
        catch (Exception e) { Hata("donus", e); return false; }
        finally { D.Donus = false; D.SonDonus = Zaman.Simdi; D.AlanDisariT = 0; }
    }

    // ---------- alan döngüsü (eski botun alan_dongu kuralları; birim: mini haritanın yarı boyunun %'si) ----------
    readonly Kuyruk<string> alanKayit = new(900);
    void AlanYaz(string s) { alanKayit.Ekle(DateTime.Now.ToString("HH:mm:ss ") + s); }
    void AlanKayitKaydet() { try { File.WriteAllLines(Yol("alan_olcum.txt"), alanKayit.Liste()); } catch { } }

    void AlanTeshis(string sebep, Gri anlik)
    {
        try
        {
            var kok = Path.Combine(Ayarlar.Klasor, "ornekler"); var d = Path.Combine(kok, "alan_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")); Directory.CreateDirectory(d);
            foreach (var e in new DirectoryInfo(kok).GetDirectories("alan_*").OrderByDescending(x => x.Name).Skip(5)) e.Delete(true);
            var m = MiniBolge(); if (m != null && Yakala(m) is { } g) File.WriteAllBytes(Path.Combine(d, "mini_simdi.png"), Png.Kodla(g));
            if (File.Exists(Yol("alan_mini.png"))) File.Copy(Yol("alan_mini.png"), Path.Combine(d, "mini_merkez.png"), true);
            var l = alanKayit.Liste(); File.WriteAllLines(Path.Combine(d, "olcum.txt"), l.Skip(Math.Max(0, l.Count - 120)).Prepend($"sebep={sebep} yaricap=%{a.Alan.Yaricap:0} mini={m?.W}x{m?.H} ref={alanRef?.G}x{alanRef?.Y}"));
        }
        catch { }
    }

    void AlanDongu()
    {
        double sonOlc = 0, sonUyari = 0, sonBinek = 0, sonIyi = 0, son = 0, disT = 0, alanBas = Zaman.Simdi, sonKayit = 0; int binekBas = 0; double? sicrama = null;
        var konumlar = new Kuyruk<(double t, double x, double y)>(240);
        while (D.Calis)
        {
            Zaman.Uyu(0.5);
            try
            {
                RefYukle(); double t = Zaman.Simdi;
                if (!D.Acik || D.OyBekle || D.OyKontrol || D.GirisEkrani != null || !D.Oyunda) alanBas = t;   // av süresi bot avlamaya başlayınca sayılır
                if (!a.Alan.Aktif || alanRef == null || !Hazir(a) || D.AlanOgret > 0 || D.Donus) { if (!a.Alan.Aktif || alanRef == null) D.AlanSapma = null; disT = 0; continue; }
                if (D.OyBekle || D.OyKontrol) { D.AlanDisariT = disT = 0; D.Takilmalar.Temizle(); D.UzakTablar.Temizle(); continue; }   // oyunun yardımcısı avlanıyor
                if (D.BaglantiSonrasi) { D.AlanDisariT = disT = 0; sonIyi = 0; sicrama = null; }
                if (BinekOku())
                {
                    if (!D.Acik) continue;
                    if (binekBas < 2 && t - sonBinek > 3) { Klavye.Bas(Klavye.DONUS, a.Alan.BinekTus); binekBas++; sonBinek = t; if (binekBas == 1) Gunluk.Yaz("Binekten iniyorum."); }
                    else if (binekBas >= 2 && t - sonBinek > 20) { Gunluk.Yaz("Binekten inemedim."); binekBas = 0; }
                    continue;
                }
                binekBas = 0;
                if (t - sonOlc < 0.95) continue; sonOlc = t;
                var g = MiniGri(); if (g == null) continue;
                if (a.Alan.MiniBoyut != null && (Math.Abs(a.Alan.MiniBoyut[0] - g.G) > 8 || Math.Abs(a.Alan.MiniBoyut[1] - g.Y) > 8) && t - sonUyari > 60)
                { sonUyari = t; Gunluk.Yaz($"Mini harita boyutu değişmiş ({g.G}x{g.Y}, öğrenilen {a.Alan.MiniBoyut[0]}x{a.Alan.MiniBoyut[1]}): en büyüğe getirin"); }
                double R = Math.Max(5, a.Alan.Yaricap);
                var k = AlanOlcum.Hesapla(alanRef, g); string not = "";
                if (k is { } kk && sonIyi > 0 && t - sonIyi < 2.5)          // karakter 1-2 sn'de ışınlanamaz: ani sıçrama tek ölçümle kabul edilmez
                {
                    if (Math.Abs(kk.Sapma - son) > 0.5 * R && !(sicrama is double sc && Math.Abs(kk.Sapma - sc) < 0.25 * R)) { sicrama = kk.Sapma; k = null; not = $" sicrama={kk.Sapma:0}"; }
                    else sicrama = null;
                }
                if (k is { } o)
                {
                    son = o.Sapma; sonIyi = t; D.AlanSapma = son; D.AlanKayip = false;
                    konumlar.Ekle((t, 100 * o.Dx / o.Yarim, 100 * o.Dy / o.Yarim));
                }
                else D.AlanKayip = sonIyi > 0 && t - sonIyi > 3;
                // dışarıda: ölçüm sınırı aşıyor ya da eşleşme kayboldu ama son ölçüm sınıra yakındı (yalnız kaybolduysa dönüş yok)
                bool disari = (k != null && son > R) || (D.AlanKayip && son > 0.6 * R);
                if (disari) { if (disT == 0) disT = t; } else disT = 0;
                D.AlanDisariT = disT;
                double bos = t - Math.Max(Math.Max(D.SonOldurmeT, D.SonHasarT), Math.Max(D.SonDonus, alanBas));
                int takil = D.Takilmalar.Liste().Count(x => t - x <= 60), uzak = D.UzakTablar.Liste().Count(x => t - x <= 60);
                bool hareketsiz = AlanOlcum.Hareketsiz(konumlar.Liste(), t);
                bool dovus = D.Hedef && D.HedefHp < 99 && disT > 0 && t - disT < 20;   // vurulan hedefi bitir (en çok 20 sn)
                string sebep = AlanOlcum.Sebep(disari, disT > 0 ? t - disT : 0, dovus, bos, takil, uzak, hareketsiz);
                bool izin = D.Acik && !D.Sohbet && !D.Gozlem && !D.Kalibrasyonda && a.Alan.Dugme != null && haritaRef != null && t - D.SonDonus > 20;
                AlanYaz((k is { } q ? $"%{q.Sapma:0} ({q.Dx:0},{q.Dy:0}px) skor={q.Skor:0.00} uyan={q.Uyan}/{q.Bulunan}" : D.AlanKayip ? "eşleşmiyor" : "ölçüm yok") +
                        $" son=%{son:0} sinir=%{R:0} disari={(disari ? 1 : 0)} bos={bos:0} takil={takil} uzak={uzak} hareketsiz={(hareketsiz ? 1 : 0)} acik={(D.Acik ? 1 : 0)}{not}" + (sebep != null ? $" SEBEP={sebep}{(izin ? "" : " (izin yok)")}" : ""));
                if (t - sonKayit > 30) { sonKayit = t; AlanKayitKaydet(); }
                if (sebep == null || !izin) continue;
                AlanTeshis(sebep, g); AlanKayitKaydet();
                if (sebep != "disari") { D.Takilmalar.Temizle(); D.UzakTablar.Temizle(); }
                if (Donus(sebep)) { sonIyi = 0; sicrama = null; disT = 0; }
            }
            catch (Exception e) { Hata("alan", e); Zaman.Uyu(2); }
        }
    }

    // ---------- köy ----------
    List<Gri> koyRef = new();
    void KoyYukle()
    {
        var l = new List<Gri>(); var d = Yol("koy");
        if (Directory.Exists(d)) foreach (var f in Directory.GetFiles(d, "*.png")) try { l.Add(Png.GriCoz(File.ReadAllBytes(f))); } catch { }
        koyRef = l;
    }

    public void KoyOgret()
    {
        var m = MiniBolge(true); if (m == null) { Gunluk.Yaz("Mini harita bulunamadı"); return; }
        Directory.CreateDirectory(Yol("koy")); File.WriteAllBytes(Path.Combine(Yol("koy"), $"koy_{DateTime.Now:yyyyMMdd_HHmmss}.png"), Png.Kodla(Yakala(m)));
        refT = -1; Gunluk.Yaz("Köy öğrenildi"); Ses.Soyle("Köy kaydedildi.", 700, 0);
    }

    void KoyDongu()
    {
        while (D.Calis)
        {
            Zaman.Uyu(2);
            try
            {
                RefYukle(); if (koyRef.Count == 0 || !D.Oyunda || D.GirisEkrani != null) { D.Koyde = false; continue; }
                var g = MiniGri(); if (g == null) continue; var k = g.Olcekle(0.5);
                double en = koyRef.Max(r => Eslestir.Bul(k, r.Boyutla(k.G, k.Y)).Skor); D.KoyBenzerlik = en;
                bool koy = en >= a.KoyEsik, onceki = D.Koyde; D.Koyde = koy;
                if (!koy || onceki || !D.Acik || D.OyBekle || a.KoyMod == "kapali") continue;
                Vt.Olay("koy", $"{en:0.00}");
                if (a.KoyMod == "durdur") Durdur("Köydesiniz", "Köydesin, bot durdu.");
                else if (a.KoyMod == "don")
                {
                    if (a.Alan.Dugme != null && haritaRef != null) { if (Zaman.Simdi - D.SonKoyDonus > 60) { D.SonKoyDonus = Zaman.Simdi; Donus("koy"); } }
                    else Durdur("Köydesiniz (kayıtlı yer yok)");
                }
            }
            catch (Exception e) { Hata("koy", e); }
        }
    }
}
