namespace MiSABoT;

/// <summary>OCR döngüsü (hedef satırı, TP küresi, oyuncu sayıları), örnek toplama, otomatik/elle bar kalibrasyonu, karşılaşma takibi.</summary>
public partial class Motor
{
    void OcrDongu()
    {
        if (!Ocr.Yukle()) { Gunluk.Yaz("Yazı okuma modeli yok, indiriliyor..."); if (!Ocr.Indir()) { Gunluk.Yaz("OCR: " + Ocr.Durum); } }
        D.OcrMotor = "PP-OCR " + Ocr.Durum;
        double zH = 0, zT = 0, zO = 0, zOrnek = 0, zEkran = 0;
        while (D.Calis)
        {
            Zaman.Uyu(0.03); var t = Zaman.Simdi; var c = a.Ocr;
            if (D.Rect == null || D.Kalibrasyonda || !D.EkranAcik || !Ocr.Hazir) continue;
            try
            {
                if (t - zH >= c.HedefAralik)
                {
                    zH = t; bool bul = HedefOku();
                    D.OcrSay.AddOrUpdate(bul ? "hedef_ok" : "hedef_yok", 1, (_, v) => v + 1); TakipAdim(Zaman.Simdi);
                }
                if (t - zT >= c.TpAralik) { zT = t; TpOku(t); }
                if (t - zO >= c.OyuncuAralik) { zO = t; if (a.Kalibrasyon.Hp != null && a.Kalibrasyon.Mp != null) OyuncuOku(); }
                string sebep = D.Teshis ? "teshis" : D.OrnekSebep != null && t - zOrnek >= 15 ? D.OrnekSebep : t - zOrnek >= 120 ? "periyodik" : null;
                if (sebep != null)
                {
                    zOrnek = t; D.OrnekSebep = null; bool tam = sebep == "teshis" || t - zEkran >= 600;
                    OrnekKaydet(sebep, tam); if (tam && sebep != "teshis") zEkran = t;
                    if (D.Teshis) { D.Teshis = false; Gunluk.Yaz("Teşhis kaydedildi → ornekler/"); }
                }
            }
            catch (Exception e) { Hata("ocr", e); D.Mesaj = ("OCR: " + e.Message)[..Math.Min(40, 5 + e.Message.Length)]; }
        }
    }

    bool HedefOku()
    {
        var b = Bolge("hedef"); if (b == null) return false; var bb = b.Value;
        Goruntu img; string m;
        if (D.HedefBar is { } hb && D.Hedef)
        {
            int x1 = Math.Max(0, hb.x - 40), x2 = Math.Min(bb.W, hb.x + hb.tam + 60), y1 = Math.Max(0, hb.y - 24);
            if (hb.y - 2 <= y1 + 6) return false;
            img = Yakala(bb.X + x1, bb.Y + y1, x2 - x1, hb.y - 2 - y1); m = Ocr.SatirOku(img).metin;
        }
        else { img = Yakala(bb); m = Ocr.Metin(img, 1.5); }
        D.SonHedefMetin = m.Length > 60 ? m[..60] : m;
        var x = Metin.SvAd(m);
        if (x == null)
        {
            if (m.Length > 4) Vt.Yaz("INSERT INTO ocr_test(t,alan,metin,guven) VALUES($0,'hedef_okunamayan',$1,0)", Zaman.Simdi, m);
            return false;
        }
        var t = Zaman.Simdi; var sv = Metin.SeviyeBul(m) ?? x.Value.sv;
        var ms = Metin.MesafeAdaylari(m);
        if (ms.Count > 0) { Karar.MesafeKabul(ms, t); D.HedefArkada = m.ToLowerInvariant().Contains("arka"); }
        if (D.HedefBar == null)
        {
            var oran = Ocr.Oku(img, 1.5).Select(s => Metin.OranBul(s.Metin)).FirstOrDefault(o => o != null);
            bool yeni = !D.Hedef || x.Value.ad != D.HedefAd;
            if (oran != null) { D.HedefHpSayi = oran; D.HedefHp = 100.0 * oran.Value.a / oran.Value.b; }
            else if (yeni) { D.HedefHpSayi = null; D.HedefHp = 100; }
        }
        var ad = Karar.AdEsle(Metin.AdDuzelt(x.Value.ad));
        D.Portal = Metin.PortalMi(m) || Metin.PortalMi(ad);
        var say = D.SvSayac.GetOrAdd(ad, _ => new());
        if (sv != null) say.AddOrUpdate(sv.Value, 1, (_, v) => v + 1);
        D.HedefAd = ad; D.HedefSv = say.IsEmpty ? sv : say.OrderByDescending(kv => kv.Value).First().Key;
        D.HedefTur = D.TurOnbellek.GetValueOrDefault(ad, "normal"); D.HedefOcrT = t; D.Hedef = true;
        return true;
    }

