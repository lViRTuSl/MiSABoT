using System.Text.Json;
namespace MiSABoT;

/// <summary>Oyunun kendi yardımcısını (Y) yönetme ve C karakter panelinden kesin TP okuma.</summary>
public partial class Motor
{
    static readonly double[] OY_IKON = { 0.7464, 0.0481, 0.7724, 0.0944 };
    static readonly Dictionary<string, double[]> OY_BOLGE = new() { ["baslik"] = new[] { 0.2437, 0.0167, 0.3333, 0.0296 }, ["sure"] = new[] { 0.2437, 0.0481, 0.3125, 0.0648 }, ["tp"] = new[] { 0.2437, 0.0639, 0.3125, 0.0796 } };
    static readonly Dictionary<string, double[]> C_BOLGE = new() { ["tp"] = new[] { 0.1719, 0.6278, 0.2969, 0.6481 }, ["baslik"] = new[] { 0.1563, 0.1667, 0.2344, 0.1991 } };
    static readonly double[] C_GENIS = { 0.13, 0.45, 0.42, 0.85 };
    static readonly object PanelKilit = new();
    static string CDosya => Path.Combine(Ayarlar.Klasor, "c_gecmis.json");

    Goruntu KirpO(double[] k) => D.Rect == null ? null : Yakala(Dikdortgen.Oran(D.Rect.Value, k[0], k[1], k[2], k[3]));
    public static bool UygunAn() => !(D.Donus || D.AlanOgret > 0 || D.Kalibrasyonda || (D.Acik && D.Hedef && D.HedefHp < 99));
    string OyMod() => !a.OyunYard ? "kapali" : a.OyunYardMod == "acik" ? "acik" : "oto";

    /// <summary>Kutu yoksa null; simge dönüyor ama yazı okunamadıysa Yazi=false.</summary>
    Metin.OyunYKutu OyOku()
    {
        if (!Ocr.Hazir || D.Rect == null) return null;
        var ik = KirpO(OY_IKON); double sari = ik == null ? 0 : Okuma.SariOran(ik);
        var bas = Ocr.Metin(KirpO(OY_BOLGE["baslik"]), 2.5);
        if (!Metin.TrSade(bas).Contains("YARDIM")) return sari >= 0.26 ? new(false, null, null, null, "") : null;
        return Metin.OyunYAyristir(bas, Ocr.Metin(KirpO(OY_BOLGE["sure"]), 2.5), Ocr.Metin(KirpO(OY_BOLGE["tp"]), 2.5));
    }

