using System.IO.Compression;

namespace MiSABoT;

/// <summary>BGRA (4 bayt/piksel) görüntü. Ekran yakalama bu biçimde gelir.</summary>
public sealed class Goruntu
{
    public readonly int G, Y; public readonly byte[] P;
    public Goruntu(int g, int y, byte[] p = null) { G = Math.Max(1, g); Y = Math.Max(1, y); P = p ?? new byte[G * Y * 4]; }
    public int Ix(int x, int y) => (y * G + x) * 4;
    public (byte b, byte g, byte r) Px(int x, int y) { int i = Ix(x, y); return (P[i], P[i + 1], P[i + 2]); }
    public void Koy(int x, int y, byte b, byte g, byte r) { int i = Ix(x, y); P[i] = b; P[i + 1] = g; P[i + 2] = r; P[i + 3] = 255; }

    public Goruntu Kirp(int x, int y, int w, int h)
    {
        x = Uyum.Clamp(x, 0, G - 1); y = Uyum.Clamp(y, 0, Y - 1);
        w = Uyum.Clamp(w, 1, G - x); h = Uyum.Clamp(h, 1, Y - y);
        var o = new Goruntu(w, h);
        for (int j = 0; j < h; j++) Buffer.BlockCopy(P, Ix(x, y + j), o.P, j * w * 4, w * 4);
        return o;
    }
    public Goruntu KirpOran(double x1, double y1, double x2, double y2) =>
        Kirp((int)(x1 * G), (int)(y1 * Y), Math.Max(8, (int)((x2 - x1) * G)), Math.Max(8, (int)((y2 - y1) * Y)));

    public Gri Gri()
    {
        var o = new Gri(G, Y);
        for (int i = 0, n = G * Y; i < n; i++)
            o.P[i] = (byte)((P[i * 4] * 29 + P[i * 4 + 1] * 150 + P[i * 4 + 2] * 77) >> 8);
        return o;
    }
    /// <summary>OpenCV uyumlu HSV: H 0-179, S ve V 0-255.</summary>
    public static (int h, int s, int v) Hsv(byte b, byte g, byte r)
    {
        int mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
        int s = mx == 0 ? 0 : (d * 255 + mx / 2) / mx; double h;
        if (d == 0) h = 0;
        else if (mx == r) h = 60.0 * (g - b) / d;
        else if (mx == g) h = 120.0 + 60.0 * (b - r) / d;
        else h = 240.0 + 60.0 * (r - g) / d;
        if (h < 0) h += 360;
        return ((int)Math.Round(h / 2) % 180, s, mx);
    }
    public (int h, int s, int v) HsvPx(int x, int y) { int i = Ix(x, y); return Hsv(P[i], P[i + 1], P[i + 2]); }

    /// <summary>Alan ortalamasıyla ölçekleme (küçültmede INTER_AREA benzeri, büyütmede çift doğrusal).</summary>
    public Goruntu Olcekle(double f)
    {
        int ng = Math.Max(1, (int)Math.Round(G * f)), ny = Math.Max(1, (int)Math.Round(Y * f));
        return Boyutla(ng, ny);
    }
    public Goruntu Boyutla(int ng, int ny)
    {
        var o = new Goruntu(ng, ny);
        double sx = (double)G / ng, sy = (double)Y / ny;
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < ng; x++)
            {
                if (sx > 1 || sy > 1)
                {
                    int x0 = (int)(x * sx), x1 = Math.Max(x0 + 1, (int)((x + 1) * sx)), y0 = (int)(y * sy), y1 = Math.Max(y0 + 1, (int)((y + 1) * sy));
                    x1 = Math.Min(x1, G); y1 = Math.Min(y1, Y); int n = 0, b = 0, g = 0, r = 0;
                    for (int yy = y0; yy < y1; yy++) for (int xx = x0; xx < x1; xx++) { int i = Ix(xx, yy); b += P[i]; g += P[i + 1]; r += P[i + 2]; n++; }
                    o.Koy(x, y, (byte)(b / n), (byte)(g / n), (byte)(r / n));
                }
                else
                {
                    double fx = (x + 0.5) * sx - 0.5, fy = (y + 0.5) * sy - 0.5;
                    int ax = Uyum.Clamp((int)Math.Floor(fx), 0, G - 1), ay = Uyum.Clamp((int)Math.Floor(fy), 0, Y - 1);
                    int bx = Math.Min(ax + 1, G - 1), by = Math.Min(ay + 1, Y - 1); double tx = Uyum.Clamp(fx - ax, 0, 1), ty = Uyum.Clamp(fy - ay, 0, 1);
                    int o0 = o.Ix(x, y);
                    for (int c = 0; c < 3; c++)
                    {
                        double v = P[Ix(ax, ay) + c] * (1 - tx) * (1 - ty) + P[Ix(bx, ay) + c] * tx * (1 - ty) + P[Ix(ax, by) + c] * (1 - tx) * ty + P[Ix(bx, by) + c] * tx * ty;
                        o.P[o0 + c] = (byte)Math.Round(v);
                    }
                    o.P[o0 + 3] = 255;
                }
            }
        return o;
    }
    public double OrtalamaDoygunluk() { long t = 0; for (int y = 0; y < Y; y++) for (int x = 0; x < G; x++) t += HsvPx(x, y).s; return (double)t / (G * Y); }
    public double OrtalamaParlaklik() { long t = 0; for (int y = 0; y < Y; y++) for (int x = 0; x < G; x++) t += HsvPx(x, y).v; return (double)t / (G * Y); }
    public double OrtalamaFark(Goruntu b)
    {
        if (b.G != G || b.Y != Y) return 255; long t = 0;
        for (int i = 0; i < P.Length; i += 4) t += Math.Abs(P[i] - b.P[i]) + Math.Abs(P[i + 1] - b.P[i + 1]) + Math.Abs(P[i + 2] - b.P[i + 2]);
        return t / (3.0 * G * Y);
    }
}

