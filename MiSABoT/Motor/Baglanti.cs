namespace MiSABoT;

/// <summary>Sunucu bağlantısı koparsa giriş → sunucu → karakter ekranlarından geçip oyuna yeniden girer. Şifre girilmez.</summary>
public partial class Motor
{
    static readonly (string ad, string mesaj)[] EKRANLAR = { ("giris", "Giriş ekranı → OYUNA GİR"), ("sunucu", "Sunucu seçimi → BAĞLAN"), ("karakter", "Karakter seçimi → OYUNA GİR") };
    static readonly Dictionary<string, (double[] baslik, double bx, double by)> EKRAN_KUTU = new()
    {
        ["giris"] = (new[] { 0.436, 0.279, 0.567, 0.309 }, 0.501, 0.681),
        ["sunucu"] = (new[] { 0.447, 0.338, 0.551, 0.367 }, 0.499, 0.702),
        ["karakter"] = (new[] { 0.454, 0.047, 0.546, 0.074 }, 0.867, 0.611)
    };
    static readonly Dictionary<string, string> EKRAN_METIN = new() { ["giris"] = "tekrarhosgeldin", ["sunucu"] = "sunucusecimi", ["karakter"] = "karaktersec" };

    /// <summary>Pencere görüntüsünde giriş ekranlarından biri → (ad, düğme x, y pencereye göre) ya da null.</summary>
    public static (string ad, double x, double y)? EkranTani(Goruntu pencere, bool ocrIle)
    {
        int W = pencere.G, H = pencere.Y; var g = pencere.Gri(); const double kc = 0.5; var e = g.Olcekle(kc); var ek = e.Kenar(); double taban = H / 1031.0;
        foreach (var (ad, _) in EKRANLAR)
        {
            var sb0 = Sablon.Al(ad + "_baslik"); if (sb0 == null) continue;
            double en = 0, eo = taban;
            foreach (var o in new[] { taban, taban * 0.93, taban * 1.07, taban * 0.85, taban * 1.15, W / 1917.0 })
            {
                var sb = sb0.Olcekle(o * kc); if (sb.Y >= e.Y || sb.G >= e.G || Math.Min(sb.G, sb.Y) < 6) continue;
                double sk = Math.Max(Eslestir.HizliBul(e, sb).Skor, Eslestir.HizliBul(ek, sb.Kenar()).Skor);
                if (sk > en) { en = sk; eo = o; }
            }
            if (en < 0.62) continue;
            var db0 = Sablon.Al(ad + "_dugme");
            if (db0 != null)
            {
                var db = db0.Olcekle(eo * kc);
                if (db.G < e.G && db.Y < e.Y) { var s = Eslestir.HizliBul(e, db); if (s.Skor >= 0.6) return (ad, (s.X + db.G / 2.0) / kc, (s.Y + db.Y / 2.0) / kc); }
            }
            var k = EKRAN_KUTU[ad]; return (ad, k.bx * W, k.by * H);
        }
        if (!ocrIle || !Ocr.Hazir) return null;
        foreach (var (ad, k) in EKRAN_KUTU)
        {
            double px = 0.04 * W, py = 0.012 * H; int x1 = (int)Math.Max(0, k.baslik[0] * W - px), y1 = (int)Math.Max(0, k.baslik[1] * H - py);
            var kirp = pencere.Kirp(x1, y1, (int)(k.baslik[2] * W + px) - x1, (int)(k.baslik[3] * H + py) - y1);
            var m = Metin.Katla(Ocr.Metin(kirp, 1));
            if (m.Length > 0 && Metin.Benzerlik(m, EKRAN_METIN[ad]) >= (ad == "karakter" ? 0.9 : 0.7)) return (ad, k.bx * W, k.by * H);
        }
        return null;
    }