    void TpOku(double t)
    {
        var b = Bolge("tp"); if (b == null) return; var img = Yakala(b);
        var alt = img.Kirp(0, (int)(img.Y * 0.4), img.G, img.Y - (int)(img.Y * 0.4));
        double? v = Metin.YuzdeBul(Ocr.Metin(alt, 2)) ?? Metin.YuzdeBul(Ocr.Metin(img, 2));
        if (v == null) { D.OcrSay.AddOrUpdate("tp_yok", 1, (_, x) => x + 1); return; }
        D.OcrSay.AddOrUpdate("tp_ok", 1, (_, x) => x + 1); double kaz0 = D.TpKazanc;
        if (D.TpOnceki is { } onc)
        {
            double p0 = onc.p;
            if (p0 >= 85 && v <= 15)
            {
                D.TpDusus++;
                if (D.TpDusus < 3 || (int)v == (int)p0 / 10) return;
                D.TpKazanc += (100 - p0) + v.Value; D.TpTepe = v.Value;
                if (D.SeviyeElle > 0) { D.SeviyeElle++; D.SeviyeArtti = true; }
                Karar.SeviyeAtladi($"TP %{p0:0} → %{v:0}", D.SeviyeElle > 0 ? D.SeviyeElle : D.Seviye + 1);
            }
            else if (v - p0 >= 0 && v - p0 < 20 && v > D.TpTepe) { D.TpKazanc += v.Value - Math.Max(p0, D.TpTepe); D.TpTepe = v.Value; }
        }
        D.TpOnceki = (D.Seviye, v.Value); D.TpDusus = 0; D.Tp = v.Value; D.TpGecmis.Ekle((t, D.Seviye, v.Value));
        if (D.TpKazanc > kaz0) Vt.Sayac("tp", D.TpKazanc - kaz0);
    }