    void OyunYDongu()
    {
        double Aralik() => a.OyunYardKontrolDk * 60; double IlkBekle() => Zaman.Simdi - Aralik() + 60;
        double sonKontrol = IlkBekle(), sonOk = 0, kapaliUyari = 0, sonYazi = 0, kapaliBak = 0, gecikme = 0; int sifir = 0; int? sonKalan = 1; (double t, int k)? gecerli = null;
        bool kopma = false, oncekiAcik = D.Acik; string oncekiMod = OyMod(); bool oncekiAyar = oncekiMod != "kapali"; string oncekiGiris = D.GirisEkrani;
        Metin.OyunYKutu BekleOku(int n, double ara) { Metin.OyunYKutu o = null; for (int i = 0; i < n; i++) { Zaman.Uyu(ara); o = OyOku(); if (o != null) return o; } return o; }
        Metin.OyunYKutu YBas(bool ac, out bool ok)
        {
            for (int i = 0; i < 2; i++) { Klavye.Bas(Klavye.DONUS, a.OyunYardTus); Zaman.Uyu(2); var o = BekleOku(2, 1); if ((o != null) == ac) { ok = true; return o; } }
            ok = false; return null;
        }
        while (D.Calis)
        {
            Zaman.Uyu(2);
            try
            {
                double t = Zaman.Simdi; var md = OyMod();
                bool baslangic = D.Acik && !oncekiAcik; oncekiAcik = D.Acik;
                bool baglandi = oncekiGiris != null && D.GirisEkrani == null; oncekiGiris = D.GirisEkrani;
                bool oyunIci = D.Rect != null && D.Oyunda && D.Hp > 0 && t - D.SayiZaman.GetValueOrDefault("hp") < 10 && D.GirisEkrani == null;
                if (md == "kapali")
                {
                    if (D.OyBekle) { D.OyBekle = false; Vt.Olay("oyun_yard", "ayar_kapandi"); }
                    oncekiAyar = false; oncekiMod = md;
                    if (D.Acik && oyunIci && t - kapaliBak >= 10)
                    {
                        kapaliBak = t; var o = OyOku();
                        if (o != null && o.Yazi)
                        {
                            Vt.Olay("oyun_yard", "kapali_modda_acikti"); YBas(false, out var ok);
                            if (ok) { Vt.Olay("oyun_yard", "devralindi"); Ses.Soyle("Oyun yardımcısını kapattım. Ben avlıyorum.", 700, 60); } else { Vt.Olay("oyun_yard", "kapatilamadi"); kapaliBak = t + 290; }
                        }
                    }
                    continue;
                }
                if (!oncekiAyar || md != oncekiMod) sonKontrol = 0;
                else if (baslangic || baglandi) { sonKontrol = IlkBekle(); if (baglandi && D.OyBekle) { D.OyBekle = false; Vt.Olay("oyun_yard", "baglanti_sonrasi_once_saldir"); } }
                oncekiAyar = true; oncekiMod = md;
                if (D.GirisEkrani != null && D.OyBekle) kopma = true;
                if (!oyunIci) continue;
                var oy = OyOku();
                if (oy != null && oy.Yazi) sonYazi = t;
                if (oy != null && !oy.Yazi && !(D.OyBekle && t - sonYazi < 90)) oy = null;
                D.Oy = oy;
                if (oy != null)
                {
                    sonOk = t;
                    if (oy.Kalan == 0) sifir++; else if (oy.Kalan > 0) { sifir = 0; gecerli = (t, oy.Kalan.Value); }
                    double beklenen = gecerli is (double gt, int gk) ? gk - (t - gt) : 0;
                    if (sifir >= 3 && beklenen > 600) { sifir = 0; Vt.Olay("oyun_yard", "supheli_sifir " + oy.Satir); }
                    if (sifir >= 3 && (!D.Acik || OyMod() == "acik"))
                    {
                        if (t - kapaliUyari > 600) { kapaliUyari = t; Vt.Olay("oyun_yard", "sure_bitti_bot_kapali"); Ses.Soyle("Oyun yardımcısının süresi bitti. Yalnızca TP ile devam ediyor.", 700, 600); }
                        sifir = 3; continue;
                    }
                    if (sifir >= 3)
                    {
                        Vt.Olay("oyun_yard", "sure_bitti"); Ses.Soyle("Oyun yardımcısının süresi bitti. Devralıyorum.", 700, 60);
                        YBas(false, out var ok);
                        if (ok)
                        {
                            D.OyBekle = false; sifir = 0; sonKontrol = Zaman.Simdi; Vt.Olay("oyun_yard", "devralindi");
                            if (a.Alan.Aktif && a.Alan.Dugme != null && haritaRef != null && D.Acik && !D.Donus) new Thread(() => Donus("devral")) { IsBackground = true }.Start();
                        }
                        else { Vt.Olay("oyun_yard", "kapatilamadi"); Ses.Soyle("Oyun yardımcısını kapatamadım.", 500, 120); sifir = 0; }
                        continue;
                    }
                    if (oy.Kalan > 0) sonKalan = oy.Kalan;
                    if (!D.OyBekle) { D.OyBekle = true; Vt.Olay("oyun_yard", $"izleniyor {oy.Kalan}"); }
                    kopma = false; sonKontrol = Zaman.Simdi; continue;
                }
                if (D.OyBekle && !D.Acik && t - sonOk > 20) { D.OyBekle = false; Vt.Olay("oyun_yard", "kapandi_bot_kapali"); continue; }
                if (D.OyBekle && t - sonOk > 20 && (t - D.FareSon > 20 || t - sonOk > 60))
                {
                    if (kopma) Zaman.Uyu(8);
                    Vt.Olay("oyun_yard", kopma ? "kopma_sonrasi_baslat" : "elle_kapandi_yeniden_ac"); if (D.Acik) Ses.Soyle("Oyun yardımcısı kapandı. Yeniden açıyorum.", 700, 60);
                    bool ok = false; if (sonKalan > 0 || OyMod() == "acik") YBas(true, out ok);
                    if (ok) sonOk = Zaman.Simdi; else { D.OyBekle = false; Vt.Olay("oyun_yard", "baslatilamadi"); Ses.Soyle("Oyun yardımcısını başlatamadım.", 500, 120); }
                    kopma = false; continue;
                }
                if (md == "acik" && D.Acik && !D.OyBekle && sonKontrol > 0 && t - sonKontrol >= 60 && t - sonKontrol < Aralik() - 60) sonKontrol = t - Aralik();
                if (!D.Acik || t - sonKontrol < Aralik()) { gecikme = 0; continue; }
                if (gecikme == 0) gecikme = t;
                bool mesgul = D.Donus || D.AlanOgret > 0 || D.Kalibrasyonda;
                if (mesgul || !(UygunAn() || t - gecikme >= 60)) continue;
                if (!Monitor.TryEnter(PanelKilit, 10000)) continue;
                Metin.OyunYKutu o2; bool acildi;
                sonKontrol = t; Vt.Olay("oyun_yard", $"sure_kontrol {(int)(t - gecikme)}"); gecikme = 0; D.OyKontrol = true;
                try
                {
                    o2 = YBas(true, out acildi);
                    if (acildi) for (int i = 0; i < 4 && o2 != null && o2.Kalan == null; i++) { Zaman.Uyu(1.2); o2 = OyOku(); }
                }
                finally { D.OyKontrol = false; Monitor.Exit(PanelKilit); }
                if (!acildi || o2 == null) { Vt.Olay("oyun_yard", "kutu_gorunmedi"); continue; }
                Vt.Olay("oyun_yard", "kontrol_satiri " + o2.Satir);
                if (o2.Kalan > 0 || !D.Acik || md == "acik") { D.OyBekle = true; sonOk = Zaman.Simdi; Vt.Olay("oyun_yard", $"sure_var {o2.Kalan}"); Ses.Soyle("Oyun yardımcısında süre var. Onu kullanıyorum.", 700, 60); }
                else { YBas(false, out _); Vt.Olay("oyun_yard", "sure_yok"); }
            }
            catch (Exception e) { Hata("oyun_yard", e); Zaman.Uyu(5); }
        }
    }

