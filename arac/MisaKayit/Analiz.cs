using System.Text;

namespace MisaKayit;

// Kayıt bitince kısa ön analiz: şifreli mi, paket boyutları, etiket anındaki paketler.
static class Analiz
{
    static string Ip(uint x) => $"{x & 255}.{(x >> 8) & 255}.{(x >> 16) & 255}.{x >> 24}";

    static double Entropi(IEnumerable<Paket> ps)
    {
        var f = new long[256]; long n = 0;
        foreach (var p in ps) for (int i = 0; i < p.YukLen; i++) { f[p.Ip[p.YukOff + i]]++; n++; }
        if (n == 0) return 0;
        double h = 0; foreach (var c in f) if (c > 0) { double q = (double)c / n; h -= q * Math.Log2(q); }
        return h;
    }

    static double Yazdirilabilir(IEnumerable<Paket> ps)
    {
        long y = 0, n = 0;
        foreach (var p in ps) for (int i = 0; i < p.YukLen; i++) { byte c = p.Ip[p.YukOff + i]; n++; if (c >= 32 && c < 127) y++; }
        return n == 0 ? 0 : (double)y / n;
    }

    static List<string> Metinler(IEnumerable<Paket> ps, int azami)
    {
        var s = new List<string>(); var set = new HashSet<string>();
        foreach (var p in ps)
        {
            int bas = -1;
            for (int i = 0; i <= p.YukLen; i++)
            {
                bool ok = i < p.YukLen && p.Ip[p.YukOff + i] >= 32 && p.Ip[p.YukOff + i] < 127;
                if (ok) { if (bas < 0) bas = i; continue; }
                if (bas >= 0 && i - bas >= 6)
                {
                    var t = Encoding.ASCII.GetString(p.Ip, p.YukOff + bas, Math.Min(i - bas, 60));
                    if (set.Add(t)) { s.Add(t); if (s.Count >= azami) return s; }
                }
                bas = -1;
            }
        }
        return s;
    }

    static bool Icerir(Paket p, byte[] ara)
    {
        for (int i = 0; i + ara.Length <= p.YukLen; i++)
        {
            int j = 0; while (j < ara.Length && (p.Ip[p.YukOff + i + j] | 0x20) == (ara[j] | 0x20)) j++;
            if (j == ara.Length) return true;
        }
        return false;
    }

