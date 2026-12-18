namespace MiSABoT;

/// <summary>V beceri sayfasından becerileri okur, tabloya yazar, bar yuvalarına sürükler (eski botun beceri öğrenme özelliği).</summary>
public partial class Motor
{
    volatile bool BeceriOgreniyor, BeceriIptal;
    static readonly int[][] BS_HUCRE = { new[] { 1212, 283 }, new[] { 1405, 283 }, new[] { 1212, 333 }, new[] { 1405, 333 }, new[] { 1212, 383 }, new[] { 1405, 383 }, new[] { 1212, 433 }, new[] { 1405, 433 } };
    const int KART_X = 370, KART_Y = 826, KART_N = 7; const double KART_DX = 121.5;

    public bool BeceriOgren()
    {
        if (D.Kalibrasyonda || BeceriOgreniyor) return false;
        BeceriOgreniyor = true; BeceriIptal = false;
        new Thread(() =>
        {
            D.Kalibrasyonda = true; bool eski = D.Acik; D.Acik = false; D.Mesaj = "Beceriler öğreniliyor… (durdurmak: F9)"; Ses.Soyle("Beceri öğrenme başladı.", 900, 5);
            (List<Beceri> satir, string mesaj) s;
            try { s = BeceriOku(); } catch (Exception e) { Hata("beceri_ogren", e); s = (null, $"Beceri öğrenme hatası: {e.GetType().Name}"); }
            finally { D.Kalibrasyonda = false; D.Acik = eski; BeceriOgreniyor = false; }
            D.Mesaj = s.mesaj.Length > 70 ? s.mesaj[..70] : s.mesaj; Vt.Olay("beceri_ogren", s.mesaj.Length > 200 ? s.mesaj[..200] : s.mesaj);
            if (s.satir?.Count > 0)
            {
                a.Profiller[a.Profil ?? "Kendi ayarım"] = new Rotasyon { Aktif = a.Rotasyon.Aktif, MinHp = a.Rotasyon.MinHp, Beceriler = a.Rotasyon.Beceriler.ToList() };
                a.Profiller["Otomatik"] = new Rotasyon { Aktif = true, MinHp = a.Rotasyon.MinHp, Beceriler = s.satir.ToList() };
                a.Rotasyon.Beceriler = s.satir; a.Profil = "Otomatik"; Ayarlar.Kaydet();
            }
            Ses.Soyle(s.satir?.Count > 0 ? "Beceriler öğrenildi." : "Beceri öğrenme başarısız.", 900, 5);
            Uzak.Bildir("🎓 " + s.mesaj, "mortar_board"); BeceriBitti?.Invoke(s.mesaj); Teshis.Arkada();
        }) { IsBackground = true, Name = "beceri_ogren" }.Start();
        return true;
    }
    public event Action<string> BeceriBitti;

    public string ProfilSec(string ad)
    {
        ad = ad.StartsWith("oto", StringComparison.OrdinalIgnoreCase) ? "Otomatik" : "Kendi ayarım";
        if (!a.Profiller.TryGetValue(ad, out var r)) return $"'{ad}' profili yok";
        a.Profiller[a.Profil ?? "Kendi ayarım"] = new Rotasyon { Aktif = a.Rotasyon.Aktif, MinHp = a.Rotasyon.MinHp, Beceriler = a.Rotasyon.Beceriler.ToList() };
        a.Rotasyon.Beceriler = r.Beceriler.ToList(); a.Profil = ad; Ayarlar.Kaydet(); return $"Profil: {ad}";
    }

    /// <summary>Bilgi kutusu hücresi: üst satır etiket (Bekleme, Hedef, Hasar…), alt satır değer. Satır bulunamazsa yarılardan okunur.</summary>
    static (string, string)? HucreOku(Goruntu g)
    {
        if (g == null) return null;
        var sat = Ocr.Oku(g, 2, true).Select(s => s.Metin).Where(s => s.Length > 0).ToList();
        if (sat.Count >= 2) return (sat[0], string.Join(" ", sat.Skip(1)));
        int y2 = g.Y / 2; var et = Ocr.SatirOku(g.Kirp(0, 0, g.G, y2).Olcekle(2)).metin; var de = Ocr.SatirOku(g.Kirp(0, y2, g.G, g.Y - y2).Olcekle(2)).metin;
        if (et.Length > 0 && de.Length > 0) return (et, de);
        return sat.Count == 1 ? (sat[0], "") : et.Length > 0 ? (et, "") : null;
    }

    static Goruntu Beyaz(Goruntu g)
    {
        var o = new Goruntu(g.G, g.Y);
        for (int i = 0; i < g.P.Length; i += 4)
        {
            int mx = Math.Max(g.P[i], Math.Max(g.P[i + 1], g.P[i + 2])), mn = Math.Min(g.P[i], Math.Min(g.P[i + 1], g.P[i + 2]));
            byte v = (byte)(mx > 170 && (mx == 0 ? 0 : (mx - mn) * 255 / mx) < 70 ? 0 : 255); o.P[i] = o.P[i + 1] = o.P[i + 2] = v; o.P[i + 3] = 255;
        }
        return o;
    }

