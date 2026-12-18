namespace MiSABoT;

/// <summary>Ekrandaki bar/simge ölçümleri (piksel rengi ile; OCR gerektirmez).</summary>
public static class Okuma
{
    public readonly record struct Bar(int X, int Y, int W, int H, int[] Renk);

    /// <summary>Oyuncu çerçevesinde kırmızı (HP) ve mavi (MP) bar adayları. (x,y): sol uç, satır ortası (görüntü + ofset).</summary>
    public static Dictionary<string, List<Bar>> BarAdaylari(Goruntu g, int ox, int oy)
    {
        var sonuc = new Dictionary<string, List<Bar>>();
        foreach (var ad in new[] { "kirmizi", "mavi" })
        {
            var m = new bool[g.G * g.Y];
            for (int y = 0; y < g.Y; y++) for (int x = 0; x < g.G; x++)
            {
                var (h, s, v) = g.HsvPx(x, y);
                m[y * g.G + x] = ad == "kirmizi" ? (h < 10 || h > 170) && s > 110 && v > 80 : h > 95 && h < 130 && s > 110 && v > 80;
            }
            Kapat(m, g.G, g.Y, 9);
            var liste = new List<Bar>();
            foreach (var (x, y, w, hh, alan) in Bilesenler(m, g.G, g.Y))
                if (w >= 50 && hh >= 3 && hh <= 30 && w >= 6 * hh && alan >= 0.5 * w * hh)
                {
                    int cy = y + hh / 2, x2 = x + Math.Max(4, w / 10); long b = 0, gg = 0, r = 0; int n = 0;
                    for (int xx = x + 2; xx < Math.Min(x2, g.G); xx++) { var p = g.Px(xx, cy); b += p.b; gg += p.g; r += p.r; n++; }
                    n = Math.Max(1, n); liste.Add(new Bar(x + ox, cy + oy, w, hh, new[] { (int)(b / n), (int)(gg / n), (int)(r / n) }));
                }
            sonuc[ad] = liste;
        }
        return sonuc;
    }