    // ---------- C paneli: kesin TP ----------
    static void CKaydet() { try { File.WriteAllText(CDosya, JsonSerializer.Serialize(D.CGecmis.Select(x => new[] { x.t, x.a, x.b }))); } catch { } }
    static void CYukle()
    {
        try
        {
            var g = JsonSerializer.Deserialize<double[][]>(File.ReadAllText(CDosya)).Select(x => (x[0], (long)x[1], (long)x[2])).ToList();
            if (g.Count > 0 && Zaman.Unix - g[^1].Item1 < 3600) { D.CGecmis = g; D.TpC = (g[^1].Item2, g[^1].Item3); }
        }
        catch { }
    }
    double cTeshis;
    (long a, long b)? COku()
    {
        for (int i = 0; i < 25; i++)
        {
            Zaman.Uyu(0.12); var g = Metin.CCift(Ocr.Metin(KirpO(C_BOLGE["tp"]), 2));
            if (g == null && i % 3 == 2) g = Metin.CCift(Ocr.Metin(KirpO(C_GENIS), 1.5));
            if (g != null) return g;
        }
        if (Zaman.Simdi - cTeshis > 1800)
        {
            cTeshis = Zaman.Simdi;
            try { File.WriteAllBytes(Path.Combine(Ayarlar.Klasor, "teshis_c_dar.png"), Png.Kodla(KirpO(C_BOLGE["tp"]))); File.WriteAllBytes(Path.Combine(Ayarlar.Klasor, "teshis_c_genis.png"), Png.Kodla(KirpO(C_GENIS))); Vt.Olay("tp_c", "teshis_kaydedildi"); }
            catch (Exception e) { Hata("c_teshis", e); }
        }
        return null;
    }

