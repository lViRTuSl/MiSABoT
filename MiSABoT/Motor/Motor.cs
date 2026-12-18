namespace MiSABoT;

/// <summary>Botun beyni: iş parçacıkları (algı 20 Hz, OCR, pot, beceri, sürekli, otohedef, alan, köy, gözlem, iksir, oyun yardımcısı, C, bağlantı, rapor, uzak).
/// Parçalar Motor.*.cs dosyalarında. Ekran/tuş yalnız P.I üzerinden.</summary>
public partial class Motor
{
    public static Motor M;
    Ayar a => Ayarlar.A;
    public static readonly Dictionary<string, double[]> BOLGE = new()
    {
        ["hedef"] = new[] { 0.30, 0, 0.70, 0.075 }, ["oyuncu"] = new[] { 0, 0, 0.17, 0.08 },
        ["tp"] = new[] { 0.488, 0.895, 0.533, 0.945 }, ["harita"] = new[] { 0.805, 0.037, 0.982, 0.278 }, ["oyuncu_ara"] = new[] { 0, 0, 0.30, 0.15 }
    };
    public readonly List<Thread> Ipler = new();
    public readonly System.Collections.Concurrent.ConcurrentQueue<string> Istek = new();

    /// <summary>Döngüleri başlatır. sec: yalnız seçilen döngüler (testler için; normalde hepsi).</summary>
    public void Baslat(Func<string, bool> sec = null)
    {
        M = this; D.Calis = true; D.Gozlem = a.GozlemModu; D.SeviyeElle = a.SeviyeElle;
        void Ip(string ad, Action f)
        {
            if (sec != null && !sec(ad)) return;
            var t = new Thread(() =>
            {
                while (D.Calis)
                {
                    try { f(); return; }
                    catch (Exception e) { Gunluk.Yaz($"Hata ({ad}): {e.Message}"); Hata(ad, e); lock (HataSay) HataSay["yeniden:" + ad] = HataSay.GetValueOrDefault("yeniden:" + ad) + 1; Zaman.Uyu(2); }
                }
            }) { IsBackground = true, Name = ad };
            Ipler.Add(t); t.Start();
        }
        Ip("vt", Vt.YaziciDongu); Ip("klavye", Klavye.Dongu); Ip("algi", AlgiDongu); Ip("oto", OtoKalibDongu); Ip("ocr", OcrDongu);
        Ip("pot", PotDongu); Ip("beceri", BeceriDongu); Ip("surekli", SurekliDongu); Ip("otohedef", OtoHedefDongu);
        Ip("alan", AlanDongu); Ip("koy", KoyDongu); Ip("gozlem", GozlemDongu); Ip("iksir", IksirDongu);
        Ip("oyuny", OyunYDongu); Ip("c", CDongu); Ip("baglanti", BaglantiDongu); Ip("rapor", RaporDongu); Ip("uzak", Uzak.Dongu); Ip("kalp", KalpDongu);
        Uzak.KomutGeldi = k => Komut(k, true);
    }
    void KalpDongu()
    {
        double bas = Zaman.Simdi;
        while (D.Calis) { Bekci.Kalp(sag: Zaman.Simdi - bas > 15 && Ipler.All(t => t.IsAlive || t.Name == "kalp")); Zaman.Uyu(5); }
    }
    public static void Hata(string yer, Exception e)
    {
        lock (HataSay) HataSay[yer] = HataSay.GetValueOrDefault(yer) + 1;
        try { File.AppendAllText(Path.Combine(Ayarlar.Klasor, "hatalar.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{yer}] {e}\n\n"); } catch { }
    }

    // ---- bölgeler ----
    public Dikdortgen? Bolge(string ad)
    {
        var k = a.Kalibrasyon; var r = D.Rect; if (r == null) return null;
        if (k.Alanlar.TryGetValue(ad, out var al) && al.Length == 4 && al[2] - al[0] >= 20 && al[3] - al[1] >= 8)
            return new Dikdortgen((int)al[0], (int)al[1], (int)(al[2] - al[0]), (int)(al[3] - al[1]));
        if (ad == "oyuncu" && k.Hp != null && k.Mp != null)
        {
            int x1 = k.Hp.Sol - 10, x2 = Math.Max(k.Hp.Sag, k.Mp.Sag) + 10, y1 = k.Hp.Y - 30, y2 = k.Mp.Y + 12;
            return new Dikdortgen(Math.Max(0, x1), Math.Max(0, y1), x2 - x1, y2 - y1);
        }
        return BOLGE.TryGetValue(ad, out var b) ? Dikdortgen.Oran(r.Value, b[0], b[1], b[2], b[3]) : null;
    }
    public Goruntu Yakala(Dikdortgen? r) => r == null ? null : P.I.Yakala(r.Value);
    public Goruntu Yakala(int x, int y, int w, int h) => P.I.Yakala(new Dikdortgen(x, y, Math.Max(8, w), Math.Max(8, h)));
    /// <summary>1920x1080'e göre verilen pencere koordinatını ekran koordinatına çevirir.</summary>
    public (double x, double y) Px(double x1920, double y1080) { var r = D.Rect.Value; return (r.X + x1920 / 1920.0 * r.W, r.Y + y1080 / 1080.0 * r.H); }
    public (double x, double y) PxOran(double ox, double oy) { var r = D.Rect.Value; return (r.X + ox * r.W, r.Y + oy * r.H); }

    public static bool Hazir(Ayar a) => D.Acik && D.Oyunda && !D.Sohbet && !D.Kalibrasyonda && !D.Gozlem && !D.Donus && a.Kalibrasyon.Hp != null && a.Kalibrasyon.Mp != null && D.GirisEkrani == null && D.Hp > 0;

    public void Durdur(string sebep, string soz = null)
    {
        D.Acik = false; D.DurmaSebebi = sebep; Gunluk.Yaz($"{sebep} — bot durdu (F8 ile başlat)"); Vt.Olay("durum", "kapali:" + sebep);
        Ses.Soyle(soz ?? (Ses.Var($"{sebep}. MiSABoT durduruldu.") ? $"{sebep}. MiSABoT durduruldu." : "MiSABoT durduruldu."));
        Uzak.Bildir($"Durdu: {sebep}", "stop_sign");
    }
    public void AcKapa(bool? ac = null, bool sesli = true)
    {
        D.DurmaSebebi = ""; D.Acik = ac ?? !D.Acik; Gunluk.Yaz(D.Acik ? "AKTİF" : "DURDU"); Vt.Olay("durum", D.Acik ? "acik" : "kapali");
        if (!D.Acik) Klavye.Temizle();
        if (sesli) Ses.Soyle(D.Acik ? "MiSABoT başlatıldı." : "MiSABoT durduruldu.", 1000, 1);
    }

    // ---- algı: 20 Hz pencere, kısayollar, renk barları, ölüm ----
    readonly Dictionary<int, bool> onceki = new();
    bool Kenar(int vk) { bool b = P.I.TusBasili(vk); onceki.TryGetValue(vk, out var o); onceki[vk] = b; return b && !o; }
    void AlgiDongu()
    {
        double sonRect = 0, sonT = Zaman.Simdi, sonGor = 0;
        while (D.Calis)
        {
            var t = Zaman.Simdi; var k = a.Kalibrasyon;
            if (t - sonRect > 2)
            {
                sonRect = t; D.Hwnd = P.I.OyunPenceresi(a.PencereBasligi); D.Rect = D.Hwnd == IntPtr.Zero ? null : P.I.PencereRect(D.Hwnd);
                if (D.Rect is { } r)
                {
                    var boy = new[] { r.W, r.H };
                    if (k.PencereBoyut != null && !k.PencereBoyut.SequenceEqual(boy) && !D.Kalibrasyonda) { OtoSifirla(); Gunluk.Yaz("Pencere boyutu değişti → barlar yeniden aranıyor"); Vt.Olay("durum", $"boyut {r.W}x{r.H}"); }
                    if (k.PencereBoyut == null || !k.PencereBoyut.SequenceEqual(boy)) { k.PencereBoyut = boy; Ayarlar.Kaydet(); }
                }
            }
            if (D.Oyunda && k.Hp != null && D.Hp <= 0 && D.Mp <= 0 && !D.Kalibrasyonda && D.GirisEkrani == null)
            {
                if (D.SifirT == 0) D.SifirT = t;
                if (t - D.SifirT > 15 && t - D.SonSifirla > 60)
                {
                    OtoSifirla(); D.SonSifirla = t; D.SifirT = 0; Gunluk.Yaz("HP/MP okunamıyor → barlar yeniden aranıyor"); Vt.Olay("durum", "bar_sifirla");
                    Ses.Soyle("Can ve mana okunamıyor. Barları yeniden arıyorum.", 600, 120);
                }
            }
            else D.SifirT = 0;
            D.Onde = D.Hwnd != IntPtr.Zero && P.I.OndekiPencere() == D.Hwnd;
            if (t - sonGor >= 0.25)
            {
                sonGor = t;
                try { D.ArkaOkuma = !D.Onde && D.Rect != null && P.I.PencereOkunur(D.Hwnd); } catch { D.ArkaOkuma = false; }
                D.Oyunda = D.Onde || a.ArkaPlan && D.ArkaOkuma;
                try { D.EkranAcik = D.Rect != null && (D.Oyunda || P.I.EkranGorunur(new[] { "hedef", "tp", "oyuncu" }.Select(Bolge).Where(x => x != null).Select(x => x.Value))); }
                catch { D.EkranAcik = D.Oyunda; }
            }
            if (!D.Kalibrasyonda && D.Onde) Kisayollar();
            if (!D.Calis) break;
            var hb = Bolge("hedef");
            if (hb != null && !D.Kalibrasyonda && D.EkranAcik) HedefRenkOku(hb.Value, t);
            if (k.Hp != null && k.Mp != null && !D.Kalibrasyonda && D.EkranAcik)
            {
                D.HpRenk = BarOran(k.Hp); D.MpRenk = BarOran(k.Mp);
                bool th = t - D.SayiZaman["hp"] < 1.5 && D.HpOcr != null, tm = t - D.SayiZaman["mp"] < 1.5 && D.MpOcr != null;
                D.Hp = th ? D.HpOcr.Value : D.HpRenk; D.Mp = tm ? D.MpOcr.Value : D.MpRenk; D.HpKaynak = th ? "sayı" : "renk";
            }
            if (D.Acik && D.Oyunda) D.AracSn += Uyum.Clamp(t - sonT, 0, 1);
            sonT = t;
            if (D.SeviyeArtti) { a.SeviyeElle = D.SeviyeElle; D.SeviyeArtti = false; Ayarlar.Kaydet(); }
            else if (a.SeviyeElle != D.SeviyeElle) D.SeviyeElle = a.SeviyeElle;
            if (D.SeviyeElle > 0) D.Seviye = D.SeviyeElle;
            if (t - D.SonAnlik >= 2 && D.Hwnd != IntPtr.Zero) { D.SonAnlik = t; Vt.Anlik(); }
            // Ölüm: sayı "0 / maks" (son 1 sn) VE renk barı %3 altı, 5 sn kesintisiz.
            bool kanit = !D.Donus && D.HpOcr == 0 && t - D.SayiZaman["hp"] < 1.0 && D.Maks["hp"] != null && k.Hp != null && D.HpRenk < 3;
            if (kanit) { if (D.OluAdayT == 0) D.OluAdayT = t; } else D.OluAdayT = 0;
            bool olu = D.OluAdayT > 0 && t - D.OluAdayT >= 5;
            if (olu && !D.Olu)
            {
                Vt.Olay("olum", D.Hedef ? D.HedefAd : ""); Gunluk.Yaz("Karakter öldü");
                if (a.OlunceDurdur && D.Acik) Durdur("Karakter öldü", "Karakter öldü. MiSABoT durduruldu.");
            }
            D.Olu = olu;
            Zaman.Uyu(0.05);
        }
    }
    void Kisayollar()
    {
        if (Kenar(0x79)) { if (P.I.TusBasili(0x11)) Istek.Enqueue("yeniden"); else { Istek.Enqueue("cikis"); } }
        if (Kenar(0x78)) { if (BeceriOgreniyor) BeceriIptal = true; else ElleKalibrasyonBaslat(); }
        if (Kenar(0x77)) AcKapa();
        var ok = Tuslar.Vk(a.Alan.OgretTus) ?? 0x7B;
        if (Kenar(ok)) { if (D.AlanOgret > 0) { D.AlanOgret = 0; Gunluk.Yaz("Alan öğretimi iptal"); } else AlanOgretBaslat(); }
        if (Kenar(0x76))
        {
            a.Rotasyon.Aktif = !a.Rotasyon.Aktif; Gunluk.Yaz("Rotasyon " + (a.Rotasyon.Aktif ? "AÇIK" : "KAPALI")); Ayarlar.Kaydet();
            Ses.Soyle(a.Rotasyon.Aktif ? "Beceri rotasyonu açıldı." : "Beceri rotasyonu kapatıldı.", 900, 1);
        }
    }
    double BarOran(BarKalib b)
    {
        var g = Yakala(b.Sol, b.Y - 1, Math.Max(b.Sag - b.Sol, 1), 3);
        return Math.Min(100.0, 100.0 * Okuma.DoluUzunluk(g, b.Renk) / Math.Max(1, g.G));
    }

    void HedefRenkOku(Dikdortgen b, double t)
    {
        var img = Yakala(b); var m = Okuma.HedefMaske(img);
        var en = Okuma.EnUzunYatay(m, img.G, img.Y, (int)(0.12 * b.W)); var hb = D.HedefBar;
        if (hb != null && (en == null || Math.Abs(en.Value.x - hb.Value.x) > 10))
        {
            int y0 = Math.Max(0, hb.Value.y - 6), y1 = Math.Min(img.Y, hb.Value.y + 7);
            var alt = Okuma.EnUzunYatay(m.Skip(y0 * img.G).Take((y1 - y0) * img.G).ToArray(), img.G, y1 - y0, 4);
            if (alt != null && Math.Abs(alt.Value.x - hb.Value.x) <= 10) en = (alt.Value.x, hb.Value.y, alt.Value.w);
        }
        if (en is { } e)
        {
            int x0, dolu, tam;
            if (hb is { } h && Math.Abs(e.x - h.x) <= 12 && Math.Abs(e.y - h.y) <= 6) { x0 = Math.Min(e.x, h.x); dolu = e.x + e.w - x0; tam = Math.Max(h.tam, dolu); }
            else { x0 = e.x; dolu = e.w; tam = e.w; }
            if (D.HedefHpSayi != null && t - D.HedefOcrT < 0.6 && D.HedefHp > 5) tam = Math.Max(dolu, (int)(dolu * 100 / D.HedefHp));
            D.HedefBar = (x0, e.y, tam); D.HedefRenkT = t; D.HedefRenkHp = 100.0 * dolu / tam;
        }
        bool var_ = t - D.HedefRenkT < 0.6 || t - D.HedefOcrT < 1.0;
        if (var_ && !(D.HedefHpSayi != null && t - D.HedefOcrT < 0.6)) D.HedefHp = D.HedefRenkHp;
        if (D.Hedef && !var_) D.HedefSifirla();
        D.Hedef = var_;
    }
}