/// <summary>Tek kanallı (gri) görüntü.</summary>
public sealed class Gri
{
    public readonly int G, Y; public readonly byte[] P;
    public Gri(int g, int y, byte[] p = null) { G = Math.Max(1, g); Y = Math.Max(1, y); P = p ?? new byte[G * Y]; }
    public byte this[int x, int y] { get => P[y * G + x]; set => P[y * G + x] = value; }
    public Gri Kirp(int x, int y, int w, int h)
    {
        x = Uyum.Clamp(x, 0, G - 1); y = Uyum.Clamp(y, 0, Y - 1); w = Uyum.Clamp(w, 1, G - x); h = Uyum.Clamp(h, 1, Y - y);
        var o = new Gri(w, h);
        for (int j = 0; j < h; j++) Buffer.BlockCopy(P, (y + j) * G + x, o.P, j * w, w);
        return o;
    }
    public Gri Olcekle(double f) => Boyutla(Math.Max(1, (int)Math.Round(G * f)), Math.Max(1, (int)Math.Round(Y * f)));
    public Gri Boyutla(int ng, int ny)
    {
        var o = new Gri(ng, ny); double sx = (double)G / ng, sy = (double)Y / ny;
        for (int y = 0; y < ny; y++)
            for (int x = 0; x < ng; x++)
            {
                if (sx > 1 || sy > 1)
                {
                    int x0 = (int)(x * sx), x1 = Math.Min(G, Math.Max(x0 + 1, (int)((x + 1) * sx))), y0 = (int)(y * sy), y1 = Math.Min(Y, Math.Max(y0 + 1, (int)((y + 1) * sy)));
                    int n = 0, t = 0; for (int yy = y0; yy < y1; yy++) for (int xx = x0; xx < x1; xx++) { t += P[yy * G + xx]; n++; }
                    o.P[y * ng + x] = (byte)(t / n);
                }
                else
                {
                    double fx = (x + 0.5) * sx - 0.5, fy = (y + 0.5) * sy - 0.5;
                    int ax = Uyum.Clamp((int)Math.Floor(fx), 0, G - 1), ay = Uyum.Clamp((int)Math.Floor(fy), 0, Y - 1);
                    int bx = Math.Min(ax + 1, G - 1), by = Math.Min(ay + 1, Y - 1); double tx = Uyum.Clamp(fx - ax, 0, 1), ty = Uyum.Clamp(fy - ay, 0, 1);
                    o.P[y * ng + x] = (byte)Math.Round(this[ax, ay] * (1 - tx) * (1 - ty) + this[bx, ay] * tx * (1 - ty) + this[ax, by] * (1 - tx) * ty + this[bx, by] * tx * ty);
                }
            }
        return o;
    }
    public Gri Bulanik()
    {
        var o = new Gri(G, Y);
        for (int y = 0; y < Y; y++) for (int x = 0; x < G; x++)
        {
            int t = 0, n = 0;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                int xx = x + i, yy = y + j; if (xx < 0 || yy < 0 || xx >= G || yy >= Y) continue;
                int w = (i == 0 ? 2 : 1) * (j == 0 ? 2 : 1); t += this[xx, yy] * w; n += w;
            }
            o.P[y * G + x] = (byte)(t / n);
        }
        return o;
    }
    /// <summary>Sobel kenar büyüklüğü (Canny yerine; şablon eşlemede ışık farkından etkilenmez).</summary>
    public Gri Kenar()
    {
        var b = Bulanik(); var o = new Gri(G, Y);
        for (int y = 1; y < Y - 1; y++) for (int x = 1; x < G - 1; x++)
        {
            int gx = -b[x - 1, y - 1] - 2 * b[x - 1, y] - b[x - 1, y + 1] + b[x + 1, y - 1] + 2 * b[x + 1, y] + b[x + 1, y + 1];
            int gy = -b[x - 1, y - 1] - 2 * b[x, y - 1] - b[x + 1, y - 1] + b[x - 1, y + 1] + 2 * b[x, y + 1] + b[x + 1, y + 1];
            int m = (Math.Abs(gx) + Math.Abs(gy)) / 2; o.P[y * G + x] = (byte)Math.Min(255, m < 30 ? 0 : m);
        }
        return o;
    }
    public double Ortalama() { long t = 0; foreach (var v in P) t += v; return (double)t / P.Length; }
    public double Sapma() { double m = Ortalama(), t = 0; foreach (var v in P) t += (v - m) * (v - m); return Math.Sqrt(t / P.Length); }
}