    readonly Dictionary<string, double?> sonHam = new() { ["hp"] = null, ["mp"] = null };
    readonly Dictionary<string, Kuyruk<double>> tamOlcum = new() { ["hp"] = new(6), ["mp"] = new(6) };
    void OyuncuOku()
    {
        var k = a.Kalibrasyon; int pg = D.Rect?.W ?? 1920;
        if (KalibSaglik(k, pg)) { Ayarlar.Kaydet(); Vt.Olay("durum", "bar_genislik_duzeltildi"); Gunluk.Yaz("Bar genişliği düzeltildi"); }
        int gen = Math.Min((int)(0.25 * pg), Math.Max(Math.Max(k.Hp.Sag - k.Hp.Sol, k.Mp.Sag - k.Mp.Sol), (int)(0.12 * pg)));
        int hx1 = k.Hp.Sol, hy = k.Hp.Y, hx2 = hx1 + gen;
        var svm = Ocr.SatirOku(Yakala(hx1 - 80, hy - 31, hx2 + 40 - (hx1 - 80), 22)).metin;
        var sv = Metin.SeviyeBul(svm); if (sv is >= 1 and <= 99) Karar.SeviyeKabul(sv.Value);
        foreach (var (tur, bk) in new[] { ("hp", k.Hp), ("mp", k.Mp) })
        {
            var img = Yakala(bk.Sol, bk.Y - 8, gen + 30, 16);
            var r = Metin.OranBul(Ocr.SatirOku(Okuma.YaziKirp(img)).metin);
            if (r is { } o && Makul(tur, o, bk) && Karar.SayiKabul(tur, o.a, o.b, Zaman.Simdi)) TamOlc(tur, img.Kirp(0, 7, img.G, 3), 100.0 * o.a / o.b, bk);
        }
    }
    bool Makul(string tur, (long a, long b) r, BarKalib bk)
    {
        double y = 100.0 * r.a / r.b;
        if (bk.Dogrulandi)
        {
            double renk = tur == "hp" ? D.HpRenk : D.MpRenk;
            if (renk > 0 && Math.Abs(y - renk) > 20) { D.RedSay++; D.OrnekSebep ??= $"red_{tur}_renk"; return false; }
            return true;
        }
        var on = sonHam[tur]; sonHam[tur] = y; return on != null && Math.Abs(on.Value - y) <= 8;
    }
    void TamOlc(string tur, Goruntu satir, double yuzde, BarKalib bk)
    {
        if (yuzde < 30) return; int dolu = Okuma.DoluUzunluk(satir, bk.Renk);
        if (dolu >= 20) tamOlcum[tur].Ekle(dolu * 100.0 / yuzde);
    }
    /// <summary>HP ve MP barı bu arayüzde aynı uzunlukta ve pencerenin ≤%25'i; aşırı uzun ölçülen bar kısa olana eşitlenir.</summary>
    public static bool KalibSaglik(Kalibrasyon k, int genPencere)
    {
        if (k?.Hp == null || k.Mp == null || genPencere <= 0) return false;
        double sinir = 0.25 * genPencere; var g = new Dictionary<string, int> { ["hp"] = k.Hp.Sag - k.Hp.Sol, ["mp"] = k.Mp.Sag - k.Mp.Sol };
        var iyi = g.Where(x => x.Value >= 20 && x.Value <= sinir).Select(x => x.Key).ToList(); var kotu = g.Keys.Except(iyi).ToList();
        if (kotu.Count == 0 && g.Values.Max() <= 1.3 * g.Values.Min()) return false;
        int refg;
        if (iyi.Count == 1) refg = g[iyi[0]];
        else if (iyi.Count == 2) { refg = g.Values.Min(); kotu = new() { g.OrderByDescending(x => x.Value).First().Key }; }
        else return false;
        foreach (var t in kotu) { var b = t == "hp" ? k.Hp : k.Mp; b.Sag = b.Sol + refg; b.Dogrulandi = false; }
        return true;
    }

