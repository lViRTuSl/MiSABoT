namespace MiSABoT;

/// <summary>Alan: mini haritada oyuncunun öğretilen merkeze uzaklığı. Eski bot ORB + RANSAC (≥10 uyan nokta) kullanıyordu;
/// burada 9 parça (merkez + çevresinde 8) ayrı ayrı aranır, en az 2 parçanın aynı kaymayı göstermesi gerekir. Tek bir yanlış
/// eşleşme (benzer arazi, hareket eden yaratık/oyuncu noktaları) ölçüm sayılmaz. Birim: mini haritanın yarı boyunun %'si (eski botla aynı).</summary>
public static class AlanOlcum
{
    public readonly record struct Olcum(double Dx, double Dy, double Skor, int Uyan, int Bulunan, double Yarim)
    {
        public double Sapma => 100 * Math.Sqrt(Dx * Dx + Dy * Dy) / Yarim;
    }
    public const double ESIK = 0.6;

    /// <summary>Kutu boyu öğrenilenden farklıysa iki durum denenir (eski bot benzerlik dönüşümüyle ikisini de karşılıyordu):
    /// harita yakınlaşmış (merkez görüntüsü yeni boya ölçeklenir) ya da yalnız görüş alanı değişmiş (ölçek aynı).</summary>
    public static Olcum? Hesapla(Gri refg, Gri anlik)
    {
        if (refg == null || anlik == null || anlik.G < 40 || anlik.Y < 30) return null;
        if (Math.Abs(refg.G - anlik.G) <= 2 && Math.Abs(refg.Y - anlik.Y) <= 2) return Tek(refg.G == anlik.G && refg.Y == anlik.Y ? refg : refg.Boyutla(anlik.G, anlik.Y), anlik);
        var a = Tek(refg.Boyutla(anlik.G, anlik.Y), anlik); var b = Tek(refg, anlik);
        if (a == null) return b; if (b == null) return a;
        return (b.Value.Uyan, b.Value.Skor) .CompareTo((a.Value.Uyan, a.Value.Skor)) > 0 ? b : a;
    }

    static Olcum? Tek(Gri refg, Gri anlik)
    {
        if (refg.G < 40 || refg.Y < 30) return null;
        double rcx = refg.G / 2.0, rcy = refg.Y / 2.0, acx = anlik.G / 2.0, acy = anlik.Y / 2.0;
        var kk = anlik.Olcekle(0.5); var rk = refg.Olcekle(0.5); var k4 = anlik.Olcekle(0.25); var r4 = refg.Olcekle(0.25);
        int pw = (int)(refg.G * 0.28), ph = (int)(refg.Y * 0.28);
        if (pw >= anlik.G || ph >= anlik.Y) return null;
        var bulunan = new List<(double dx, double dy, double s)>();
        for (int iy = -1; iy <= 1; iy++)
            for (int ix = -1; ix <= 1; ix++)
            {
                int rx = (int)(rcx + ix * 0.24 * refg.G - pw / 2.0), ry = (int)(rcy + iy * 0.24 * refg.Y - ph / 2.0);
                byte[] mk = null, mkk = null, mk4 = null;
                if (ix == 0 && iy == 0)                                  // merkezdeki oyuncu oku yok sayılır
                {
                    double rr = 0.30 * Math.Min(pw, ph);
                    mk = new byte[pw * ph]; for (int y = 0; y < ph; y++) for (int x = 0; x < pw; x++) mk[y * pw + x] = (byte)(Math.Pow(x - pw / 2.0, 2) + Math.Pow(y - ph / 2.0, 2) > rr * rr ? 1 : 0);
                }
                var p = refg.Kirp(rx, ry, pw, ph); var pk = rk.Kirp(rx / 2, ry / 2, pw / 2, ph / 2); var p4 = r4.Kirp(rx / 4, ry / 4, pw / 4, ph / 4);
                if (mk != null)
                {
                    var mg = new Gri(pw, ph, mk.Select(v => (byte)(v * 255)).ToArray());
                    mkk = mg.Boyutla(pk.G, pk.Y).P.Select(v => (byte)(v > 127 ? 1 : 0)).ToArray(); mk4 = mg.Boyutla(p4.G, p4.Y).P.Select(v => (byte)(v > 127 ? 1 : 0)).ToArray();
                }
                // kaba (1/4) -> en iyi 3 aday 1/2'de inceltilir -> tam çözünürlükte son ayar
                Eslestir.Sonuc s = new(-2, 0, 0, 1);
                foreach (var c in Eslestir.Adaylar(k4, p4, mk4, 3)) { var y2 = Eslestir.Bul(kk, pk, mkk, c.X * 2 - 2, c.Y * 2 - 2, c.X * 2 + 2, c.Y * 2 + 2); if (y2.Skor > s.Skor) s = y2; }
                if (s.Skor < ESIK - 0.1) continue;
                s = Eslestir.Bul(anlik, p, mk, s.X * 2 - 2, s.Y * 2 - 2, s.X * 2 + 2, s.Y * 2 + 2); if (s.Skor < ESIK) continue;
                // ref'teki rx, anlıkta s.X'te: oyuncu (anlık ortası) ref'te acx - (s.X - rx) noktasında
                bulunan.Add((acx - (s.X - rx) - rcx, acy - (s.Y - ry) - rcy, s.Skor));
            }
        if (bulunan.Count < 2) return null;
        double tol = Math.Max(3, 0.04 * Math.Min(refg.G, refg.Y));
        var en = bulunan.Select(b => bulunan.Where(o => Math.Abs(o.dx - b.dx) <= tol && Math.Abs(o.dy - b.dy) <= tol).ToList())
                        .OrderByDescending(l => l.Count).ThenByDescending(l => l.Average(o => o.s)).First();
        if (en.Count < 2) return null;
        return new Olcum(en.Average(o => o.dx), en.Average(o => o.dy), en.Average(o => o.s), en.Count, bulunan.Count, Math.Min(refg.G, refg.Y) / 2.0);
    }

    /// <summary>Eski botun karar kuralları (misa_yardimci.py alan_dongu): dışarıda 2 sn (vurulan hedef bitirilir, en çok 20 sn);
    /// av durduysa (60 sn ne öldürme ne hasar) sıkışma = 3 takılma + 30 sn kıpırdamama; av yok = 8 uzak hedef ve 120 sn, ya da 180 sn.</summary>
    public static string Sebep(bool disari, double disariSure, bool dovus, double bos, int takil60, int uzak60, bool hareketsiz)
    {
        if (disari) return disariSure >= 2 && !dovus ? "disari" : null;
        if (bos <= 60) return null;
        if (takil60 >= 3 && hareketsiz) return "sikisma";
        if (uzak60 >= 8 && bos > 120) return "av_yok";
        if (bos > 180 && takil60 + uzak60 >= 3) return "av_yok";
        return null;
    }

    /// <summary>Son 30 sn'de en az 15 ölçüm ve x/y oynaması %4'ten az (eski botla aynı).</summary>
    public static bool Hareketsiz(IEnumerable<(double t, double x, double y)> konumlar, double t)
    {
        var l = konumlar.Where(k => t - k.t <= 30).ToList();
        return l.Count >= 15 && l.Max(k => k.x) - l.Min(k => k.x) < 4 && l.Max(k => k.y) - l.Min(k => k.y) < 4;
    }
}