/// <summary>Normalize çapraz ilinti (TM_CCOEFF_NORMED) ile şablon arama.</summary>
public static class Eslestir
{
    public readonly record struct Sonuc(double Skor, int X, int Y, double Olcek);

    /// <summary>Şablonu görüntüde arar; maske (şablon boyunda, 0 = yok say) verilebilir. Bölge: aranacak sol üst köşe aralığı.</summary>
    public static Sonuc Bul(Gri g, Gri t, byte[] maske = null, int x0 = 0, int y0 = 0, int x1 = int.MaxValue, int y1 = int.MaxValue, int adim = 1)
    {
        if (t.G > g.G || t.Y > g.Y) return new Sonuc(-1, 0, 0, 1);
        x1 = Math.Min(x1, g.G - t.G); y1 = Math.Min(y1, g.Y - t.Y); x0 = Math.Max(0, x0); y0 = Math.Max(0, y0);
        int n = 0; double tt = 0;
        for (int i = 0; i < t.P.Length; i++) if (maske == null || maske[i] != 0) { tt += t.P[i]; n++; }
        if (n == 0) return new Sonuc(-1, 0, 0, 1);
        double tm = tt / n; var tc = new double[t.P.Length]; double tv = 0;
        for (int i = 0; i < t.P.Length; i++) if (maske == null || maske[i] != 0) { tc[i] = t.P[i] - tm; tv += tc[i] * tc[i]; }
        if (tv < 1e-6) return new Sonuc(-1, 0, 0, 1);
        double en = -2; int ex = 0, ey = 0;
        for (int y = y0; y <= y1; y += adim)
            for (int x = x0; x <= x1; x += adim)
            {
                double s = 0, s2 = 0, st = 0;
                for (int j = 0; j < t.Y; j++)
                {
                    int gi = (y + j) * g.G + x, ti = j * t.G;
                    for (int i = 0; i < t.G; i++, gi++, ti++)
                    {
                        if (maske != null && maske[ti] == 0) continue;
                        double v = g.P[gi]; s += v; s2 += v * v; st += v * tc[ti];
                    }
                }
                double gv = s2 - s * s / n; if (gv < 1e-6) continue;
                double r = st / Math.Sqrt(gv * tv);
                if (r > en) { en = r; ex = x; ey = y; }
            }
        return new Sonuc(en, ex, ey, 1);
    }