    /// <summary>Yatay morfolojik kapama (bar üstündeki yazı boşluklarını doldurur).</summary>
    public static void Kapat(bool[] m, int w, int h, int k)
    {
        var o = (bool[])m.Clone(); int r = k / 2;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (m[y * w + x]) continue;
                bool sol = false, sag = false;
                for (int i = 1; i <= r * 2 && !sol; i++) if (x - i >= 0 && m[y * w + x - i]) sol = true;
                for (int i = 1; i <= r * 2 && !sag; i++) if (x + i < w && m[y * w + x + i]) sag = true;
                if (sol && sag) o[y * w + x] = true;
            }
        Array.Copy(o, m, m.Length);
    }

    /// <summary>8-komşulu bağlı bileşenler → (x, y, w, h, alan).</summary>
    public static List<(int x, int y, int w, int h, int alan)> Bilesenler(bool[] m, int w, int h)
    {
        var etiket = new int[w * h]; var liste = new List<(int, int, int, int, int)>(); var yigin = new Stack<int>(); int no = 0;
        for (int i = 0; i < m.Length; i++)
        {
            if (!m[i] || etiket[i] != 0) continue;
            no++; int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1, alan = 0; yigin.Push(i); etiket[i] = no;
            while (yigin.Count > 0)
            {
                int c = yigin.Pop(), cx = c % w, cy = c / w; alan++;
                x0 = Math.Min(x0, cx); x1 = Math.Max(x1, cx); y0 = Math.Min(y0, cy); y1 = Math.Max(y1, cy);
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx, ny = cy + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int j = ny * w + nx; if (m[j] && etiket[j] == 0) { etiket[j] = no; yigin.Push(j); }
                }
            }
            liste.Add((x0, y0, x1 - x0 + 1, y1 - y0 + 1, alan));
        }
        return liste;
    }

    /// <summary>Bar satırında soldan başlayan, bar renk tonundaki şeridin uzunluğu (yazı boşlukları ≤4 px köprülenir).</summary>
    public static int DoluUzunluk(Goruntu g, int[] renk)
    {
        var (rh, _, _) = Goruntu.Hsv((byte)renk[0], (byte)renk[1], (byte)renk[2]);
        var es = new bool[g.G];
        for (int x = 0; x < g.G; x++)
            for (int y = 0; y < g.Y && !es[x]; y++)
            {
                var (h, s, v) = g.HsvPx(x, y); int f = Math.Abs(h - rh); f = Math.Min(f, 180 - f);
                if (f <= 12 && s > 90 && v > 45) es[x] = true;
            }
        var bas = new List<int>(); var son = new List<int>();
        for (int x = 0; x <= es.Length; x++)
        {
            bool a = x < es.Length && es[x], o = x > 0 && es[x - 1];
            if (a && !o) bas.Add(x); if (!a && o) son.Add(x);
        }
        if (bas.Count == 0 || bas[0] > Math.Max(10, 0.15 * es.Length)) return 0;
        int uc = son[0];
        for (int i = 1; i < bas.Count; i++)
        {
            int b0 = bas[i], b1 = son[i];
            if (b0 - uc > 4) break;
            if (b1 - b0 <= 4 && (i == bas.Count - 1 || bas[i + 1] - b1 > 4)) break;
            uc = b1;
        }
        return uc;
    }

    /// <summary>Bar üstündeki beyaz sayı yazısının çevresini kırpar.</summary>
    public static Goruntu YaziKirp(Goruntu g, int pay = 6)
    {
        var sut = new List<int>();
        for (int x = 0; x < g.G; x++)
        {
            int n = 0; for (int y = 0; y < g.Y; y++) { var (_, s, v) = g.HsvPx(x, y); if (v > 170 && s < 80) n++; }
            if (n >= 2) sut.Add(x);
        }
        if (sut.Count < 4) return g;
        int x0 = Math.Max(0, sut[0] - pay), x1 = Math.Min(g.G, sut[^1] + pay + 1);
        return g.Kirp(x0, 0, x1 - x0, g.Y);
    }

    /// <summary>Maskede en az 3 ardışık satırda süren en uzun yatay şerit (yazı boşlukları ≤90 px birleşir).</summary>
    public static (int x, int y, int w)? EnUzunYatay(bool[] m, int w, int h, int enAz)
    {
        (int x, int y, int w)? en = null; int say = 0; (int x, int w)? onceki = null;
        for (int y = 0; y < h; y++)
        {
            var parca = new List<int[]>(); int bas = -1;
            for (int x = 0; x <= w; x++)
            {
                bool a = x < w && m[y * w + x];
                if (a && bas < 0) bas = x;
                if (!a && bas >= 0) { if (x - bas >= 6) parca.Add(new[] { bas, x }); bas = -1; }
            }
            var birles = new List<int[]>();
            foreach (var p in parca) { if (birles.Count > 0 && p[0] - birles[^1][1] <= 90) birles[^1][1] = p[1]; else birles.Add(p); }
            if (birles.Count == 0) { say = 0; onceki = null; continue; }
            var e = birles.OrderByDescending(q => q[1] - q[0]).First(); int bx = e[0], bw = e[1] - e[0];
            int ortak = onceki.HasValue ? Math.Min(bx + bw, onceki.Value.x + onceki.Value.w) - Math.Max(bx, onceki.Value.x) : 0;
            if (bw >= enAz && onceki.HasValue && ortak >= 0.8 * Math.Min(bw, onceki.Value.w)) say++;
            else say = bw >= enAz ? 1 : 0;
            onceki = bw >= enAz ? (bx, bw) : null;
            if (say >= 3 && (en == null || bw > en.Value.w)) en = (bx, y, bw);
        }
        return en;
    }

    /// <summary>Hedef panelindeki kırmızı can barı maskesi (yazıyı kapatmak için 11 px kapama).</summary>
    public static bool[] HedefMaske(Goruntu g)
    {
        var m = new bool[g.G * g.Y];
        for (int y = 0; y < g.Y; y++) for (int x = 0; x < g.G; x++) { var (h, s, v) = g.HsvPx(x, y); m[y * g.G + x] = (h < 12 || h > 168) && s > 120 && v > 90; }
        Kapat(m, g.G, g.Y, 11); return m;
    }

    /// <summary>Simgenin çevresindeki halkanın ortalama parlaklığı (makro ışığı).</summary>
    public static double HalkaParlakligi(Goruntu g)
    {
        int b = Math.Max(3, g.G / 6); double t = 0; int n = 0;
        for (int y = 0; y < g.Y; y++) for (int x = 0; x < g.G; x++)
        {
            if (x >= b && x < g.G - b && y >= b && y < g.Y - b) continue;
            t += g.HsvPx(x, y).v; n++;
        }
        return n == 0 ? 0 : t / n;
    }

    /// <summary>Yuva ortasının parlaklığı (beceri kullanılınca kararır).</summary>
    public static double OrtaParlaklik(Goruntu g, double oran = 0.55)
    {
        int cx = g.G / 2, cy = g.Y / 2, ic = Math.Max(1, (int)(Math.Min(g.G, g.Y) / 2 * oran)); double t = 0; int n = 0;
        for (int y = cy - ic; y < cy + ic; y++) for (int x = cx - ic; x < cx + ic; x++) { if (x < 0 || y < 0 || x >= g.G || y >= g.Y) continue; t += g.HsvPx(x, y).v; n++; }
        return n == 0 ? 0 : t / n;
    }

    /// <summary>Renk doygunluğu ortancası (max-min kanal): gri simge ≈ 0.</summary>
    public static double RenkOrtanca(Goruntu g)
    {
        var d = new int[g.G * g.Y];
        for (int i = 0; i < d.Length; i++) { byte b = g.P[i * 4], gg = g.P[i * 4 + 1], r = g.P[i * 4 + 2]; d[i] = Math.Max(b, Math.Max(gg, r)) - Math.Min(b, Math.Min(gg, r)); }
        Array.Sort(d); return d[d.Length / 2];
    }

    /// <summary>Oyun yardımcısı simgesindeki sarı oranı (dönerken ~0,3, dururken ~0,21).</summary>
    public static double SariOran(Goruntu g)
    {
        int n = 0;
        for (int y = 0; y < g.Y; y++) for (int x = 0; x < g.G; x++) { var (h, s, v) = g.HsvPx(x, y); if (h >= 15 && h <= 35 && s > 110 && v > 150) n++; }
        return (double)n / (g.G * g.Y);
    }

    /// <summary>Simgesiz (boş) yuva: ortası renksiz ve düz.</summary>
    public static bool YuvaBosMu(Goruntu yuva)
    {
        var c = yuva.Kirp(yuva.G / 4, yuva.Y / 4, yuva.G / 2, yuva.Y / 2);
        return c.OrtalamaDoygunluk() < 45 && c.Gri().Sapma() < 22;
    }

    /// <summary>V sayfasındaki kart simgesi ile bar yuvası benzerliği (0..1).</summary>
    public static double IkonSkor(Goruntu kart, Goruntu yuva)
    {
        double en = -1; var y = yuva.Gri();
        foreach (var sc in new[] { 0.74, 0.8, 0.86, 0.92 })
        {
            var t = kart.Olcekle(sc); int h = t.Y, w = t.G;
            var tk = t.Kirp((int)(w * .12), (int)(h * .45), (int)(w * .88) - (int)(w * .12), (int)(h * .9) - (int)(h * .45)).Gri();
            if (tk.Y >= y.Y || tk.G >= y.G) continue;
            en = Math.Max(en, Eslestir.Bul(y, tk).Skor);
        }
        return en;
    }

    /// <summary>Mini harita için maske: ortadaki oyuncu oku ve kenar simgeleri yok sayılır.</summary>
    public static byte[] MiniMaske(int w, int h)
    {
        var m = new byte[w * h]; double r = 0.11 * Math.Min(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            bool ok = x < 0.88 * w && y >= 0.10 * h && y < 0.88 * h && Math.Pow(x - w / 2.0, 2) + Math.Pow(y - h / 2.0, 2) > r * r;
            m[y * w + x] = (byte)(ok ? 1 : 0);
        }
        return m;
    }
}
