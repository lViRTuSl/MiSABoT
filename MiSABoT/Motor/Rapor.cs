using System.IO.Compression;
using System.Text;
using System.Text.Json;
namespace MiSABoT;

/// <summary>Raporlar, öğrenilen alışkanlıklar, istatistik, mod karşılaştırma, verimlilik, günlük temizlik.</summary>
public partial class Motor
{
    static string RaporJson => Path.Combine(Ayarlar.Klasor, "misabot_rapor.json");
    static string OzetMd => Path.Combine(Ayarlar.Klasor, "misabot_ozet.md");
    static readonly HashSet<string> GEZINTI = new(StringComparer.OrdinalIgnoreCase) { "z", "TAB", "SPACE", "w", "a", "s", "d" };
    public static readonly Dictionary<string, int> HataSay = new();

    void RaporDongu()
    {
        Vt.OturumAc(Guncelleme.Surum); double son = Zaman.Simdi, bas = Zaman.Simdi, sonTem = 0;
        try { sonTem = Vt.Sayi(Vt.Sorgu("SELECT MAX(t) FROM olay WHERE tur='durum' AND deger LIKE 'temizlik%'").FirstOrDefault()?[0]); } catch { }
        while (D.Calis)
        {
            Zaman.Uyu(1); double t = Zaman.Simdi;
            if (Zaman.Unix - sonTem >= 86400 && t - bas >= 600) { sonTem = Zaman.Unix; try { Vt.Temizle(); } catch (Exception e) { Hata("vt_temizle", e); } }
            if (t - son >= 300) { son = t; try { Vt.OturumGuncelle(); RaporYaz(); } catch (Exception e) { Hata("rapor", e); } Analiz.Zamanla(t - bas); Teshis.Arkada(); }
        }
        try { Vt.OturumGuncelle(); RaporYaz(); } catch (Exception e) { Hata("rapor_son", e); }
    }