    // ---- otomatik kalibrasyon ----
    readonly List<Dictionary<string, List<Okuma.Bar>>> gecmis = new();
    public void OtoSifirla() { a.Kalibrasyon.Hp = null; a.Kalibrasyon.Mp = null; lock (gecmis) gecmis.Clear(); Gunluk.Yaz("Barlar aranıyor..."); }
    static bool AyniBar(Okuma.Bar a, Okuma.Bar b) => Math.Abs(a.X - b.X) <= 6 && Math.Abs(a.Y - b.Y) <= 4;
    static BarKalib BarKalibYap(Okuma.Bar b) => new() { Sol = b.X, Sag = b.X + b.W, Y = b.Y, Renk = b.Renk };
    void OtoKalibDongu()
    {
        while (D.Calis)
        {
            var k = a.Kalibrasyon; bool bulundu = k.Hp != null && k.Mp != null;
            Zaman.Uyu(bulundu ? 1.0 : 0.7);
            try
            {
                if (bulundu) { OtoDogrula(); if (!(k.Hp.Dogrulandi && k.Mp.Dogrulandi) && D.Rect != null) GenislikBuyut(k); continue; }
                if (D.Kalibrasyonda || !a.OtoKalibrasyon || D.Rect == null || !D.EkranAcik) continue;
                var b = Bolge("oyuncu_ara").Value; var c = Okuma.BarAdaylari(Yakala(b), b.X, b.Y);
                lock (gecmis) { gecmis.Add(c); if (gecmis.Count > 12) gecmis.RemoveAt(0); }
                OtoUygula();
            }
            catch (Exception e) { Hata("oto_kalib", e); }
        }
    }
    void OtoUygula()
    {
        List<Dictionary<string, List<Okuma.Bar>>> g; lock (gecmis) g = gecmis.ToList();
        if (g.Count < 8) { D.Mesaj = $"Barlar ölçülüyor ({g.Count}/8)"; return; }
        var son = g[^1]; var k = a.Kalibrasyon; bool deg = false;
        List<Okuma.Bar> Kalici(string tur) => son[tur].Select(b => (b, e: g.SelectMany(f => f[tur]).Where(x => AyniBar(b, x)).ToList()))
            .Where(x => x.e.Count >= 6).Select(x => x.b with { W = x.e.Max(y => y.W) }).ToList();
        if (k.Mp == null) { var m = Kalici("mavi"); if (m.Count > 0) { k.Mp = BarKalibYap(m.OrderByDescending(x => x.W).First()); deg = true; } }
        if (k.Hp == null && k.Mp != null)
        {
            var r = Kalici("kirmizi");
            if (r.Count > 0)
            {
                var aday = r.Where(x => x.Y < k.Mp.Y && Math.Abs(x.X - k.Mp.Sol) < 30).ToList(); if (aday.Count == 0) aday = r;
                k.Hp = BarKalibYap(aday.OrderBy(x => Math.Abs(x.X - k.Mp.Sol) + Math.Abs(x.Y - k.Mp.Y)).First()); deg = true;
            }
        }
        if (deg) { Ayarlar.Kaydet(); Gunluk.Yaz(k.Hp != null && k.Mp != null ? "Barlar bulundu, sayılarla doğrulanıyor" : "Barlar aranıyor..."); }
    }
    void GenislikBuyut(Kalibrasyon k)
    {
        bool deg = false; var b = Bolge("oyuncu_ara").Value; var c = Okuma.BarAdaylari(Yakala(b), b.X, b.Y);
        foreach (var (bk, renk) in new[] { (k.Hp, "kirmizi"), (k.Mp, "mavi") })
        {
            if (bk.Dogrulandi) continue; var refb = new Okuma.Bar(bk.Sol, bk.Y, 0, 0, null);
            foreach (var x in c[renk]) if (AyniBar(x, refb) && x.X + x.W > bk.Sag + 2 && x.W < 0.2 * D.Rect.Value.W) { bk.Sag = x.X + x.W; deg = true; }
        }
        int gh = k.Hp.Sag - k.Hp.Sol, gm = k.Mp.Sag - k.Mp.Sol;
        if (Math.Abs(k.Hp.Sol - k.Mp.Sol) <= 6 && Math.Abs(gh - gm) > 4)
        {
            int gg = Math.Max(gh, gm);
            foreach (var bk in new[] { k.Hp, k.Mp }) if (!bk.Dogrulandi && bk.Sag - bk.Sol < gg) { bk.Sag = bk.Sol + gg; deg = true; }
        }
        if (deg) Ayarlar.Kaydet();
    }
    void OtoDogrula()
    {
        var k = a.Kalibrasyon; bool deg = false;
        foreach (var tur in new[] { "hp", "mp" })
        {
            var bk = tur == "hp" ? k.Hp : k.Mp; var dg = tur == "hp" ? k.Mp : k.Hp; var olc = tamOlcum[tur].Liste();
            if (olc.Count < 6) continue;
            var s = olc.OrderBy(x => x).ToList(); double med = (s[2] + s[3]) / 2;
            if (D.Rect != null && (med > 0.25 * D.Rect.Value.W || (dg.Dogrulandi && Math.Abs(med - (dg.Sag - dg.Sol)) > 0.3 * (dg.Sag - dg.Sol))))
            { Vt.Olay("durum", $"bar_olcum_red {tur} {(int)med}"); tamOlcum[tur].Temizle(); continue; }
            double ort = olc.Average(), sd = Math.Sqrt(olc.Sum(x => (x - ort) * (x - ort)) / olc.Count);
            if (sd < Math.Max(3, 0.03 * med))
            {
                int tam = (int)Math.Round(med);
                if (Math.Abs(bk.Sol + tam - bk.Sag) >= 2 || !bk.Dogrulandi) { bk.Sag = bk.Sol + tam; bk.Dogrulandi = true; deg = true; }
                tamOlcum[tur].Temizle();
            }
        }
        if (deg) { Ayarlar.Kaydet(); Gunluk.Yaz("Bar genişliği sayılarla doğrulandı"); }
    }

