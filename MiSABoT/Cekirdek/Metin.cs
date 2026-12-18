using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MiSABoT;

/// <summary>OCR metinlerini ayrıştırma (seviye, ad, mesafe, oran, yüzde, TP…). Saf işlevler: testlenebilir.</summary>
public static class Metin
{
    static readonly CultureInfo TR = new("tr-TR");
    public const string Buyuk = "A-ZÇĞİÖŞÜ", Kucuk = "a-zçğıöşü";
    const string SAYI = @"(\d{1,3}(?:[.,]\d{3})+|\d+)";
    const string ONEK = @"(?:\b[S5s][vVsS5İIiyY][Ss]?\.?(?=\s*\d|\s+[A-ZÇĞİÖŞÜ])|\bSİS)";

    public static int? SeviyeBul(string m)
    {
        var x = Regex.Match(m ?? "", @"[S5s][vVyY]\.?\s*(\d{1,3})");
        if (!x.Success) return null;
        var g = x.Groups[1].Value; int sv = g.Length == 3 ? int.Parse(g[..2]) : int.Parse(g);
        return sv is >= 1 and <= 99 ? sv : null;
    }
    public static long Sayi(string x) => long.Parse(Regex.Replace(x, "[.,]", ""));
    /// <summary>"772 / 800" → (772, 800).</summary>
    public static (long a, long b)? OranBul(string m)
    {
        var x = Regex.Match(m ?? "", SAYI + @"\s*/\s*" + SAYI);
        if (!x.Success) return null;
        long a = Sayi(x.Groups[1].Value), b = Sayi(x.Groups[2].Value);
        return b > 0 && a <= b ? (a, b) : null;
    }
    static string AdTemizle(string ad)
    {
        ad = Regex.Replace(ad, @"\S*\d+[.,]?\d*\s*m\b.*$", "");
        ad = Regex.Replace(ad, @"\barkanda\w*|\bönünde\w*", " ", RegexOptions.IgnoreCase);
        ad = Regex.Replace(ad, "[^A-Za-zçğıöşüÇĞİÖŞÜ ]", " ");
        return string.Join(" ", ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 1));
    }
    /// <summary>"Sv. 17 Kulboynuz Bekçi · 1m" → ("Kulboynuz Bekçi", 17).</summary>
    public static (string ad, int? sv)? SvAd(string m)
    {
        m = Regex.Replace(m ?? "", "(?<=[a-zçğıöşü])(?=[A-ZÇĞİÖŞÜ])", " ");
        m = Regex.Replace(m, @"(?<=[A-Za-zçğıöşü])(?=\d+\s*m\b)", " ");
        var x = Regex.Match(m, ONEK + @"\s*(\d{1,3})?\s*(.*)");
        if (x.Success)
        {
            var ad = AdTemizle(x.Groups[2].Value); int? sv = x.Groups[1].Success && x.Groups[1].Value != "" ? int.Parse(x.Groups[1].Value) : null;
            if (sv > 99) sv = int.Parse(sv.ToString()[..2]);
            if (ad.Length >= 3) return (ad, sv);
        }
        if (Regex.IsMatch(m, @"\d\s*m\b")) { var ad = AdTemizle(m); if (ad.Length >= 3) return (ad, null); }
        return null;
    }
    /// <summary>Mesafe adayları: ok simgesi rakam okunabilir ('▾12 m' → '412 m'), ilk hanesi atılmış hali de aday.</summary>
    public static List<double> MesafeAdaylari(string m)
    {
        m = Regex.Replace(m ?? "", @"(?<=[A-Za-zçğıöşü])(?=\d+\s*m\b)", " ");
        var x = Regex.Match(Regex.Replace(m, ONEK + @"\s*\d{1,3}", ""), @"(\d{1,3})(?:[.,]\d+)?\s*m\b");
        if (!x.Success) return new();
        var g = x.Groups[1].Value; var l = new List<double> { double.Parse(g) };
        if (g.Length >= 2) l.Add(double.Parse(g[1..]));
        return l;
    }
    public static double? YuzdeBul(string m)
    {
        var x = Regex.Match(m ?? "", @"%\s*(\d{1,3}(?:[.,]\d+)?)"); if (!x.Success) x = Regex.Match(m ?? "", @"(\d{1,3}(?:[.,]\d+)?)\s*%");
        if (!x.Success) return null;
        var v = double.Parse(x.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        return v <= 100 ? v : null;
    }
    public static bool PortalMi(string m)
    {
        foreach (Match k in Regex.Matches((m ?? "").ToLower(TR), "[A-Za-zçğıöşüÇĞİÖŞÜ0-9]+"))
        {
            var s = k.Value;
            if (s.Contains("portal") || Regex.IsMatch(s, "p[oö0][rfn]?[tf][aâ][lhıi1]") || Benzerlik(s, "portalı") >= 0.7 || Benzerlik(s, "portali") >= 0.7) return true;
        }
        return false;
    }
    static readonly Dictionary<char, char> KATLA = new()
    {
        ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['İ'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u', ['Ç'] = 'c', ['Ğ'] = 'g', ['Ö'] = 'o', ['Ş'] = 's', ['Ü'] = 'u',
        ['l'] = 'i', ['I'] = 'i', ['1'] = 'i', ['|'] = 'i', ['!'] = 'i', ['j'] = 'i', ['0'] = 'o', ['5'] = 's'
    };
    /// <summary>Karşılaştırma anahtarı: Türkçe harfler sadeleşir, karışan glifler birleşir.</summary>
    public static string Katla(string m)
    {
        var sb = new StringBuilder();
        foreach (var c in m ?? "") { var k = KATLA.TryGetValue(c, out var r) ? r : char.ToLowerInvariant(c); if (k >= 'a' && k <= 'z') sb.Append(k); }
        return sb.ToString();
    }
    public static string TrSade(string m)
    {
        var sb = new StringBuilder();
        foreach (var c in m ?? "") sb.Append(c switch { 'ı' or 'İ' or 'i' => 'I', 'ğ' or 'Ğ' => 'G', 'ü' or 'Ü' => 'U', 'ş' or 'Ş' => 'S', 'ö' or 'Ö' => 'O', 'ç' or 'Ç' => 'C', _ => char.ToUpperInvariant(c) });
        return sb.ToString();
    }
    /// <summary>difflib.SequenceMatcher.ratio benzeri (en uzun ortak alt dizi temelli).</summary>
    public static double Benzerlik(string a, string b)
    {
        if (a.Length + b.Length == 0) return 1;
        return 2.0 * Eslesen(a, 0, a.Length, b, 0, b.Length) / (a.Length + b.Length);
    }
    static int Eslesen(string a, int a0, int a1, string b, int b0, int b1)
    {
        int en = 0, ei = 0, ej = 0;
        for (int i = a0; i < a1; i++) for (int j = b0; j < b1; j++)
        {
            int k = 0; while (i + k < a1 && j + k < b1 && a[i + k] == b[j + k]) k++;
            if (k > en) { en = k; ei = i; ej = j; }
        }
        if (en == 0) return 0;
        return en + Eslesen(a, a0, ei, b, b0, ej) + Eslesen(a, ei + en, a1, b, ej + en, b1);
    }
    public static double? SureOku(string m)
    {
        var x = Regex.Match(TrSade(m), @"(\d+(?:[.,]\d+)?)\s*(SN|S|DK|SA)\b");
        if (!x.Success) return null;
        var v = double.Parse(x.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        return v * (x.Groups[2].Value switch { "DK" => 60, "SA" => 3600, _ => 1 });
    }
    public static string AdDuzelt(string m)
    {
        m = Regex.Replace((m ?? "").Trim(), @"[^\wçğıöşüÇĞİÖŞÜ' -]", "").Trim();
        return string.Join(" ", m.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w[..1] + w[1..].ToLower(TR)));
    }
    /// <summary>Büyük başlıkta boşluk düşebilir; kart altındaki küçük ad boşlukları doğru verir.</summary>
    public static string AdBirlestir(string baslik, string kart)
    {
        var b = string.Join(" ", (baslik ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var k = string.Join(" ", (kart ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (b != "" && !b.Contains(' ') && k.Contains(' ') && b.Length == k.Replace(" ", "").Length)
        {
            var sb = new StringBuilder(); int j = 0;
            foreach (var c in k) { if (c == ' ') sb.Append(' '); else sb.Append(b[j++]); }
            return sb.ToString();
        }
        return b != "" ? b : k;
    }
    /// <summary>C panelindeki "a / b" TP satırı (b en az 9 hane).</summary>
    public static (long a, long b)? CCift(string m)
    {
        (long, long)? en = null;
        foreach (Match g in Regex.Matches(m ?? "", @"(\d[\d.,]{4,})\s*[/|\\Il]?\s*(\d[\d.,]{8,})"))
        {
            long.TryParse(Regex.Replace(g.Groups[1].Value, @"\D", ""), out var a); long.TryParse(Regex.Replace(g.Groups[2].Value, @"\D", ""), out var b);
            if (b >= 100_000_000 && a >= 0 && a <= b && (en == null || b > en.Value.Item2)) en = (a, b);
        }
        return en;
    }
    public record OyunYKutu(bool Yazi, int? Kalan, int? Yaratik, long? Tp, string Satir);
    /// <summary>Oyunun Misa Yardımcısı kutusu: "06:26:40 kaldı · 12 yaratık", "+401.269 TP".</summary>
    public static OyunYKutu OyunYAyristir(string baslik, string sure, string tp)
    {
        bool yazi = TrSade(baslik ?? "").Contains("YARDIM");
        if (!yazi) return new(false, null, null, null, "");
        var k = Regex.Match(sure ?? "", @"(\d{1,2}):([0-5]\d):([0-5]\d)\s*[kK]al"); var y = Regex.Match(sure ?? "", @"(\d+)\s*[yY]ar");
        var t = Regex.Match((tp ?? "").Replace(" ", ""), @"\+?\s*([\d.,]+)\s*TP");
        int? kalan = k.Success ? int.Parse(k.Groups[1].Value) * 3600 + int.Parse(k.Groups[2].Value) * 60 + int.Parse(k.Groups[3].Value) : ((sure ?? "").Length >= 4 ? 0 : null);
        long? tpv = null; if (t.Success) { var d = Regex.Replace(t.Groups[1].Value, @"\D", ""); if (d != "") tpv = long.Parse(d); }
        return new(true, kalan, y.Success ? int.Parse(y.Groups[1].Value) : null, tpv, (sure ?? "").Length > 40 ? sure[..40] : sure ?? "");
    }
    /// <summary>Tuş adı geçerli mi: "F1", "ALT+4", "z", "TAB"…</summary>
    public static bool TusGecerli(string t)
    {
        if (string.IsNullOrWhiteSpace(t)) return false;
        foreach (var p in t.ToUpperInvariant().Split('+').Select(x => x.Trim()).Where(x => x != ""))
            if (!Tuslar.Vk(p).HasValue) return false;
        return true;
    }
    public static int SurumSayi(string s)
    {
        var p = Regex.Matches(s ?? "", @"\d+").Cast<Match>().Select(m => int.Parse(m.Value)).ToList(); while (p.Count < 3) p.Add(0);
        return p[0] * 1_000_000 + p[1] * 1000 + p[2];
    }
    public static string SayiTr(double v, int d = 0) => v.ToString("N" + d, TR);
}

/// <summary>Tuş adı → sanal tuş kodu (VK).</summary>
public static class Tuslar
{
    public static int? Vk(string k)
    {
        k = (k ?? "").Trim().ToUpperInvariant();
        if (k.Length >= 2 && k[0] == 'F' && int.TryParse(k[1..], out var f) && f is >= 1 and <= 12) return 0x6F + f;
        switch (k)
        {
            case "SPACE": return 0x20; case "TAB": return 0x09; case "ESC": return 0x1B; case "ENTER": return 0x0D;
            case "ALT": return 0x12; case "CTRL": return 0x11; case "SHIFT": return 0x10;
            case "UP": return 0x26; case "DOWN": return 0x28; case "LEFT": return 0x25; case "RIGHT": return 0x27;
        }
        if (k.Length == 1)
        {
            char c = k[0];
            if (c >= 'A' && c <= 'Z' || c >= '0' && c <= '9') return c;
            return c switch { '-' => 0xBD, '=' => 0xBB, ',' => 0xBC, '.' => 0xBE, _ => null };
        }
        return null;
    }
    public static List<int> Vkler(string t) => (t ?? "").ToUpperInvariant().Split('+').Select(x => x.Trim()).Where(x => x != "").Select(x => Vk(x) ?? 0).Where(v => v != 0).ToList();
}