    void BaglantiDongu()
    {
        var sonTik = new Dictionary<string, double>(); int deneme = 0; double girisT = 0, teshisT = 0, adayT = 0; (string ad, int n) aday = (null, 0);
        while (D.Calis)
        {
            Zaman.Uyu(2.5);
            try
            {
                double t = Zaman.Simdi;
                if (!(a.Arayuz.YenidenBaglan && D.Acik && D.Rect != null && D.Oyunda)) continue;
                if (D.OyKontrol || t - D.CSon < 8) continue;
                var p = Yakala(D.Rect); if (p == null) continue;
                bool oyundaMi = D.Hp > 0 && t - D.SayiZaman.GetValueOrDefault("hp") < 10;
                if (!oyundaMi && D.GirisEkrani == null && t - D.CSon < 60 && Ocr.Hazir && Metin.TrSade(Ocr.Metin(KirpO(C_BOLGE["baslik"]), 1.5)).Contains("KARAKTER"))
                { P.TusBir(a.COkuma.Tus); Vt.Olay("tp_c", "panel_acik_kaldi_baglanti"); continue; }
                var e = EkranTani(p, !oyundaMi);
                if (e == null && !oyundaMi && D.GirisEkrani == null && t - D.SayiZaman.GetValueOrDefault("hp") > 20 && t - teshisT > 300)
                { teshisT = t; File.WriteAllBytes(Path.Combine(Ayarlar.Klasor, "teshis_giris_ekrani.png"), Png.Kodla(p)); Vt.Olay("baglanti", "taninamadi"); }
                if (e == null)
                {
                    aday = (null, 0); D.GirisAday = false;
                    if (D.GirisEkrani != null)
                    {
                        if (D.Hp > 0 && t - D.SayiZaman.GetValueOrDefault("hp") < 5)
                        {
                            D.GirisEkrani = null; D.BaglantiSonrasi = true; deneme = 0; Ses.Soyle("Yeniden bağlanıldı. Kaldığım yerden devam ediyorum.", 1300, 5);
                            D.Mesaj = "Yeniden bağlanıldı — kaldığı yerden devam"; Vt.Olay("baglanti", $"oyunda {t - girisT:0} sn"); Uzak.Bildir("🔌 Yeniden bağlanıldı", "electric_plug");
                        }
                        else { D.GirisEkrani = "yukleniyor"; D.Mesaj = "Oyun yükleniyor…"; }
                    }
                    continue;
                }
                var (ad, x, y) = e.Value;
                if (D.GirisEkrani == null)
                {
                    if (aday.ad != ad) adayT = t;
                    aday = aday.ad == ad ? (ad, aday.n + 1) : (ad, 1); D.GirisAday = true;
                    if (aday.n < 3 || t - D.SayiZaman.GetValueOrDefault("hp") < 20 || (t - D.FareSon < 15 && t - adayT < 300)) continue;
                    aday = (null, 0); girisT = t; Vt.Olay("baglanti", "koptu"); Ses.Soyle("Sunucu bağlantısı koptu. Yeniden bağlanıyorum.", 400, 5); Uzak.Bildir("⚠️ Sunucu bağlantısı koptu, yeniden bağlanıyorum", "warning");
                }
                D.GirisEkrani = ad; D.Mesaj = EKRANLAR.First(k => k.ad == ad).mesaj;
                if (t - sonTik.GetValueOrDefault(ad) < 12) continue;
                if (deneme >= 20)
                {
                    D.Acik = false; D.DurmaSebebi = "Yeniden bağlanılamadı (20 deneme)"; Vt.Olay("baglanti", "vazgecildi");
                    Ses.Soyle("Yeniden bağlanılamadı. MiSABoT durduruldu.", 400, 5); Uzak.Bildir("❌ Yeniden bağlanılamadı, bot durdu", "x"); continue;
                }
                P.Tikla(D.Rect.Value.X + x, D.Rect.Value.Y + y); sonTik[ad] = t; deneme++; Vt.Olay("baglanti", ad);
            }
            catch (Exception ex) { Hata("baglanti", ex); Zaman.Uyu(5); }
        }
    }
}