    // ---- elle kalibrasyon (F9 ile nokta nokta) ----
    public void ElleKalibrasyonBaslat() { if (!D.Kalibrasyonda) new Thread(ElleKalibrasyon) { IsBackground = true }.Start(); }
    void ElleKalibrasyon()
    {
        D.Kalibrasyonda = true; bool eski = D.Acik; D.Acik = false; var k = new Kalibrasyon { Alanlar = new(), Slot = a.Kalibrasyon.Slot, PencereBoyut = a.Kalibrasyon.PencereBoyut };
        (int x, int y) Bekle(string m)
        {
            D.Mesaj = m + " → F9"; Gunluk.Yaz("Kalibrasyon: " + m + " üzerine fareyi getirip F9");
            while (P.I.TusBasili(0x78)) Zaman.Uyu(0.02);
            while (!P.I.TusBasili(0x78)) { Zaman.Uyu(0.02); if (!D.Calis) throw new OperationCanceledException(); }
            return P.I.Fare();
        }
        int[] Renk((int x, int y) p) { var g = Yakala(p.x + 3, p.y, 8, 8); var (b, gg, r) = g.Px(0, 0); return new[] { (int)b, (int)gg, (int)r }; }
        try
        {
            foreach (var bar in new[] { "hp", "mp" })
            {
                var sol = Bekle($"{bar.ToUpper()} barı sol ucu (dolu)"); var sag = Bekle($"{bar.ToUpper()} barı sağ ucu");
                var bk = new BarKalib { Sol = sol.x, Sag = sag.x, Y = sol.y, Renk = Renk(sol), Dogrulandi = true };
                if (bar == "hp") k.Hp = bk; else k.Mp = bk;
            }
            foreach (var (ad, ac) in new[] { ("hedef", "HEDEF paneli"), ("tp", "TP küresi") })
            {
                var u = Bekle($"{ac} sol üst"); var al = Bekle($"{ac} sağ alt");
                int x1 = Math.Min(u.x, al.x), x2 = Math.Max(u.x, al.x), y1 = Math.Min(u.y, al.y), y2 = Math.Max(u.y, al.y);
                if (x2 - x1 >= 20 && y2 - y1 >= 8) k.Alanlar[ad] = new double[] { x1, y1, x2, y2 };
            }
            a.Kalibrasyon = k; Ayarlar.Kaydet(); Gunluk.Yaz("Kalibrasyon kaydedildi");
        }
        catch (OperationCanceledException) { }
        finally { while (P.I.TusBasili(0x78)) Zaman.Uyu(0.02); D.Kalibrasyonda = false; D.Acik = eski; }
    }