    (List<Beceri>, string) BeceriOku()
    {
        if (D.Hwnd == IntPtr.Zero || D.Rect == null) return (null, "Oyun penceresi bulunamadı.");
        if (!Ocr.Hazir) return (null, "Yazı okuma modeli hazır değil.");
        Zaman.Uyu(0.6); P.I.OnePlana(D.Hwnd); Zaman.Uyu(0.6);
        if (P.I.OndekiPencere() != D.Hwnd) return (null, "Oyun penceresi öne alınamadı: oyuna bir kez tıklayıp tekrar deneyin.");
        var r = D.Rect.Value; double W = r.W, H = r.H;
        (double, double) Pk(double x, double y) => (r.X + x * W / 1920, r.Y + y * H / 1080);
        Goruntu Kirp(double x1, double y1, double x2, double y2) { var (a1, b1) = Pk(x1, y1); var (a2, b2) = Pk(x2, y2); return Yakala((int)a1, (int)b1, (int)(a2 - a1), (int)(b2 - b1)); }
        bool Dur() => BeceriIptal || P.I.TusBasili(0x78);
        bool Acik() { var t = Metin.TrSade(Ocr.Metin(Kirp(1200, 245, 1360, 272), 2)); return t.Contains("BECER") || t.Contains("BILG"); }
        if (!Acik())
        {
            P.TusBir("v"); double t0 = Zaman.Simdi;
            while (!Acik() && Zaman.Simdi - t0 < 2.5) Zaman.Uyu(0.3);
            if (!Acik()) return (null, "Beceri sayfası açılamadı (V). Sayfa açık kaldıysa kapatın, sonra tekrar deneyin.");
        }
        var (sx, sy) = Pk(575, 195); P.Tikla(sx, sy); Zaman.Uyu(0.5);
        var ornek = Path.Combine(Ayarlar.Klasor, "ornekler", "beceri_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")); var kayit = new List<object>();
        try { foreach (var d in new DirectoryInfo(Path.Combine(Ayarlar.Klasor, "ornekler")).GetDirectories("beceri_*").OrderByDescending(d => d.Name).Skip(4)) d.Delete(true); } catch { }
        void Sakla(string ad, Goruntu g) { try { if (g != null) { Directory.CreateDirectory(ornek); File.WriteAllBytes(Path.Combine(ornek, ad + ".png"), Png.Kodla(g)); } } catch { } }
        var kartlar = new List<Karar.BeceriBilgi>(); var kartNo = new List<int>(); var simge = new List<Goruntu>(); var uyari = new List<string>(); string onceki = null;
        for (int i = 0; i < KART_N; i++)
        {
            if (Dur()) return (null, "Beceri öğrenme durduruldu (F9). Tablo değişmedi.");
            double x = KART_X + KART_DX * i; var ikon = Kirp(x - 22, KART_Y - 22, x + 22, KART_Y + 22);
            if (ikon == null || ikon.OrtalamaDoygunluk() < 40) break;
            string ad = null;
            for (int d = 0; d < 2; d++)
            {
                var ilk = Kirp(305, 600, 1170, 670); var (kx, ky) = Pk(x, KART_Y + 14); P.Tikla(kx, ky); double t0 = Zaman.Simdi;
                while (Zaman.Simdi - t0 < 0.9) { Zaman.Uyu(0.08); var y = Kirp(305, 600, 1170, 670); if (y != null && ilk != null && y.G == ilk.G && y.Y == ilk.Y && y.OrtalamaFark(ilk) > 4) break; }
                Zaman.Uyu(0.12); ad = Ocr.Metin(Beyaz(Kirp(305, 600, 1170, 670)), 1).Trim();
                if (ad.Length > 0 && ad != onceki) break;
            }
            if (string.IsNullOrEmpty(ad) || ad == onceki) { uyari.Add($"{i + 1}. kart okunamadı"); continue; }
            onceki = ad;
            var hucre = new List<(string, string)>();
            foreach (var h in BS_HUCRE) { var c = HucreOku(Kirp(h[0], h[1], h[0] + 180, h[1] + 40)); if (c != null) hucre.Add(c.Value); }
            var kad = Ocr.Metin(Kirp(x - 60, 853, x + 60, 872), 2); var et = Ocr.Metin(Kirp(305, 586, 1170, 605), 2); var ac = Ocr.Metin(Kirp(305, 660, 1170, 682), 2);
            var b = Karar.BeceriAyristir(hucre, Metin.AdBirlestir(ad, kad), et, ac);
            // Teşhis: V sayfası ve okunanlar ornekler/beceri_*/ altına (rapor paketine girer; okuma bozuksa düzeltmek için)
            if (i == 0) Sakla("v_sayfasi", D.Rect is { } rr ? Yakala(rr) : null);
            Sakla($"kart{i + 1}_bilgi", Kirp(1190, 240, 1610, 480)); Sakla($"kart{i + 1}_ad", Kirp(305, 586, 1170, 682));
            kayit.Add(new { kart = i + 1, baslik = ad, kartAdi = kad, etiket = et, aciklama = ac, hucre = hucre.Select(h => new[] { h.Item1, h.Item2 }), sonuc = b });
            if (!Karar.BilgiOkundu(hucre) && Karar.Bilinen(b.Ad) == null) { b = b with { Tur = "bilinmiyor" }; uyari.Add($"{b.Ad}: bilgi kutusu okunamadı (bara konmadı)"); }
            if (b.Bekleme == null && b.Tur != "kapali") uyari.Add($"{b.Ad}: bekleme süresi okunamadı (tekrar 3 sn yazıldı)");
            kartlar.Add(b); kartNo.Add(i); simge.Add(ikon);
        }
        try { Directory.CreateDirectory(ornek); File.WriteAllText(Path.Combine(ornek, "okunan.json"), System.Text.Json.JsonSerializer.Serialize(kayit, Ayarlar.J)); } catch { }
        if (kartlar.Count == 0) { P.TusBir("v"); return (null, "Hiç beceri okunamadı. " + string.Join("; ", uyari)); }
        if (kartlar.Count(b => b.Tur == "bilinmiyor") * 2 >= kartlar.Count)
        { P.TusBir("v"); return (null, "Beceri bilgi kutusu okunamadı (bekleme, hedef, hasar). Tablo ve bar değişmedi. Oyunu 1920×1080 ya da pencerede net yazıyla deneyin."); }
        Goruntu YuvaImg(string k) => Kirp(Karar.YUVA[k] * 1920 - 28, Karar.YUVA_Y * 1080 - 30, Karar.YUVA[k] * 1920 + 28, Karar.YUVA_Y * 1080 + 26);
        var surukle = new List<string>(); var tusOf = new Dictionary<int, string>();
        foreach (var (i, k) in Karar.YuvaPlani(kartlar))
        {
            if (Dur()) { uyari.Add("sürükleme F9 ile durduruldu"); break; }
            double x = KART_X + KART_DX * kartNo[i]; var (x1, y1) = Pk(x, KART_Y); var (x2, y2) = Pk(Karar.YUVA[k] * 1920, Karar.YUVA_Y * 1080); bool ok = false;
            foreach (var yavas in new[] { false, true })
            {
                P.Surukle(x1, y1, x2, y2, yavas); Zaman.Uyu(0.5);
                if (Okuma.IkonSkor(simge[i], YuvaImg(k)) >= 0.72) { tusOf[i] = k; surukle.Add($"{kartlar[i].Ad}→{k}"); ok = true; break; }
            }
            if (!ok) uyari.Add($"{kartlar[i].Ad} {k} yuvasına bırakılamadı/doğrulanamadı");
        }
        foreach (var k in Karar.BECERI_YUVALAR)
        {
            var im = YuvaImg(k); if (im == null) continue; var sk = simge.Select(s => Okuma.IkonSkor(s, im)).ToList();
            var o = Enumerable.Range(0, sk.Count).OrderByDescending(j => sk[j]).ToList();
            if (sk.Count > 0 && sk[o[0]] >= 0.72 && (o.Count < 2 || sk[o[0]] - sk[o[1]] >= 0.12) && !tusOf.ContainsKey(o[0]) && !tusOf.ContainsValue(k)) tusOf[o[0]] = k;
        }
        P.TusBir("v"); Zaman.Uyu(0.8); if (Acik()) P.TusBir("ESC");
        for (int i = 0; i < kartlar.Count; i++)
        {
            if (Karar.BOLGE.TryGetValue(kartlar[i].Tur, out var bo) && tusOf.TryGetValue(i, out var t) && !bo.Contains(t)) uyari.Add($"{kartlar[i].Ad} {(kartlar[i].Tur == "kapali" ? "pasif" : kartlar[i].Tur)} ama {t} yuvasında (bölgesi dolu)");
            if (!tusOf.ContainsKey(i)) uyari.Add($"{kartlar[i].Ad} barda yok ve boş yuva bulunamadı (tuşsuz)");
        }
        int TurS(string t) => t == "hedefli" ? 0 : t == "alan" ? 1 : t == "kapali" ? 2 : 3;
        var sira = Enumerable.Range(0, kartlar.Count).OrderBy(i => tusOf.TryGetValue(i, out var k) ? Array.IndexOf(Karar.TABLO_SIRA, k) : 99).ThenBy(i => TurS(kartlar[i].Tur)).ThenBy(i => i);
        var satir = sira.Select(i => Karar.BeceriSatiri(kartlar[i], tusOf.GetValueOrDefault(i))).ToList();
        int hd = kartlar.Count(b => b.Tur == "hedefli"), al = kartlar.Count(b => b.Tur == "alan"), kp = kartlar.Count(b => b.Tur == "kapali");
        var mesaj = $"{kartlar.Count} beceri öğrenildi: {hd} hedefli, {al} alan" + (kp > 0 ? $", {kp} pasif (tabloda kapalı)" : "")
            + (surukle.Count > 0 ? ". Bara konan: " + string.Join(", ", surukle) : "") + (uyari.Count > 0 ? ". Uyarı: " + string.Join("; ", uyari) : "") + ". Profil: Otomatik.";
        return (satir, mesaj);
    }
}
