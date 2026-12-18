using Xunit;

namespace MiSABoT.Testler;

/// <summary>Alan ölçümü: sahte arazi dokusunda mini harita kayması, yanlış eşleşmenin reddi, eski botun dönüş kuralları.</summary>
public class AlanTestleri
{
    /// <summary>Tekrarsız, yumuşak arazi dokusu (değer gürültüsü + yollar).</summary>
    public static Gri Dunya(int g = 1400, int y = 1100, int tohum = 7)
    {
        var r = new Random(tohum); int a = 24; int gw = g / a + 2, gh = y / a + 2; var d = new double[gw * gh];
        for (int i = 0; i < d.Length; i++) d[i] = r.NextDouble();
        var o = new Gri(g, y);
        for (int yy = 0; yy < y; yy++) for (int xx = 0; xx < g; xx++)
            {
                int cx = xx / a, cy = yy / a; double fx = (xx % a) / (double)a, fy = (yy % a) / (double)a;
                double v = d[cy * gw + cx] * (1 - fx) * (1 - fy) + d[cy * gw + cx + 1] * fx * (1 - fy) + d[(cy + 1) * gw + cx] * (1 - fx) * fy + d[(cy + 1) * gw + cx + 1] * fx * fy;
                o.P[yy * g + xx] = (byte)(40 + 150 * v);
            }
        for (int k = 0; k < 25; k++) { int x0 = r.Next(g), y0 = r.Next(y), x1 = r.Next(g), y1 = r.Next(y); for (int s = 0; s < 600; s++) { int px = x0 + (x1 - x0) * s / 600, py = y0 + (y1 - y0) * s / 600; for (int q = 0; q < 3; q++) if (px + q < g) o.P[py * g + px + q] = 230; } }
        return o;
    }

    /// <summary>Mini harita görünümü: dünyada (mx,my) merkezli, ortada oyuncu oku, rastgele yaratık noktaları.</summary>
    public static Gri Gorunum(Gri dunya, int mx, int my, int w = 300, int h = 230, int nokta = 12, int tohum = 1)
    {
        var o = dunya.Kirp(mx - w / 2, my - h / 2, w, h); var r = new Random(tohum);
        for (int k = 0; k < nokta; k++) { int x = r.Next(4, w - 4), y = r.Next(4, h - 4); for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) o.P[(y + j) * w + x + i] = 250; }
        for (int j = -6; j <= 6; j++) for (int i = -Math.Abs(j) / 2; i <= Math.Abs(j) / 2; i++) o.P[(h / 2 + j) * w + w / 2 + i] = 255;
        return o;
    }

    [Theory]
    [InlineData(0, 0)] [InlineData(12, -8)] [InlineData(40, 25)] [InlineData(-70, 30)] [InlineData(0, -80)] [InlineData(95, 0)]
    public void KaymaDogruOlculur(int dx, int dy)
    {
        var w = Dunya(); var refg = Gorunum(w, 700, 550, tohum: 1); var g = Gorunum(w, 700 + dx, 550 + dy, tohum: 2);
        var k = AlanOlcum.Hesapla(refg, g);
        Assert.NotNull(k);
        Assert.InRange(k!.Value.Dx, dx - 2, dx + 2); Assert.InRange(k.Value.Dy, dy - 2, dy + 2);
        Assert.True(k.Value.Uyan >= 2);
        Assert.InRange(k.Value.Sapma, 100 * Math.Sqrt(dx * dx + dy * dy) / 115 - 2, 100 * Math.Sqrt(dx * dx + dy * dy) / 115 + 2);
    }

    [Fact]
    public void BaskaYerdeOlcumYok()
    {
        var w = Dunya(); var refg = Gorunum(w, 700, 550); var g = Gorunum(Dunya(tohum: 99), 500, 400);
        Assert.Null(AlanOlcum.Hesapla(refg, g));
    }

    [Fact]
    public void KucukKaymaSiniriAsmaz()
    {
        // ~10 m yürüme: mini haritada 15 px; sınır %60 -> dönüş yok
        var w = Dunya(); var k = AlanOlcum.Hesapla(Gorunum(w, 700, 550), Gorunum(w, 715, 552, tohum: 5));
        Assert.NotNull(k); Assert.True(k!.Value.Sapma < 20, $"%{k.Value.Sapma:0}");
    }

    [Fact]
    public void DonusKurallariEskiBotlaAyni()
    {
        Assert.Null(AlanOlcum.Sebep(true, 1.5, false, 0, 0, 0, false));                 // dışarıda 2 sn dolmadı
        Assert.Equal("disari", AlanOlcum.Sebep(true, 2.1, false, 0, 0, 0, false));
        Assert.Null(AlanOlcum.Sebep(true, 5, true, 0, 0, 0, false));                    // vurulan hedef bitiriliyor
        Assert.Null(AlanOlcum.Sebep(false, 0, false, 50, 5, 9, true));                  // av 60 sn durmadıkça dönüş yok
        Assert.Null(AlanOlcum.Sebep(false, 0, false, 70, 3, 0, false));                 // takılma var ama yürüyor: sıkışma değil
        Assert.Equal("sikisma", AlanOlcum.Sebep(false, 0, false, 70, 3, 0, true));
        Assert.Null(AlanOlcum.Sebep(false, 0, false, 100, 0, 8, false));
        Assert.Equal("av_yok", AlanOlcum.Sebep(false, 0, false, 130, 0, 8, false));
        Assert.Null(AlanOlcum.Sebep(false, 0, false, 170, 1, 1, false));
        Assert.Equal("av_yok", AlanOlcum.Sebep(false, 0, false, 190, 1, 2, false));
        var t = 1000.0; var dur = Enumerable.Range(0, 20).Select(i => (t - i, 30.0 + i * 0.1, 10.0)).ToList();
        Assert.True(AlanOlcum.Hareketsiz(dur, t));
        Assert.False(AlanOlcum.Hareketsiz(dur.Select(k => (k.Item1, k.Item2 + (k.Item1 % 2) * 6, k.Item3)), t));
        Assert.False(AlanOlcum.Hareketsiz(dur.Take(10), t));                             // az ölçüm
    }
}
public class AlanSureTesti
{
    [Fact]
    public void OlcumYeterinceHizli()
    {
        var w = AlanTestleri.Dunya(); var r = AlanTestleri.Gorunum(w, 700, 550); var g = AlanTestleri.Gorunum(w, 730, 560, tohum: 3);
        AlanOlcum.Hesapla(r, g); var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 5; i++) AlanOlcum.Hesapla(r, g);
        Assert.True(sw.ElapsedMilliseconds / 5 < 400, $"{sw.ElapsedMilliseconds / 5} ms");
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "alan_sure.txt"), (sw.ElapsedMilliseconds / 5).ToString());
    }
}