    // ---- karşılaşma takibi ----
    record Karsi(string Ad, double T0, double Hp0) { public double Hp1, T1, Oy0, OyMin; public double? Tp0; }
    Karsi kar; double kayip; string sonAd = ""; long sonMhp; readonly List<(double t, double? tp0, double bas)> bekleyen = new();
    static double? TpToplam() => D.Seviye is int s && D.Tp is double p ? s * 100 + p : null;
    void TakipAdim(double t)
    {
        if (D.Hedef && !string.IsNullOrEmpty(D.HedefAd) && D.HedefAd != sonAd) { sonAd = D.HedefAd; Vt.Yaratik(D.HedefAd, null, D.HedefSv, null); }
        if (D.Hedef && D.HedefHpSayi is { } hs && hs.b != sonMhp) { sonMhp = hs.b; Vt.Yaratik(D.HedefAd, null, null, (int)hs.b); }
        if (D.Hedef)
        {
            if (kar != null && (kar.Ad != D.HedefAd || D.HedefHp > kar.Hp1 + 20)) KarKapat(t, D.HedefHp > kar.Hp1 + 20 && kar.Ad == D.HedefAd);
            if (kar == null) { Vt.Olay("hedef_bas", D.HedefAd); kar = new Karsi(D.HedefAd, t, D.HedefHp) { Hp1 = D.HedefHp, T1 = t, Oy0 = D.Hp, OyMin = D.Hp, Tp0 = TpToplam() }; }
            kar.Hp1 = D.HedefHp; kar.T1 = t; if (D.Hp > 0) kar.OyMin = Math.Min(kar.OyMin, D.Hp); kayip = 0;
            if (kar.Hp1 < kar.Hp0 - 0.5) D.SonHasarT = t;
        }
        else if (kar != null) { if (kayip == 0) kayip = t; if (t - kayip > 0.6) KarKapat(t, true); }
        foreach (var b in bekleyen.ToList())
            if (t - b.t >= 3)
            {
                var tt = TpToplam();
                if (tt != null && b.tp0 != null && tt - b.tp0 >= 0 && tt - b.tp0 < 100) Vt.Yaz("UPDATE karsilasma SET tp=$0 WHERE bas=$1", Math.Round(tt.Value - b.tp0.Value, 3), b.bas);
                bekleyen.Remove(b);
            }
    }
    void KarKapat(double t, bool kayboldu)
    {
        var k = kar; kar = null; double sure = k.T1 - k.T0;
        if (string.IsNullOrEmpty(k.Ad) || sure < 0.5) return;
        double dustu = k.Hp0 - k.Hp1; bool oldu = k.Hp1 <= 6 || (kayboldu && k.Hp1 <= 40 && dustu >= 10);
        Vt.Yaz("INSERT INTO karsilasma(ad,bas,sure,hedef_hp0,hedef_hp1,oldu,hiz,alinan,oy_sv) VALUES($0,$1,$2,$3,$4,$5,$6,$7,$8)",
            k.Ad, k.T0, Math.Round(sure, 2), Math.Round(k.Hp0, 1), Math.Round(k.Hp1, 1), oldu ? 1 : 0, Math.Round(dustu / sure, 2), Math.Round(Math.Max(0, k.Oy0 - k.OyMin), 1), D.Seviye);
        if (oldu) { bekleyen.Add((t, k.Tp0, k.T0)); D.Oldurme++; D.SonOldurmeT = Zaman.Simdi; Vt.Olay("oldurme", k.Ad); }
    }

    /// <summary>Örnek toplama: bölge görüntüleri + okunan/kabul edilen değerler → ornekler/ (~150 MB tutulur). Rapor paketine girer.</summary>
    void OrnekKaydet(string sebep, bool tamEkran)
    {
        if (!D.Oyunda) return;
        var kl = Path.Combine(Ayarlar.Klasor, "ornekler"); Directory.CreateDirectory(kl); var damga = $"{DateTime.Now:yyyyMMdd_HHmmss}_{sebep}";
        var kabul = new { D.Seviye, D.HpSayi, D.MpSayi, Hp = Math.Round(D.Hp, 1), Mp = Math.Round(D.Mp, 1), D.Tp, D.Hedef, D.HedefAd, D.HedefSv, D.HedefMesafe, HedefHp = Math.Round(D.HedefHp, 1), D.Portal, D.HpKaynak, D.SonHedefMetin };
        foreach (var ad in new[] { "hedef", "tp", "oyuncu" })
        {
            var b = Bolge(ad); if (b == null) continue; var img = Yakala(b);
            File.WriteAllBytes(Path.Combine(kl, $"{damga}_{ad}.png"), Png.Kodla(img));
            var ocr = Ocr.Oku(img, ad == "oyuncu" ? 2 : 1.5).Select(s => new { s.Metin, s.Guven, s.Y });
            File.WriteAllText(Path.Combine(kl, $"{damga}_{ad}.json"), System.Text.Json.JsonSerializer.Serialize(new { zaman = Zaman.Simdi, sebep, bolge = b, kabul, ocr, motor = D.OcrMotor }, Ayarlar.J));
        }
        if (tamEkran && D.Rect != null) File.WriteAllBytes(Path.Combine(kl, $"{damga}_ekran.png"), Png.Kodla(Yakala(D.Rect).Olcekle(0.5)));
        long top = 0;
        foreach (var f in new DirectoryInfo(kl).GetFiles().OrderByDescending(f => f.Name)) { top += f.Length; if (top > 150L << 20) try { f.Delete(); } catch { } }
    }
}