    /// <summary>Tüm konumlarda puanlar, birbirinden uzak en iyi n tepeyi döndürür (kaba arama için).</summary>
    public static List<Sonuc> Adaylar(Gri g, Gri t, byte[] maske, int n)
    {
        var l = new List<Sonuc>(); if (t.G > g.G || t.Y > g.Y) return l;
        int w = g.G - t.G + 1, h = g.Y - t.Y + 1; var sk = new double[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sk[y * w + x] = Bul(g, t, maske, x, y, x, y).Skor;
        int r = Math.Max(2, Math.Min(t.G, t.Y) / 2);
        for (int k = 0; k < n; k++)
        {
            int ei = -1; for (int i = 0; i < sk.Length; i++) if (ei < 0 || sk[i] > sk[ei]) ei = i;
            if (ei < 0 || sk[ei] < -1) break; int ex = ei % w, ey = ei / w; l.Add(new Sonuc(sk[ei], ex, ey, 1));
            for (int y = Math.Max(0, ey - r); y < Math.Min(h, ey + r + 1); y++) for (int x = Math.Max(0, ex - r); x < Math.Min(w, ex + r + 1); x++) sk[y * w + x] = -5;
        }
        return l;
    }

    /// <summary>Kaba (yarım/çeyrek) aramadan sonra tam çözünürlükte çevresinde inceltir.</summary>
    public static Sonuc HizliBul(Gri g, Gri t, byte[] maske = null)
    {
        int k = Math.Min(g.G, g.Y) > 160 && Math.Min(t.G, t.Y) >= 24 ? 4 : (Math.Min(t.G, t.Y) >= 12 ? 2 : 1);
        if (k == 1) return Bul(g, t, maske);
        var gk = g.Olcekle(1.0 / k); var tk = t.Olcekle(1.0 / k);
        byte[] mk = maske == null ? null : new Gri(t.G, t.Y, maske).Olcekle(1.0 / k).P.Select(v => (byte)(v > 127 ? 1 : 0)).ToArray();
        if (mk != null && mk.Length != tk.P.Length) mk = null;
        var s = Bul(gk, tk, mk);
        if (s.Skor < -1) return s;
        int cx = s.X * k, cy = s.Y * k;
        return Bul(g, t, maske, cx - 2 * k, cy - 2 * k, cx + 2 * k, cy + 2 * k);
    }

    /// <summary>Birkaç ölçekte arama; dönen X,Y şablon MERKEZİ (görüntü pikseli).</summary>
    public static Sonuc OlcekliBul(Gri g, Gri t, IEnumerable<double> olcekler, double dur = 0.9, Func<Gri, byte[]> maskeYap = null)
    {
        Sonuc en = new(-2, 0, 0, 1);
        foreach (var o in olcekler)
        {
            var ts = Math.Abs(o - 1) < 1e-6 ? t : t.Olcekle(o);
            if (ts.G >= g.G || ts.Y >= g.Y || Math.Min(ts.G, ts.Y) < 6) continue;
            var s = HizliBul(g, ts, maskeYap?.Invoke(ts));
            if (s.Skor > en.Skor) en = new Sonuc(s.Skor, s.X + ts.G / 2, s.Y + ts.Y / 2, o);
            if (s.Skor >= dur) break;
        }
        return en;
    }

    /// <summary>En iyi n eşleşme (aynı yerin çevresi bastırılarak).</summary>
    public static List<Sonuc> Adaylar(Gri g, Gri t, int n, double esik)
    {
        var liste = new List<Sonuc>();
        if (t.G > g.G || t.Y > g.Y) return liste;
        int w = g.G - t.G + 1, h = g.Y - t.Y + 1; var harita = new double[w * h];
        int nt = t.P.Length; double tm = t.P.Average(v => (double)v); var tc = t.P.Select(v => v - tm).ToArray(); double tv = tc.Sum(v => v * v);
        if (tv < 1e-6) return liste;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            double s = 0, s2 = 0, st = 0;
            for (int j = 0; j < t.Y; j++) { int gi = (y + j) * g.G + x, ti = j * t.G; for (int i = 0; i < t.G; i++, gi++, ti++) { double v = g.P[gi]; s += v; s2 += v * v; st += v * tc[ti]; } }
            double gv = s2 - s * s / nt; harita[y * w + x] = gv < 1e-6 ? -1 : st / Math.Sqrt(gv * tv);
        }
        for (int k = 0; k < n; k++)
        {
            int bi = 0; for (int i = 1; i < harita.Length; i++) if (harita[i] > harita[bi]) bi = i;
            if (harita[bi] < esik) break;
            int bx = bi % w, by = bi / w; liste.Add(new Sonuc(harita[bi], bx, by, 1));
            for (int y = Math.Max(0, by - 6); y <= Math.Min(h - 1, by + 6); y++) for (int x = Math.Max(0, bx - 6); x <= Math.Min(w - 1, bx + 6); x++) harita[y * w + x] = -2;
        }
        return liste;
    }
}