    static double Ortanca(IList<double> l) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); int n = s.Count; return n % 2 == 1 ? s[n / 2] : (s[n / 2 - 1] + s[n / 2]) / 2; }
    static double Yuzdelik(IList<double> l, double p) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); double k = (s.Count - 1) * p / 100; int f = (int)k; return f + 1 < s.Count ? s[f] + (s[f + 1] - s[f]) * (k - f) : s[f]; }
    static string S(object o) => o?.ToString() ?? "";

    /// <summary>Klavye ve ekran (beceri çubuğu) olaylarından beceri/pot/buff önerileri.</summary>
    public static Dictionary<string, List<Dictionary<string, object>>> Ogren(int gun = 14, int enAz = 5)
    {
        var sonuc = new Dictionary<string, List<Dictionary<string, object>>> { ["beceri"] = new(), ["pot"] = new(), ["buff"] = new(), ["gezinti"] = new() };
        double t0 = Zaman.Simdi - gun * 86400;
        var rows = Vt.Sorgu("SELECT t,tur,deger,hp,mp,hedef,hedef_tur FROM olay WHERE t>$0 AND tur IN ('tus','hedef_bas') ORDER BY t", t0);
        var tus = new Dictionary<string, List<(double t, double hp, double mp, double h, string ht)>>(); var sira = new Dictionary<string, List<int>>(); List<string> seg = null;
        void Kapat() { if (seg != null) for (int i = 0; i < seg.Count; i++) { if (!sira.ContainsKey(seg[i])) sira[seg[i]] = new(); sira[seg[i]].Add(i); } }
        foreach (var r in rows)
        {
            if (S(r[1]) == "hedef_bas") { Kapat(); seg = new(); continue; }
            var d = S(r[2]); if (!tus.ContainsKey(d)) tus[d] = new();
            tus[d].Add((Vt.Sayi(r[0]), Vt.Sayi(r[3]), Vt.Sayi(r[4]), Vt.Sayi(r[5]), S(r[6])));
            if (seg != null && Vt.Sayi(r[5]) > 0 && !seg.Contains(d) && !GEZINTI.Contains(d)) seg.Add(d);
        }
        Kapat();
        foreach (var (k, b) in tus)
        {
            if (b.Count < enAz) continue;
            var ts = b.Select(x => x.t).ToList(); var ara = ts.Zip(ts.Skip(1), (x, y) => y - x).Where(x => x > 0.3).ToList(); var cd = ara.Where(x => x >= 0.8 && x <= 180).ToList();
            var hp = b.Select(x => x.hp).ToList(); var mp = b.Select(x => x.mp).ToList(); double savas = b.Average(x => x.h);
            double? med = cd.Count > 0 ? Ortanca(cd) : null;
            double? cv = cd.Count >= 3 && med > 0 ? Math.Sqrt(cd.Average(x => Math.Pow(x - cd.Average(), 2))) / med : null;
            var bilgi = new Dictionary<string, object> { ["tus"] = k, ["kullanim"] = b.Count, ["savas_orani"] = Math.Round(savas, 2), ["hp_medyan"] = Math.Round(Ortanca(hp), 1), ["mp_medyan"] = Math.Round(Ortanca(mp), 1), ["aralik_medyan"] = med is double m ? Math.Round(m, 1) : null };
            if (GEZINTI.Contains(k)) { sonuc["gezinti"].Add(bilgi); continue; }
            double hm = Ortanca(hp), mm = Ortanca(mp);
            if ((k.StartsWith("F") && (hm < 75 || mm < 70)) || hm < 60)
            { var tip = hm <= mm ? "hp" : "mp"; bilgi["tip"] = tip; bilgi["esik_oneri"] = (int)Math.Min(90, Math.Max(15, Yuzdelik(tip == "hp" ? hp : mp, 75) + 5)); sonuc["pot"].Add(bilgi); }
            else if (med >= 15 && (savas < 0.5 || cv < 0.35)) { bilgi["sure_oneri"] = (int)Math.Round(med.Value); bilgi["mod_oneri"] = savas < 0.6 ? "her_zaman" : "hedef_varken"; sonuc["buff"].Add(bilgi); }
            else
            {
                var turler = b.Where(x => x.h > 0 && x.ht != "").GroupBy(x => x.ht).OrderByDescending(g => g.Count()).ToList(); var hedef = "hepsi";
                if (turler.Count > 0 && turler[0].Key != "normal" && turler[0].Count() >= 0.7 * turler.Sum(g => g.Count())) hedef = turler[0].Key;
                bilgi["bekleme_oneri"] = cd.Count >= 3 ? Math.Round(Yuzdelik(cd, 10), 1) : null; bilgi["sira_ort"] = sira.TryGetValue(k, out var sl) ? Math.Round(sl.Average(), 2) : 99.0; bilgi["hedef_oneri"] = hedef;
                sonuc["beceri"].Add(bilgi);
            }
        }
        EkranOgren(sonuc, t0);
        sonuc["beceri"] = sonuc["beceri"].OrderBy(x => Convert.ToDouble(x.GetValueOrDefault("sira_ort", 99.0))).ThenByDescending(x => Convert.ToInt32(x["kullanim"])).ToList();
        return sonuc;
    }

    static void EkranOgren(Dictionary<string, List<Dictionary<string, object>>> sonuc, double t0)
    {
        var bek = new Dictionary<string, List<double>>();
        foreach (var r in Vt.Sorgu("SELECT deger FROM olay WHERE tur='ekran_bekleme' AND t>$0", t0)) { var p = S(r[0]).Split('|'); if (p.Length == 2 && double.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) { if (!bek.ContainsKey(p[0])) bek[p[0]] = new(); bek[p[0]].Add(v); } }
        var pot = new Dictionary<string, List<(double hp, double mp)>>();
        foreach (var r in Vt.Sorgu("SELECT deger,hp,mp FROM olay WHERE tur='ekran_pot' AND t>$0", t0)) { var k = S(r[0]); if (!pot.ContainsKey(k)) pot[k] = new(); pot[k].Add((Vt.Sayi(r[1]), Vt.Sayi(r[2]))); }
        var basis = new Dictionary<string, List<(double hp, double mp, double h, string mod)>>(); var sira = new Dictionary<string, List<int>>(); List<string> seg = null;
        void Kapat() { if (seg != null) for (int i = 0; i < seg.Count; i++) { if (!sira.ContainsKey(seg[i])) sira[seg[i]] = new(); sira[seg[i]].Add(i); } }
        foreach (var r in Vt.Sorgu("SELECT t,deger,hp,mp,hedef,hedef_tur,mod,tur FROM olay WHERE tur IN ('ekran_kullan','hedef_bas') AND t>$0 ORDER BY t", t0))
        {
            var k = S(r[1]);
            if (S(r[7]) == "ekran_kullan" && Karar.YUVA.ContainsKey(k))
            { if (!basis.ContainsKey(k)) basis[k] = new(); basis[k].Add((Vt.Sayi(r[2]), Vt.Sayi(r[3]), Vt.Sayi(r[4]), S(r[6]))); if (seg != null && !seg.Contains(k) && k is not ("F4" or "F5")) seg.Add(k); }
            else { Kapat(); seg = new(); }
        }
        Kapat();
        var mevcut = sonuc.Where(kv => kv.Key != "gezinti").SelectMany(kv => kv.Value.Select(x => (kv.Key, x))).GroupBy(x => S(x.x["tus"])).ToDictionary(g => g.Key, g => g.First());
        foreach (var (k, b) in basis)
        {
            if (b.Count < 5 || k is "F4" or "F5") continue;
            double savas = b.Average(x => x.h); var cd = bek.GetValueOrDefault(k) ?? new();
            var bilgi = new Dictionary<string, object> { ["tus"] = k, ["kullanim"] = b.Count, ["savas_orani"] = Math.Round(savas, 2), ["kaynak"] = "ekran", ["oyun_kullanim"] = b.Count(x => x.mod == "gozlem"), ["hp_medyan"] = Math.Round(Ortanca(b.Select(x => x.hp).ToList()), 1), ["mp_medyan"] = Math.Round(Ortanca(b.Select(x => x.mp).ToList()), 1), ["aralik_medyan"] = cd.Count > 0 ? Math.Round(Ortanca(cd), 1) : null };
            if (k is "r" or "q" or "e") bilgi["not"] = "R/Q/E: sürekli tuşlar listesinde";
            string liste;
            if (savas < 0.4 && cd.Count > 0 && Ortanca(cd) >= 15) { bilgi["sure_oneri"] = (int)Math.Round(Ortanca(cd)); bilgi["mod_oneri"] = "her_zaman"; liste = "buff"; }
            else { bilgi["bekleme_oneri"] = cd.Count >= 3 ? Math.Round(Ortanca(cd), 1) : null; bilgi["sira_ort"] = sira.TryGetValue(k, out var sl) ? Math.Round(sl.Average(), 2) : 99.0; bilgi["hedef_oneri"] = "hepsi"; liste = "beceri"; }
            if (mevcut.TryGetValue(k, out var e)) sonuc[e.Key].Remove(e.x);
            sonuc[liste].Add(bilgi);
        }
        foreach (var (k, b) in pot)
        {
            if (b.Count < 3) continue; double hm = Ortanca(b.Select(x => x.hp).ToList()), mm = Ortanca(b.Select(x => x.mp).ToList()); var tip = hm <= mm ? "hp" : "mp";
            var bilgi = new Dictionary<string, object> { ["tus"] = k, ["kullanim"] = b.Count, ["savas_orani"] = 0, ["kaynak"] = "ekran", ["tip"] = tip, ["hp_medyan"] = Math.Round(hm, 1), ["mp_medyan"] = Math.Round(mm, 1), ["aralik_medyan"] = null, ["esik_oneri"] = (int)Math.Min(90, Math.Max(15, Yuzdelik(b.Select(x => tip == "hp" ? x.hp : x.mp).ToList(), 75) + 3)) };
            sonuc["pot"].RemoveAll(x => S(x["tus"]) == k); sonuc["pot"].Add(bilgi);
        }
    }

    public static Dictionary<string, object> ModKarsilastir(int saat = 24)
    {
        double t0 = Zaman.Simdi - saat * 3600; var sonuc = new Dictionary<string, object>();
        foreach (var mod in new[] { "gozlem", "oyun", "arac", "elle" })
        {
            double n = Vt.Sayi(Vt.Sorgu("SELECT COUNT(*) FROM anlik WHERE t>$0 AND oyunda=1 AND mod=$1", t0, mod)[0][0]); if (n < 30) continue; double sa = n * 2 / 3600;
            double ol = Vt.Sayi(Vt.Sorgu("SELECT COUNT(*) FROM olay WHERE t>$0 AND tur='oldurme' AND mod=$1", t0, mod)[0][0]);
            double pot = Vt.Sayi(Vt.Sorgu("SELECT COUNT(*) FROM olay WHERE t>$0 AND tur IN ('arac_pot','ekran_pot') AND mod=$1", t0, mod)[0][0]);
            var tp = Vt.Sorgu("SELECT tp FROM anlik WHERE t>$0 AND mod=$1 AND tp IS NOT NULL ORDER BY t", t0, mod).Select(r => Vt.Sayi(r[0])).ToList(); double kaz = 0;
            for (int i = 1; i < tp.Count; i++) { double p0 = tp[i - 1], p1 = tp[i]; if (p0 >= 85 && p1 <= 15) kaz += 100 - p0 + p1; else if (p1 - p0 >= 0 && p1 - p0 < 20) kaz += p1 - p0; }
            var hp = Vt.Sorgu("SELECT AVG(hp), SUM(hp<30)*1.0/COUNT(*) FROM anlik WHERE t>$0 AND mod=$1 AND oyunda=1 AND hp>0", t0, mod)[0];
            sonuc[mod] = new { dk = Math.Round(sa * 60), oldurme_saat = Math.Round(ol / sa, 1), tp_saat = Math.Round(kaz / sa, 1), pot_saat = Math.Round(pot / sa, 1), ort_hp = Math.Round(Vt.Sayi(hp[0]), 1), hp30_alti_oran = Math.Round(Vt.Sayi(hp[1]) * 100, 1) };
        }
        return sonuc;
    }

    public static Dictionary<string, object> Istatistik(int saat = 24)
    {
        double t0 = Zaman.Simdi - saat * 3600; var q = Vt.Sorgu("SELECT COUNT(*), SUM(oyunda), SUM(hedef), SUM(acik), SUM(kor) FROM anlik WHERE t>$0", t0)[0];
        double Sn(object o) => Vt.Sayi(o) * 2; double oyunda = Sn(q[1]);
        var say = Vt.Sorgu("SELECT tur || ':' || kaynak, COUNT(*) FROM olay WHERE t>$0 GROUP BY tur, kaynak", t0).ToDictionary(r => S(r[0]), r => Vt.Sayi(r[1]));
        double sa = Math.Max(oyunda / 3600, 1e-9);
        var tp = Vt.Sorgu("SELECT sv, tp FROM anlik WHERE t>$0 AND tp IS NOT NULL AND sv IS NOT NULL ORDER BY t", t0); double kaz = 0;
        for (int i = 1; i < tp.Count; i++) { double s0 = Vt.Sayi(tp[i - 1][0]), s1 = Vt.Sayi(tp[i][0]), p0 = Vt.Sayi(tp[i - 1][1]), p1 = Vt.Sayi(tp[i][1]); if (s1 == s0) kaz += Math.Max(0, p1 - p0); else if (s1 > s0) kaz += 100 - p0 + p1; }
        var hpk = Vt.Sorgu("SELECT hp_kaynak, COUNT(*) FROM anlik WHERE t>$0 GROUP BY hp_kaynak", t0).ToDictionary(r => S(r[0]), r => Vt.Sayi(r[1]));
        double G(string k) => say.GetValueOrDefault(k);
        return new() { ["oyunda_dk"] = Math.Round(oyunda / 60), ["savas_orani"] = Math.Round(Vt.Sayi(q[2]) / Math.Max(1, Vt.Sayi(q[1])), 2), ["arac_acik_dk"] = Math.Round(Sn(q[3]) / 60), ["kor_saldiri_dk"] = Math.Round(Sn(q[4]) / 60), ["oldurme"] = G("oldurme:arac"), ["olum"] = G("olum:arac"), ["oldurme_saat"] = Math.Round(G("oldurme:arac") / sa, 1), ["tp_yuzde_saat"] = Math.Round(kaz / sa, 2), ["arac_pot_saat"] = Math.Round(G("arac_pot:arac") / sa, 1), ["arac_beceri_saat"] = Math.Round(G("arac_beceri:arac") / sa), ["kullanici_tus_saat"] = Math.Round(G("tus:kullanici") / sa), ["hp_kaynagi"] = hpk, ["olay"] = say };
    }

    public static double TpArtisi(IEnumerable<double?> seri)
    {
        double top = 0; double? once = null;
        foreach (var x in seri) { if (x == null) continue; if (once != null) { double d = x.Value - once.Value; if (d < -50) d += 100; if (d > 0 && d <= 5) top += d; } once = x; }
        return top;
    }

    /// <summary>Oturum satırları (tarih, sv, dk, öldürme/sa, TP/sa, HP pot/sa, MP pot/sa, baskın yaratıklar) ve yaratık satırları.</summary>
    public (List<string[]> oturum, List<string[]> yaratik) Verimlilik(int oturumSay = 20, double enAzDk = 10)
    {
        var adlar = Vt.Sorgu("SELECT ad, COUNT(*) FROM karsilasma WHERE ad IS NOT NULL GROUP BY ad HAVING COUNT(*) >= 3").Select(r => (S(r[0]), (int)Vt.Sayi(r[1])));
        var esle = Karar.AdKumele(adlar); var otr = new List<string[]>();
        foreach (var o in Vt.Sorgu("SELECT id, bas, bit FROM oturum ORDER BY id DESC LIMIT $0", oturumSay * 3))
        {
            double bas = Vt.Sayi(o[1]), bit = o[2] == null ? Vt.Sayi(Vt.Sorgu("SELECT MAX(t) FROM anlik")[0][0]) : Vt.Sayi(o[2]); if (bit <= bas) continue;
            var sat = Vt.Sorgu("SELECT tp, sv FROM anlik WHERE t BETWEEN $0 AND $1 AND acik=1 AND oyunda=1 ORDER BY t", bas, bit);
            double tum = Vt.Sayi(Vt.Sorgu("SELECT COUNT(*) FROM anlik WHERE t BETWEEN $0 AND $1", bas, bit)[0][0]); double dk = (bit - bas) / 60 * sat.Count / Math.Max(1, tum);
            if (dk < enAzDk) continue; double sa = dk / 60, tp = TpArtisi(sat.Select(x => x[0] == null ? (double?)null : Vt.Sayi(x[0])));
            double ol = Vt.Sayi(Vt.Sorgu("SELECT COUNT(*) FROM olay WHERE tur='oldurme' AND t BETWEEN $0 AND $1", bas, bit)[0][0]);
            var pot = Vt.Sorgu("SELECT deger, COUNT(*) FROM olay WHERE tur='arac_pot' AND t BETWEEN $0 AND $1 GROUP BY deger", bas, bit);
            double hpP = pot.Where(p => S(p[0]).ToUpperInvariant().Contains(a.Hp.Tus.ToUpperInvariant())).Sum(p => Vt.Sayi(p[1])), mpP = pot.Where(p => S(p[0]).ToUpperInvariant().Contains(a.Mp.Tus.ToUpperInvariant())).Sum(p => Vt.Sayi(p[1]));
            var bask = Vt.Sorgu("SELECT ad, COUNT(*) FROM karsilasma WHERE bas BETWEEN $0 AND $1 AND oldu=1 GROUP BY ad", bas, bit).Where(r => esle.ContainsKey(S(r[0]))).GroupBy(r => esle[S(r[0])]).Select(g => (g.Key, g.Sum(r => Vt.Sayi(r[1])))).OrderByDescending(x => x.Item2).Take(3).Select(x => x.Key);
            var sv = sat.Where(x => x[1] != null).GroupBy(x => (int)Vt.Sayi(x[1])).OrderByDescending(g => g.Count()).Select(g => g.Key.ToString()).FirstOrDefault() ?? "-";
            otr.Add(new[] { DateTimeOffset.FromUnixTimeSeconds((long)bas).ToLocalTime().ToString("dd.MM HH:mm"), sv, $"{dk:0}", $"{ol / sa:0}", Metin.SayiTr(tp / sa, 1), $"{hpP / sa:0}", $"{mpP / sa:0}", string.Join(", ", bask) });
            if (otr.Count >= oturumSay) break;
        }
        var yr = new Dictionary<string, (int n, int o, List<double> su, List<double> al)>();
        foreach (var r in Vt.Sorgu("SELECT ad, oldu, sure, alinan FROM karsilasma WHERE ad IS NOT NULL"))
        {
            if (!esle.TryGetValue(S(r[0]), out var ad)) continue; if (!yr.ContainsKey(ad)) yr[ad] = (0, 0, new(), new()); var y = yr[ad]; y.n++; bool oldu = Vt.Sayi(r[1]) > 0; if (oldu) y.o++;
            if (oldu && r[2] != null) y.su.Add(Vt.Sayi(r[2])); if (r[3] != null) y.al.Add(Vt.Sayi(r[3])); yr[ad] = y;
        }
        var ys = yr.Where(kv => kv.Value.n >= 20).OrderByDescending(kv => kv.Value.o).Select(kv => new[] { kv.Key, kv.Value.n.ToString(), kv.Value.o.ToString(), kv.Value.su.Count > 0 ? $"{Ortanca(kv.Value.su):0.0}" : "-", kv.Value.al.Count > 0 ? $"{kv.Value.al.Average():0.0}" : "-", $"%{100.0 * kv.Value.o / kv.Value.n:0}" }).ToList();
        return (otr, ys);
    }

    /// <summary>Bugün/dün özeti ve son 12 aktif saat (saatlik/gunluk tablolarından).</summary>
    public static Dictionary<string, object> IstatOzet()
    {
        Dictionary<string, object> Oz(object[] r)
        {
            if (r == null) return null; double sn = Vt.Sayi(r[1]), sa = sn / 3600; bool ok = sa >= 1.0 / 6; double ol = Vt.Sayi(r[2]), tp = Vt.Sayi(r[3]), don = Vt.Sayi(r[4]);
            return new() { ["sa"] = Math.Round(sa, 2), ["dk"] = Math.Round(sn / 60), ["ol"] = ol, ["tp_kaz"] = Math.Round(tp, 3), ["ol_sa"] = ok ? Math.Round(ol / sa, 1) : null, ["tp_sa"] = ok ? Math.Round(tp / sa, 3) : null, ["don"] = don, ["don_sa"] = ok ? Math.Round(don / sa, 1) : null, ["kop"] = Vt.Sayi(r[5]), ["atla"] = Vt.Sayi(r[6]) };
        }
        var g = Vt.Sorgu("SELECT key,sn,ol,tp,don,kop,atla FROM gunluk ORDER BY key DESC LIMIT 2"); if (g.Count == 0) return null;
        var s = Vt.Sorgu("SELECT key,sn,ol,tp,don,kop,atla FROM saatlik WHERE sn>=60 OR ol>0 ORDER BY key DESC LIMIT 12"); s.Reverse();
        var yar = Vt.Sorgu("SELECT ad, COUNT(*) n FROM karsilasma WHERE oldu=1 AND bas>$0 GROUP BY ad ORDER BY n DESC LIMIT 1", Zaman.Unix - 86400).FirstOrDefault();
        var bu = Oz(g[0]); if (yar != null) bu["yar"] = new[] { S(yar[0]), S(yar[1]) };
        return new() { ["gun"] = S(g[0][0]), ["bu"] = bu, ["dun"] = g.Count > 1 ? Oz(g[1]) : null, ["saat"] = s.Select(r => new object[] { S(r[0]).Length >= 13 ? S(r[0]).Substring(11, 2) : S(r[0]), Oz(r) }).ToList() };
    }

    public static string SaglikMetni()
    {
        var o = D.OcrSay; double top = o["hedef_ok"] + o["hedef_yok"], tpt = o["tp_ok"] + o["tp_yok"];
        var p = new List<string> { top > 0 ? $"hedef okuma %{100 * o["hedef_ok"] / top:0}" : "hedef okuma -", tpt > 0 ? $"TP okuma %{100 * o["tp_ok"] / tpt:0}" : "TP okuma -" };
        lock (HataSay)
        {
            int hs = HataSay.Where(k => !k.Key.StartsWith("yeniden:")).Sum(k => k.Value), yb = HataSay.Where(k => k.Key.StartsWith("yeniden:")).Sum(k => k.Value);
            p.Add($"{hs} hata" + (hs > 0 ? $" (en çok: {HataSay.Where(k => !k.Key.StartsWith("yeniden:")).OrderByDescending(k => k.Value).First().Key})" : ""));
            if (yb > 0) p.Add($"{yb} iş parçacığı yeniden başladı");
        }
        return string.Join(" · ", p);
    }

    public static Dictionary<string, object> Durum()
    {
        var tp = (TpKesinMetin() ?? "").Split('\n'); string hedef = D.Hedef && D.HedefAd != "" ? $"{D.HedefAd[..Math.Min(24, D.HedefAd.Length)]} · %{D.HedefHp:0}" + (D.HedefMesafe is double m && Zaman.Simdi - D.MesafeT < 3 ? $" · {m:0} m" : "") : "";
        var a = Ayarlar.A;
        return new()
        {
            ["surum"] = Guncelleme.Surum, ["acik"] = D.Acik, ["oyunda"] = D.Oyunda, ["hp"] = Math.Round(D.Hp), ["mp"] = Math.Round(D.Mp), ["sv"] = D.Seviye,
            ["tp"] = tp[0] != "" ? tp[0] : D.Tp is double p ? $"TP %{p}" : "", ["seviye_eta"] = tp.Length > 1 ? tp[1] : "", ["hedef"] = hedef, ["oldurme"] = D.Oldurme,
            ["sure"] = (int)(Zaman.Simdi - D.Baslangic), ["mesaj"] = D.Mesaj, ["durma"] = D.Acik ? "" : D.DurmaSebebi, ["donus"] = D.Donus,
            ["oyun_yard"] = D.OyBekle, ["oy_kalan"] = D.OyBekle ? D.Oy?.Kalan : null, ["oy_tp"] = D.OyBekle ? D.Oy?.Tp : null,
            ["profil"] = a.Profil, ["portal"] = a.Otohedef.PortalMod, ["koymod"] = a.KoyMod, ["oyuny"] = !a.OyunYard ? "kapali" : a.OyunYardMod,
            ["guncelleme"] = new { otomatik = a.Guncelleme.Otomatik, durum = Guncelleme.Durum }, ["saglik"] = SaglikMetni()
        };
    }

    public Dictionary<string, object> RaporYaz()
    {
        var yar = Vt.Sorgu("SELECT y.ad, y.seviye, y.tur, COUNT(k.id), SUM(k.oldu), AVG(CASE WHEN k.oldu=1 THEN k.sure END), AVG(k.alinan), AVG(CASE WHEN k.oldu=1 AND k.sure>0 THEN k.tp*60.0/k.sure END) FROM yaratik y LEFT JOIN karsilasma k ON k.ad=y.ad GROUP BY y.ad ORDER BY COUNT(k.id) DESC LIMIT 150")
            .Select(r => new Dictionary<string, object> { ["ad"] = S(r[0]), ["sv"] = r[1], ["tur"] = S(r[2]), ["n"] = Vt.Sayi(r[3]), ["ol"] = Vt.Sayi(r[4]), ["ttk"] = r[5] == null ? null : Math.Round(Vt.Sayi(r[5]), 1), ["al"] = r[6] == null ? null : Math.Round(Vt.Sayi(r[6]), 1), ["tpdk"] = r[7] == null ? null : Math.Round(Vt.Sayi(r[7]), 3) }).ToList();
        var otr = Vt.Sorgu("SELECT bas,bit,surum,sv0,tp0,sv1,tp1,oldurme,arac_sn FROM oturum ORDER BY id DESC LIMIT 30").Select(r => r).ToList();
        var r = new Dictionary<string, object>
        {
            ["surum"] = Guncelleme.Surum, ["zaman"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), ["durum"] = Durum(), ["ogrenilen"] = Ogren(), ["seviye"] = D.Seviye, ["tp"] = D.Tp,
            ["olay_sayilari"] = Vt.Sorgu("SELECT tur, COUNT(*) FROM olay GROUP BY tur").ToDictionary(x => S(x[0]), x => Vt.Sayi(x[1])),
            ["ocr"] = new { sayac = D.OcrSay, okunamayan = D.Okunamayan.Liste(), son_ms = Math.Round(D.OcrMs) },
            ["oturumlar"] = otr, ["yaratiklar"] = yar, ["istatistik_24s"] = Istatistik(), ["mod_karsilastirma"] = ModKarsilastir(), ["istat"] = IstatOzet()
        };
        var j = JsonSerializer.Serialize(r, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        File.WriteAllText(RaporJson + ".tmp", j); Uyum.Tasi(RaporJson + ".tmp", RaporJson, true);
        try { OzetYaz(r, yar); } catch (Exception e) { Hata("ozet_md", e); }
        return r;
    }

    void OzetYaz(Dictionary<string, object> r, List<Dictionary<string, object>> yar)
    {
        var i = (Dictionary<string, object>)r["istatistik_24s"]; var og = (Dictionary<string, List<Dictionary<string, object>>>)r["ogrenilen"]; var oc = D.OcrSay;
        double okO = oc["hedef_ok"] / Math.Max(1.0, oc["hedef_ok"] + oc["hedef_yok"]); var sb = new StringBuilder();
        sb.AppendLine($"# MiSABoT özeti — v{r["surum"]} — {r["zaman"]}").AppendLine().AppendLine($"Seviye {D.Seviye} · TP %{D.Tp} · {TpKesinMetin()?.Replace("\n", " · ")}").AppendLine();
        sb.AppendLine("## Son 24 saat").AppendLine($"- Oyunda {i["oyunda_dk"]} dk (araç açık {i["arac_acik_dk"]} dk, kör saldırı {i["kor_saldiri_dk"]} dk), savaş oranı %{Math.Round(Convert.ToDouble(i["savas_orani"]) * 100)}")
          .AppendLine($"- Öldürme {i["oldurme"]} ({i["oldurme_saat"]}/saat) · ölüm {i["olum"]} · TP %{i["tp_yuzde_saat"]}/saat")
          .AppendLine($"- Araç: pot {i["arac_pot_saat"]}/saat, beceri {i["arac_beceri_saat"]}/saat · kullanıcı tuşu {i["kullanici_tus_saat"]}/saat").AppendLine();
        sb.AppendLine("## Mod karşılaştırması (gozlem/oyun = oyunun oto avı, arac = MiSABoT, elle = siz)");
        foreach (var (m, v) in (Dictionary<string, object>)r["mod_karsilastirma"]) sb.AppendLine($"- {m}: {JsonSerializer.Serialize(v)}");
        sb.AppendLine().AppendLine("## Okuma sağlığı").AppendLine($"- Hedef paneli okuma %{Math.Round(okO * 100)} ({oc["hedef_ok"]}/{oc["hedef_ok"] + oc["hedef_yok"]}), TP okuma {oc["tp_ok"]}/{oc["tp_ok"] + oc["tp_yok"]}").AppendLine($"- {SaglikMetni()}").AppendLine();
        sb.AppendLine("## En verimli yaratıklar (TP%/dk)");
        foreach (var y in yar.Where(y => y["tpdk"] != null).OrderByDescending(y => Convert.ToDouble(y["tpdk"])).Take(8)) sb.AppendLine($"- {y["ad"]} (Sv{y["sv"]}): {y["tpdk"]} %/dk · ölüm {y["ttk"]} sn · alınan hasar %{y["al"]} · {y["ol"]} öldürme");
        sb.AppendLine().AppendLine("## Öğrenilen alışkanlıklar");
        foreach (var x in og["beceri"]) sb.AppendLine($"- beceri {x["tus"]}: bekleme ~{x.GetValueOrDefault("bekleme_oneri")} sn, sıra {x.GetValueOrDefault("sira_ort")}, {x["kullanim"]} kullanım");
        foreach (var x in og["pot"]) sb.AppendLine($"- pot {x["tus"]}: {x["tip"]} eşik %{x["esik_oneri"]}");
        foreach (var x in og["buff"]) sb.AppendLine($"- buff {x["tus"]}: ~{x["sure_oneri"]} sn");
        sb.AppendLine().AppendLine("Dosyalar: misabot_rapor.json, misabot.db (olay, anlik, karsilasma, yaratik, oturum, saatlik, gunluk), ornekler/, hatalar.txt");
        File.WriteAllText(OzetMd + ".tmp", sb.ToString()); Uyum.Tasi(OzetMd + ".tmp", OzetMd, true);
    }

    /// <summary>Rapor, özet, ayar (anahtarsız), günlük ve hataları masaüstüne zip olarak koyar.</summary>
    public string RaporPaketi()
    {
        RaporYaz(); Vt.Bosalt();
        var hedef = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"MiSABoT_rapor_{DateTime.Now:yyyyMMdd_HHmm}.zip");
        using var z = ZipFile.Open(hedef, ZipArchiveMode.Create);
        foreach (var f in new[] { RaporJson, OzetMd, Path.Combine(Ayarlar.Klasor, "gunluk.txt"), Path.Combine(Ayarlar.Klasor, "hatalar.txt"), Path.Combine(Ayarlar.Klasor, "c_gecmis.json") })
            if (File.Exists(f)) z.CreateEntryFromFile(f, Path.GetFileName(f));
        var orn = Path.Combine(Ayarlar.Klasor, "ornekler");
        if (Directory.Exists(orn)) foreach (var d in new DirectoryInfo(orn).GetDirectories("beceri_*")) foreach (var f in d.GetFiles().Where(f => !f.Name.StartsWith(".")))
            z.CreateEntryFromFile(f.FullName, "ornekler/" + d.Name + "/" + f.Name);
        var ayar = JsonSerializer.Deserialize<Ayar>(JsonSerializer.Serialize(Ayarlar.A, Ayarlar.J), Ayarlar.J); ayar.Gemini.Anahtar = ""; ayar.Uzak.Konu = ""; ayar.Teshis.Anahtar = "";
        using (var w = new StreamWriter(z.CreateEntry("ayarlar.json").Open())) w.Write(JsonSerializer.Serialize(ayar, Ayarlar.J));
        return hedef;
    }
}
