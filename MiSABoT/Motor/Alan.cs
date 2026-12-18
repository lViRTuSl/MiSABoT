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
    Dikdortgen? mini; double miniT; Dikdortgen? miniAday; Gri alanRef, haritaRef, dugmeRef; double refT = -1;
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
        if (b == null) return mini;
        if (mini == null || zorla) { mini = b; miniAday = null; return mini; }
        if (Math.Abs(b.Value.X - mini.Value.X) < 6 && Math.Abs(b.Value.W - mini.Value.W) < 6) { miniAday = null; return mini; }
        if (miniAday is Dikdortgen m && Math.Abs(m.X - b.Value.X) < 6 && Math.Abs(m.W - b.Value.W) < 6) { mini = b; miniAday = null; Gunluk.Yaz("Mini harita yeri değişti"); }
        else miniAday = b;
        return mini;
    }

    Dikdortgen? MiniKutuBul()
    {
        if (D.Rect == null) return null; var r = D.Rect.Value;
        int ox = r.X + r.W / 2, oy = r.Y; var g = Yakala(ox, oy, r.W / 2, (int)(r.H * 0.6))?.Gri(); if (g == null) return null;
        var olc = new[] { 1.0, 0.85, 1.15, 0.7, 1.3, 1.4 };
        Eslestir.Sonuc Ara(string ad) { var t = Sablon.Al(ad); return t == null ? new(-1, 0, 0, 1) : Eslestir.OlcekliBul(g, t, olc, 0.85); }
        var ay = Ara("mini_ayar"); var bo = Ara("mini_boyut"); var mm = Ara("mini_m");
        int? sag = null, alt = null, sol = null, ust = null;
        if (ay.Skor >= 0.65) { sag = ay.X + (int)(21 * ay.Olcek); alt = ay.Y + (int)(19 * ay.Olcek); }
        if (bo.Skor >= 0.65) { sol = bo.X + (int)(2 * bo.Olcek); alt ??= bo.Y + (int)(12 * bo.Olcek); }
        if (mm.Skor >= 0.65) { sag ??= mm.X + (int)(18 * mm.Olcek); ust = mm.Y; }
        int n = new[] { ay.Skor, bo.Skor, mm.Skor }.Count(s => s >= 0.65); if (n == 0 || (n == 1 && Math.Max(ay.Skor, Math.Max(bo.Skor, mm.Skor)) < 0.85)) return null;
        if (sag == null || (sol == null && ust == null && alt == null)) return null;
        int w = sol != null ? sag.Value - sol.Value : (alt != null && ust != null ? (int)((alt.Value - ust.Value) * 1.30) : 0);
        if (w < 60) return null; int h = (int)(w / 1.30);
        int y0 = ust ?? (alt.Value - h);
        return new Dikdortgen(ox + sag.Value - w, oy + y0, w, h);
    }

    /// <summary>Mini haritayı en büyük boyuta getirir (önce küçültür, sonra büyütür).</summary>
    bool MiniEnBuyuk()
    {
        var m = MiniBolge(true); if (m == null) return false; int onceki = m.Value.W, tik = 0; double o = m.Value.W / 220.0;
        for (int yon = 0; yon < 2 && tik < 16; yon++)
        {
            for (int i = 0; i < 8 && tik < 16; i++, tik++)
            {
                var k = MiniBolge(true); if (k == null) break; var b = k.Value;
                P.Tikla(b.X + 6 * o, b.Y + b.H - 5 * o, sag: yon == 0); Zaman.Uyu(0.9);
                var y = MiniBolge(true); if (y == null) break;
                if (yon == 0 && y.Value.W >= b.W) break; if (yon == 1 && y.Value.W <= b.W) break;
            }
        }
        var son = MiniBolge(true); if (son == null) return false; a.Alan.MiniBoyut = new[] { son.Value.W, son.Value.H }; a.Alan.MiniEnBuyuk = true; Ayarlar.Kaydet();
        Gunluk.Yaz($"Mini harita {onceki}→{son.Value.W} px"); return true;
    }

    Gri MiniGri() { var m = MiniBolge(); return m == null ? null : Yakala(m)?.Gri(); }

    /// <summary>Öğretilmiş merkezin mini haritadaki yerinden oyuncunun kayması (px, ölçü).</summary>
    (double dx, double dy, double skor, double yarim)? MiniKayma(Gri anlik)
    {
        if (alanRef == null || anlik == null) return null;
        var refg = anlik.G == alanRef.G && anlik.Y == alanRef.Y ? alanRef : alanRef.Boyutla(anlik.G, anlik.Y);
        int pw = (int)(refg.G * 0.4), ph = (int)(refg.Y * 0.4); var parca = refg.Kirp(refg.G / 2 - pw / 2, refg.Y / 2 - ph / 2, pw, ph);
        var mk = new byte[pw * ph]; double rr = 0.18 * Math.Min(pw, ph);
        for (int y = 0; y < ph; y++) for (int x = 0; x < pw; x++) mk[y * pw + x] = (byte)(Math.Pow(x - pw / 2.0, 2) + Math.Pow(y - ph / 2.0, 2) > rr * rr ? 1 : 0);
        var s = Eslestir.Bul(anlik, parca, mk, adim: 2); if (s.Skor < 0.45) return null;
        s = Eslestir.Bul(anlik, parca, mk, s.X - 2, s.Y - 2, s.X + 2, s.Y + 2);
        double dx = anlik.G / 2.0 - (s.X + pw / 2.0), dy = anlik.Y / 2.0 - (s.Y + ph / 2.0);
        return (dx, dy, s.Skor, Math.Min(anlik.G, anlik.Y) / 2.0);
    }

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

    // ---------- alan döngüsü ----------
    void AlanDongu()
    {
        double sonOlc = 0, sonUyari = 0, sonBinek = 0, kayipT = 0, disT = 0; int binekBas = 0; double? son = null; (double x, double y)? aday = null;
        while (D.Calis)
        {
            Zaman.Uyu(0.5);
            try
            {
                RefYukle();
                if (!a.Alan.Aktif || alanRef == null || !Hazir(a) || D.AlanOgret > 0 || D.OyBekle || D.OyKontrol) { D.AlanSapma = null; continue; }
                if (D.BaglantiSonrasi) { D.AlanDisariT = 0; son = null; aday = null; }
                double t = Zaman.Simdi;
                if (BinekOku())
                {
                    if (binekBas < 2 && t - sonBinek > 3) { Klavye.Bas(Klavye.DONUS, a.Alan.BinekTus); binekBas++; sonBinek = t; if (binekBas == 1) Gunluk.Yaz("Binekten iniyorum."); }
                    else if (binekBas >= 2 && t - sonBinek > 20) { Gunluk.Yaz("Binekten inemedim."); binekBas = 0; }
                    continue;
                }
                binekBas = 0;
                if (t - sonOlc < 1) continue; sonOlc = t;
                var g = MiniGri(); if (g == null) continue;
                if (a.Alan.MiniBoyut != null && Math.Abs(a.Alan.MiniBoyut[0] - g.G) > 8 && t - sonUyari > 60)
                { sonUyari = t; Gunluk.Yaz("Mini harita boyutu değişmiş; alanı yeniden öğret ya da büyüt"); }
                var k = MiniKayma(g);
                if (k == null) { if (kayipT == 0) kayipT = t; D.AlanKayip = t - kayipT > 3; }
                else
                {
                    kayipT = 0; D.AlanKayip = false; double h = Math.Sqrt(k.Value.dx * k.Value.dx + k.Value.dy * k.Value.dy);
                    if (son != null && Math.Abs(h - son.Value) > 0.5 * k.Value.yarim)
                    {
                        if (aday is (double ax, double ay) && Math.Sqrt(Math.Pow(ax - k.Value.dx, 2) + Math.Pow(ay - k.Value.dy, 2)) < 0.25 * k.Value.yarim) { son = h; aday = null; }
                        else { aday = (k.Value.dx, k.Value.dy); continue; }
                    }
                    else { son = h; aday = null; }
                    D.AlanSapma = 100 * son / k.Value.yarim;
                }
                bool disari = (D.AlanSapma is double sp && sp > a.Alan.Yaricap && !D.AlanKayip) || (D.AlanKayip && (son ?? 0) > 0.6 * (g.G / 2.0));
                string sebep = null;
                double bos = t - Math.Max(D.SonOldurmeT, D.Baslangic);
                if (bos > 60)
                {
                    int takil = D.Takilmalar.Liste().Count(x => t - x < 60), uzak = D.UzakTablar.Liste().Count(x => t - x < 120);
                    if (takil >= 3 && t - D.SonHasarT > 30) sebep = "sikisma";
                    else if ((uzak >= 8 && bos > 120) || (bos > 180 && takil + uzak >= 3)) sebep = "av_yok";
                }
                if (disari) { if (disT == 0) disT = t; if (t - disT >= 2) sebep ??= "disari"; } else disT = 0;
                D.AlanDisariT = disT;
                bool dovus = D.Hedef && D.HedefHp < 100 && t - D.SonHasarT < 20;
                if (sebep != null && !dovus && t - D.SonDonus > 20) { if (Donus(sebep)) { son = null; aday = null; disT = 0; } }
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