/// <summary>Bağımlılıksız PNG okuma/yazma (8 bit gri, RGB, RGBA; taramasız).</summary>
public static class Png
{
    public static Goruntu Coz(byte[] d)
    {
        int p = 8, w = 0, h = 0, tur = 0, derinlik = 0; var idat = new MemoryStream(); byte[] palet = null;
        while (p + 8 <= d.Length)
        {
            int n = (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3]; string t = System.Text.Encoding.ASCII.GetString(d, p + 4, 4);
            if (t == "IHDR") { w = Be(d, p + 8); h = Be(d, p + 12); derinlik = d[p + 16]; tur = d[p + 17]; if (d[p + 20] != 0) throw new NotSupportedException("taramalı PNG"); }
            else if (t == "PLTE") { palet = new byte[n]; Array.Copy(d, p + 8, palet, 0, n); }
            else if (t == "IDAT") idat.Write(d, p + 8, n);
            else if (t == "IEND") break;
            p += 12 + n;
        }
        if (derinlik != 8) throw new NotSupportedException("yalnız 8 bit PNG");
        int bpp = tur switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => throw new NotSupportedException("PNG türü") };
        idat.Position = 2; // zlib başlığı
        using var z = new DeflateStream(idat, CompressionMode.Decompress); var ham = new MemoryStream(); z.CopyTo(ham); var r = ham.ToArray();
        int sat = w * bpp; var onceki = new byte[sat]; var cur = new byte[sat]; var o = new Goruntu(w, h);
        for (int y = 0; y < h; y++)
        {
            int f = r[y * (sat + 1)]; Array.Copy(r, y * (sat + 1) + 1, cur, 0, sat);
            for (int i = 0; i < sat; i++)
            {
                int a = i >= bpp ? cur[i - bpp] : 0, b = onceki[i], c = i >= bpp ? onceki[i - bpp] : 0;
                cur[i] = (byte)(cur[i] + f switch { 0 => 0, 1 => a, 2 => b, 3 => (a + b) / 2, 4 => Paeth(a, b, c), _ => 0 });
            }
            for (int x = 0; x < w; x++)
            {
                byte R, G, B;
                switch (tur)
                {
                    case 0: case 4: R = G = B = cur[x * bpp]; break;
                    case 3: int pi = cur[x] * 3; R = palet[pi]; G = palet[pi + 1]; B = palet[pi + 2]; break;
                    default: R = cur[x * bpp]; G = cur[x * bpp + 1]; B = cur[x * bpp + 2]; break;
                }
                o.Koy(x, y, B, G, R);
            }
            (onceki, cur) = (cur, onceki);
        }
        return o;
    }
    static int Be(byte[] d, int i) => (d[i] << 24) | (d[i + 1] << 16) | (d[i + 2] << 8) | d[i + 3];
    static int Paeth(int a, int b, int c) { int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c); return pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }

    public static byte[] Kodla(Goruntu g)
    {
        var ham = new MemoryStream();
        for (int y = 0; y < g.Y; y++) { ham.WriteByte(0); for (int x = 0; x < g.G; x++) { int i = g.Ix(x, y); ham.WriteByte(g.P[i + 2]); ham.WriteByte(g.P[i + 1]); ham.WriteByte(g.P[i]); } }
        var zz = new MemoryStream(); zz.WriteByte(0x78); zz.WriteByte(0x9C);
        using (var z = new DeflateStream(zz, CompressionLevel.Fastest, true)) { ham.Position = 0; ham.CopyTo(z); }
        uint ad = Adler(ham.ToArray()); zz.WriteByte((byte)(ad >> 24)); zz.WriteByte((byte)(ad >> 16)); zz.WriteByte((byte)(ad >> 8)); zz.WriteByte((byte)ad);
        var o = new MemoryStream(); o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13]; Yaz(ihdr, 0, g.G); Yaz(ihdr, 4, g.Y); ihdr[8] = 8; ihdr[9] = 2;
        Parca(o, "IHDR", ihdr); Parca(o, "IDAT", zz.ToArray()); Parca(o, "IEND", Array.Empty<byte>());
        return o.ToArray();
    }
    public static Gri GriCoz(byte[] d) => Coz(d).Gri();
    static void Yaz(byte[] b, int i, int v) { b[i] = (byte)(v >> 24); b[i + 1] = (byte)(v >> 16); b[i + 2] = (byte)(v >> 8); b[i + 3] = (byte)v; }
    static void Parca(Stream o, string t, byte[] veri)
    {
        var u = new byte[4]; Yaz(u, 0, veri.Length); o.Write(u); var tb = System.Text.Encoding.ASCII.GetBytes(t); o.Write(tb); o.Write(veri);
        uint c = Crc(tb, veri); Yaz(u, 0, (int)c); o.Write(u);
    }
    static uint[] _tablo;
    static uint Crc(byte[] a, byte[] b)
    {
        _tablo ??= Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; }).ToArray();
        uint r = 0xFFFFFFFF; foreach (var x in a.Concat(b)) r = _tablo[(r ^ x) & 0xFF] ^ (r >> 8); return r ^ 0xFFFFFFFF;
    }
    static uint Adler(byte[] d) { uint a = 1, b = 0; foreach (var x in d) { a = (a + x) % 65521; b = (b + a) % 65521; } return (b << 16) | a; }
}