    static string Hex(Paket p, int n)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < Math.Min(n, p.YukLen); i++) sb.Append(p.Ip[p.YukOff + i].ToString("x2"));
        return sb.ToString();
    }

    // İlk baytlarda paket uzunluğu açıkça yazıyor mu? (şifreli gövdede bile çerçeve başlığı açık olabilir)
    static string UzunlukAlani(List<Paket> ps)
    {
        int n = 0, le2 = 0, be2 = 0, le4 = 0;
        foreach (var p in ps)
        {
            if (p.YukLen < 4) continue; n++;
            int a = p.Ip[p.YukOff] | p.Ip[p.YukOff + 1] << 8, b = p.Ip[p.YukOff] << 8 | p.Ip[p.YukOff + 1];
            int c = p.Ip[p.YukOff] | p.Ip[p.YukOff + 1] << 8 | p.Ip[p.YukOff + 2] << 16 | p.Ip[p.YukOff + 3] << 24;
            int L = p.YukLen;
            if (a == L || a == L - 2 || a == L - 4) le2++;
            if (b == L || b == L - 2 || b == L - 4) be2++;
            if (c == L || c == L - 4) le4++;
        }
        if (n == 0) return "-";
        return $"2 bayt LE %{100 * le2 / n}, 2 bayt BE %{100 * be2 / n}, 4 bayt LE %{100 * le4 / n}";
    }

    static string Karar(double e, bool acikMetin)
    {
        if (acikMetin) return "ŞİFRESİZ (sohbet metni açıkça görünüyor)";
        if (e >= 7.6) return "büyük olasılıkla ŞİFRELİ ya da sıkıştırılmış";
        if (e < 6.5) return "büyük olasılıkla ŞİFRESİZ (ya da basit kodlama)";
        return "BELİRSİZ / karışık";
    }

    public static string Yap(List<Paket> tum, List<(long Us, int No)> et, string[] ad, Func<long, string> sure)
    {
        var r = new StringBuilder();
        r.AppendLine("=== MisaKayit ön analiz ===");
        if (tum.Count == 0)
        {
            r.AppendLine("Oyuna ait paket yakalanamadı. Oyun açık ve karakter oyundayken kaydet; VPN/DPI aracı varsa kapatıp tekrar dene.");
            return r.ToString();
        }
        tum.Sort((x, y) => x.Us.CompareTo(y.Us));
        var yuklu = tum.Where(p => p.YukLen > 0).ToList();
        double sn = Math.Max(1, (tum[^1].Us - tum[0].Us) / 1e6);
        r.AppendLine($"Süre {sn:0} sn · paket {tum.Count} (yüklü {yuklu.Count}) · giden {yuklu.Where(p => p.Giden).Sum(p => (long)p.YukLen) / 1024} KB · gelen {yuklu.Where(p => !p.Giden).Sum(p => (long)p.YukLen) / 1024} KB");

        var ara = Encoding.ASCII.GetBytes("misatest");
        var ara16 = Encoding.Unicode.GetBytes("misatest");
        var bulunan = yuklu.Where(p => Icerir(p, ara) || Icerir(p, ara16)).ToList();
        int t6 = et.Count(e => e.No == 6);
        r.AppendLine(bulunan.Count > 0
            ? $"Bilinen metin testi: 'misatest' {bulunan.Count} pakette AÇIK görüldü."
            : t6 > 0 ? $"Bilinen metin testi: 'misatest' {t6} kez yazıldı ama trafikte GÖRÜLMEDİ (şifreleme/sıkıştırma işareti)."
                     : "Bilinen metin testi yapılmadı (6 etiketi yok).");

        var gruplar = yuklu.GroupBy(p => (p.Pr, p.Rip, p.Rport, p.Lport)).OrderByDescending(g => g.Sum(p => (long)p.YukLen)).Take(5).ToList();
        string genel = null;
        foreach (var g in gruplar)
        {
            var l = g.ToList();
            r.AppendLine($"\n--- {(g.Key.Pr == 6 ? "TCP" : "UDP")} {Ip(g.Key.Rip)}:{g.Key.Rport} (yerel {g.Key.Lport}) · {l.Count} yüklü paket");
            foreach (var yon in new[] { false, true })
            {
                var y = l.Where(p => p.Giden == yon).ToList();
                if (y.Count < 10) continue;
                double e = Entropi(y);
                bool acik = bulunan.Any(p => p.Giden == yon && p.Rip == g.Key.Rip);
                r.AppendLine($" {(yon ? "GİDEN" : "GELEN")}: {y.Count} paket, {y.Sum(p => (long)p.YukLen) / 1024} KB, entropi {e:0.00}/8, yazdırılabilir %{100 * Yazdirilabilir(y):0} → {Karar(e, acik)}");
                genel ??= Karar(e, bulunan.Count > 0);
                r.AppendLine($"   uzunluk alanı: {UzunlukAlani(y)}");
                r.AppendLine("   ilk bayt: " + string.Join(" ", y.GroupBy(p => p.Ip[p.YukOff]).OrderByDescending(q => q.Count()).Take(6).Select(q => $"{q.Key:x2}(%{100 * q.Count() / y.Count})")));
                r.AppendLine("   boyutlar: " + string.Join(" ", y.GroupBy(p => p.YukLen).OrderByDescending(q => q.Count()).Take(10).Select(q => $"{q.Key}×{q.Count()}")));
                var m = Metinler(y, 8);
                if (m.Count > 0) r.AppendLine("   okunabilir: " + string.Join(" | ", m));
            }
        }
        r.Insert(0, $"SONUÇ: {genel ?? "yetersiz veri"}\n");

        if (et.Count > 0)
        {
            r.AppendLine("\n=== Etiketler (etiketten 1 sn önce → 2 sn sonra, ana bağlantı) ===");
            var ana = gruplar[0].Key;
            var al = yuklu.Where(p => (p.Pr, p.Rip, p.Rport, p.Lport) == ana).ToList();
            double toplamSn = Math.Max(1, (al[^1].Us - al[0].Us) / 1e6);
            var oran = al.GroupBy(p => (p.Giden, p.YukLen)).ToDictionary(g => g.Key, g => g.Count() / toplamSn);
            foreach (var grup in et.GroupBy(e => e.No).OrderBy(g => g.Key))
            {
                var pencereler = grup.Select(e => al.Where(p => p.Us >= e.Us - 1_000_000 && p.Us <= e.Us + 2_000_000).ToList()).ToList();
                r.AppendLine($"\n{grup.Key} {ad[grup.Key]} ({grup.Count()} kez)");
                var imza = pencereler.SelectMany(w => w.Select(p => (p.Giden, p.YukLen)).Distinct())
                    .GroupBy(k => k).Select(k => (k.Key, Pay: (double)k.Count() / pencereler.Count,
                        Bek: Math.Min(1, (oran.TryGetValue(k.Key, out var o) ? o : 0) * 3)))
                    .Where(k => grup.Count() >= 2 && k.Pay >= 0.6 && k.Pay / Math.Max(k.Bek, 0.02) >= 3)
                    .OrderByDescending(k => k.Pay / Math.Max(k.Bek, 0.02)).Take(5).ToList();
                if (imza.Count > 0) r.AppendLine("  aday imza: " + string.Join(", ", imza.Select(k => $"{(k.Key.Giden ? "→" : "←")}{k.Key.YukLen}B (%{100 * k.Pay:0} pencerede)")));
                foreach (var (e, w) in grup.Zip(pencereler).Take(3))
                    r.AppendLine($"  [{sure(e.Item1)}] " + string.Join(" ", w.Take(14).Select(p => $"{(p.Giden ? "→" : "←")}{p.YukLen}:{Hex(p, 4)}")));
            }
        }
        r.AppendLine("\nNot: kayıt yalnız oyunun bağlantılarını içerir. Ham veri oyun.pcap (Wireshark ile açılır).");
        return r.ToString();
    }
}