    void CDongu()
    {
        CYukle(); double sonC = 0, fareT = Zaman.Simdi; (int x, int y)? fare = null; bool oncekiAcik = D.Acik;
        while (D.Calis)
        {
            Zaman.Uyu(0.5);
            try
            {
                double t = Zaman.Simdi; var ca = a.COkuma; double aralik = ca.AralikDk * 60;
                if (D.Acik && !oncekiAcik) sonC = Math.Max(sonC, t - aralik + 60); oncekiAcik = D.Acik;
                var xy = P.I.Fare();
                if (fare == null || Math.Abs(xy.x - fare.Value.x) + Math.Abs(xy.y - fare.Value.y) > 6) { fare = xy; if (t - D.SonAracFare > 3) { fareT = t; D.FareSon = t; } }
                if (!ca.Aktif || t - sonC < aralik || t - fareT < ca.BosSn) continue;
                if (D.Rect == null || !D.Oyunda || D.Hp <= 0 || t - D.SayiZaman.GetValueOrDefault("hp") >= 10 || D.GirisEkrani != null || D.Sohbet || D.Donus || !Ocr.Hazir) continue;
                var r = D.Rect.Value;
                if (xy.x >= r.X + 0.10 * r.W && xy.x <= r.X + 0.45 * r.W && xy.y >= r.Y + 0.10 * r.H && xy.y <= r.Y + 0.90 * r.H)
                { D.SonAracFare = Zaman.Simdi; P.I.ImlecKoy((int)(r.X + 0.62 * r.W), (int)(r.Y + 0.5 * r.H)); Zaman.Uyu(0.3); Vt.Olay("tp_c", "imlec_kenara"); fare = null; }
                if (!Monitor.TryEnter(PanelKilit)) continue;
                sonC = t; (long a, long b)? ok = null; D.OyKontrol = true;
                try
                {
                    Klavye.Bas(Klavye.DONUS, ca.Tus); ok = COku(); Klavye.Bas(Klavye.DONUS, ca.Tus); Zaman.Uyu(0.8);
                    for (int i = 0; i < 2; i++) { if (!Metin.TrSade(Ocr.Metin(KirpO(C_BOLGE["baslik"]), 1.5)).Contains("KARAKTER")) break; P.TusBir(ca.Tus); Zaman.Uyu(0.8); Vt.Olay("tp_c", "panel_acik_kaldi"); }
                }
                finally { D.OyKontrol = false; D.CSon = Zaman.Simdi; Monitor.Exit(PanelKilit); }
                if (ok == null) { Vt.Olay("tp_c", "okunamadi"); continue; }
                var (av, bv) = ok.Value; double u = Zaman.Unix; var g = D.CGecmis;
                if (g.Count > 0 && bv == g[^1].b && (av - g[^1].a) * 100.0 / bv / Math.Max((u - g[^1].t) / 3600, 1e-3) > 30) { Vt.Olay("tp_c", $"supheli {av}/{bv}"); continue; }
                if (g.Count > 0 && ((bv == g[^1].b && av < g[^1].a) || (bv != g[^1].b && g[^1].a < 0.9 * g[^1].b)))
                {
                    if (!(D.CAday is var (ct, ca2, cb) && cb == bv && ca2 <= av && u - ct < 1800)) { D.CAday = (u, av, bv); sonC = t - aralik + 60; Vt.Olay("tp_c", $"supheli_bekle {av}/{bv}"); continue; }
                }
                D.CAday = null;
                if (g.Count > 0 && (bv != g[^1].b || av < g[^1].a)) g = new();
                g.Add((u, av, bv)); D.CGecmis = g.TakeLast(30).ToList(); D.TpC = (av, bv);
                D.CGecmisTum.Add((u, av, bv)); if (D.CGecmisTum.Count > 500) D.CGecmisTum.RemoveAt(0);
                CKaydet(); Vt.Olay("tp_c", $"{av}/{bv}");
            }
            catch (Exception e) { Hata("c_tp", e); Zaman.Uyu(5); }
        }
    }

    /// <summary>"TP %2,489 · 5 dk %0,214/sa · Seviyeye ~12 sa 5 dk".</summary>
    public static string TpKesinMetin()
    {
        if (D.TpC is not var (av, bv) || bv <= 0) return null; double yuz = 100.0 * av / bv; var g = D.CGecmis;
        double? Hiz(double enAz, double enCok)
        {
            if (g.Count == 0) return null; var son = g[^1]; var l = g.Where(x => son.t - x.t >= enAz && son.t - x.t <= enCok && x.b == son.b).ToList();
            if (l.Count == 0 || son.a <= l[^1].a) return null; return (son.a - l[^1].a) / (son.t - l[^1].t);
        }
        double? h5 = Hiz(240, 900), h30 = Hiz(1200, 2700);
        if (h5 != null || h30 != null) D.TpHizSon = (Zaman.Unix, h5, h30, bv);
        else if (D.TpHizSon is var (ht, a5, a30, hb) && hb == bv && Zaman.Unix - ht < 3600) { h5 = a5; h30 = a30; }
        string F(double v, int d = 0) => Metin.SayiTr(v, d);
        if (h5 == null && h30 == null) return $"TP %{F(yuz, 3)} ({F(av)} / {F(bv)}) · hız için 2. okuma bekleniyor";
        double hz = (h5 ?? h30).Value, kal = (bv - av) / hz; string Ps(double? x) => x is double v ? $"%{F(100 * v * 3600 / bv, 3)}/sa" : "—";
        return $"TP %{F(yuz, 3)} · 5 dk {Ps(h5)} · 30 dk {Ps(h30)}\nSeviyeye ~{(int)(kal / 3600)} sa {(int)(kal % 3600 / 60)} dk ({(h5 != null ? "5" : "30")} dk hızıyla)";
    }
}
