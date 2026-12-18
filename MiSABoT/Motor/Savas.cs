namespace MiSABoT;

/// <summary>Pot, buff + beceri rotasyonu, sürekli tuşlar (makro/kalkan), portal modu, atılma, otomatik hedef.</summary>
public partial class Motor
{
    static bool TG(string t) => Metin.TusGecerli(t);
    double SonD(string k, double v = -1e9) => D.Son.TryGetValue(k, out var x) ? x : v;

    void PotDongu()
    {
        while (D.Calis)
        {
            var t = Zaman.Simdi; D.PotTus.Clear(); D.PotTus[a.Hp.Tus.ToLowerInvariant()] = "hp"; D.PotTus[a.Mp.Tus.ToLowerInvariant()] = "mp";
            if (a.PotAktif && Hazir(a))
            {
                var gerek = new[] { "hp", "mp" }.Where(b =>
                {
                    var p = b == "hp" ? a.Hp : a.Mp;
                    return p.Aktif && Karar.PotGerekli(a, b, t) && t - SonD(b, 0) > p.Bekleme && TG(p.Tus);
                }).ToList();
                if (gerek.Count > 0)
                {
                    var tus = gerek.Select(b => b == "hp" ? a.Hp.Tus : a.Mp.Tus).ToArray();
                    if (a.PotBirlikte) Klavye.Bas(Klavye.POT, tus); else foreach (var x in tus) Klavye.Bas(Klavye.POT, x);
                    foreach (var b in gerek)
                    {
                        D.Son[b] = t; D.SonOkuma[b].Temizle(); D.RenkDusuk[b] = 0; D.PotSay.AddOrUpdate(b, 1, (_, v) => v + 1);
                        Vt.Olay("arac_pot", b == "hp" ? a.Hp.Tus : a.Mp.Tus);
                    }
                    D.Mesaj = "Pot: " + string.Join(" + ", gerek.Select(b => $"{b.ToUpper()} %{(b == "hp" ? D.Hp : D.Mp):0}"));
                }
            }
            Zaman.Uyu(0.05);
        }
    }

    int rotI;
    void BeceriDongu()
    {
        while (D.Calis)
        {
            var t = Zaman.Simdi; (string anahtar, string tus, string ad, double cast, string tur)? is_ = null;
            if (a.BuffAktif)
                foreach (var b in a.Buffler)
                    if (b.Aktif && b.Mod == "uyari" && t - SonD(b.Ad) >= b.Sure - b.Erken) { D.Son[b.Ad] = t; P.I?.Bip(1200, 120); }
            if (Hazir(a))
            {
                if (a.BuffAktif)
                    foreach (var b in a.Buffler)
                        if (b.Aktif && b.Mod != "uyari" && TG(b.Tus) && t - SonD(b.Ad) >= b.Sure - b.Erken && (b.Mod == "her_zaman" || D.Hedef))
                        { is_ = (b.Ad, b.Tus, b.Ad, 0.5, "Buff"); break; }
                var r = a.Rotasyon; var l = r.Beceriler; bool portalAtla = D.Portal && !Karar.PortalSaldir(a);
                if (is_ == null && !portalAtla && r.Aktif && l.Count > 0 && (D.Hedef || D.KorAktif) && D.Hp >= r.MinHp && !(a.Otohedef.OyuncuyaSaldirma && D.HedefTur == "oyuncu"))
                    for (int n = 0; n < l.Count; n++)
                    {
                        int i = (rotI + n) % l.Count; var b = l[i];
                        if (!b.Aktif || (b.Hedef != "hepsi" && b.Hedef != D.HedefTur) || !TG(b.Tus)) continue;
                        if (b.Dovus && D.Hedef)
                        {
                            var md = D.HedefMesafe; bool hasar = D.HedefHp < 99.5;
                            if (md == null) { if (!hasar) continue; }
                            else if (!(md <= 2 || (hasar && md <= 3))) { D.Mesaj = $"Hedef uzak ({md:0} m) — yaklaşılıyor"; continue; }
                        }
                        if (!b.Dovus && b.Mesafe > 0 && D.Hedef && D.HedefMesafe > b.Mesafe) { D.Mesaj = $"Hedef uzak ({D.HedefMesafe:0} m) — yaklaşılıyor"; continue; }
                        if (t - SonD("r:" + b.Ad) >= (b.Tekrar > 0 ? b.Tekrar : b.Bekleme)) { is_ = ("r:" + b.Ad, b.Tus, b.Ad, b.Cast, "Beceri"); rotI = i + 1; break; }
                    }
            }
            if (is_ is { } x)
            {
                var bekle = a.TusAraligi - (Zaman.Simdi - D.SonTus); if (bekle > 0) Zaman.Uyu(bekle);
                if (Hazir(a) && Klavye.Bas(x.tus))
                {
                    D.SonTus = D.Son[x.anahtar] = Zaman.Simdi; Vt.Olay(x.tur == "Buff" ? "arac_buff" : "arac_beceri", x.tus);
                    D.Mesaj = $"{x.tur}: {x.ad}"; Zaman.Uyu(x.cast);
                }
                else Zaman.Uyu(0.1);
            }
            else Zaman.Uyu(0.05);
        }
    }

    double HalkaParlakligi(double[] alan) => Okuma.HalkaParlakligi(Yakala((int)alan[0], (int)alan[1], (int)alan[2], (int)alan[3]));
    bool? MakroAktif(string tus)
    {
        if (!a.Kalibrasyon.Slot.TryGetValue(tus.ToLowerInvariant(), out var sl) || sl.Alan == null) return null;
        return HalkaParlakligi(sl.Alan) > sl.Ref + sl.Esik;
    }
    /// <summary>Makro tuşunun simgesini öğretir (makro KAPALIYKEN fare simge ortasında, F9).</summary>
    public void SlotOgret(string tus)
    {
        if (D.Kalibrasyonda) return;
        new Thread(() =>
        {
            D.Kalibrasyonda = true; bool eski = D.Acik; D.Acik = false;
            try
            {
                D.Mesaj = $"{tus.ToUpper()} simgesinin ortasına fareyi götür (makro KAPALI) → F9"; Gunluk.Yaz(D.Mesaj);
                while (P.I.TusBasili(0x78)) Zaman.Uyu(0.02);
                while (!P.I.TusBasili(0x78)) Zaman.Uyu(0.02);
                var (x, y) = P.I.Fare(); var alan = new double[] { x - 30, y - 30, 60, 60 };
                a.Kalibrasyon.Slot[tus.ToLowerInvariant()] = new SlotKalib { Alan = alan, Ref = HalkaParlakligi(alan), Esik = 25 };
                Ayarlar.Kaydet(); Gunluk.Yaz($"{tus.ToUpper()} simgesi öğrenildi");
            }
            finally { while (P.I.TusBasili(0x78)) Zaman.Uyu(0.02); D.Kalibrasyonda = false; D.Acik = eski; }
        }) { IsBackground = true }.Start();
    }

    void SurekliDongu()
    {
        double sonQ = 0;
        while (D.Calis)
        {
            Zaman.Uyu(0.05); var t = Zaman.Simdi;
            if (!Hazir(a)) continue;
            var o = a.Otohedef;
            if (D.PortalKapaliT > 0 && t - D.PortalKapaliT >= 300)
            { D.PortalKapaliT = 0; Vt.Olay("portal_oto", "ac"); D.Mesaj = "Oto portal: yeniden açık"; Ses.Soyle("Portal saldırısı yeniden açıldı.", 800, 60); }
            if (o.PortalMod == "oto" && D.PortalKapaliT == 0)
            {
                if (D.Hedef && D.Portal)
                {
                    var iz = D.PortalIzle;
                    if (iz == null || D.HedefHp > iz[1] + 5) D.PortalIzle = new[] { t, D.HedefHp, t };
                    else
                    {
                        iz[2] = t;
                        if (t - iz[0] >= 30)
                        {
                            if (iz[1] - D.HedefHp < 10)
                            {
                                D.PortalKapaliT = t; D.PortalIzle = null; Vt.Olay("portal_oto", "kapat");
                                Ses.Soyle("Portal hasar almıyor. Portal saldırısı beş dakika kapatıldı.", 700, 60); D.Mesaj = "Oto portal: HP düşmüyor → 5 dk kapalı";
                            }
                            else D.PortalIzle = new[] { t, D.HedefHp, t };
                        }
                    }
                }
                else if (D.PortalIzle != null && t - D.PortalIzle[2] > 3) D.PortalIzle = null;
            }
            else if (o.PortalMod != "oto") D.PortalIzle = null;
            if (D.Hedef && D.Portal && !Karar.PortalSaldir(a) && t - SonD("portal_tab", 0) >= 4.0 && TG(o.DegistirTus))
            {
                var seri = new[] { o.HedefTus, o.YaklasTus, o.DegistirTus, o.DegistirTus, o.HedefTus, o.YaklasTus, o.DegistirTus, o.DegistirTus }.Where(TG);
                if (Klavye.Seri(seri, Klavye.HEDEF, "portal_atla"))
                {
                    D.Son["portal_tab"] = t; Vt.Olay("arac_hedef", "portal"); D.Mesaj = "Portal → Z R TAB TAB ×2";
                    foreach (var b in a.Surekli.Where(b => TG(b.Tus) && (b.Tus.Equals(o.HedefTus, StringComparison.OrdinalIgnoreCase) || b.Tus.Equals(o.YaklasTus, StringComparison.OrdinalIgnoreCase))))
                        D.Son["s:" + b.Ad] = t + 2.2;
                }
            }
            bool savas = D.Hedef || D.KorAktif, uzakH = Karar.HedefUzak(a, t);
            foreach (var b in a.Surekli)
            {
                if (!b.Aktif || !TG(b.Tus) || (b.Kosul == "hedef_varken" && !savas)) continue;
                if (uzakH && b.Tus.Equals(o.YaklasTus, StringComparison.OrdinalIgnoreCase)) continue;
                if (t - SonD("s:" + b.Ad) < b.Aralik) continue;
                D.Son["s:" + b.Ad] = t + Zaman.Rast(-0.04, 0.10);
                if (b.Parilti && MakroAktif(b.Tus) == true) { D.Makro = true; continue; }
                if (b.Parilti) D.Makro = false;
                Klavye.Bas(Klavye.SUREKLI, b.Tus); Vt.Olay("arac_surekli", b.Tus);
            }
            var q = o.AtilmaTus; var mg = D.MesafeGecmis.Liste();
            bool uzak = D.Hedef && t - D.MesafeT < 1.0 && mg.Count == 2 && mg.All(x => x > o.AtilmaMesafe) && !D.HedefArkada;
            if (TG(q) && uzak && !uzakH && t - sonQ >= o.AtilmaAralik && t - SonD("takilma", 0) > 10)
            { Klavye.Bas(Klavye.SUREKLI, q); sonQ = t; Vt.Olay("arac_atilma", q); D.Mesaj = $"Atılma: hedef {D.HedefMesafe:0} m"; }
        }
    }

    void OtoHedefDongu()
    {
        double sonAra = 0, sonIlerleme = 0, enDusuk = 101; string onceki = null; bool vardi = false;
        while (D.Calis)
        {
            Zaman.Uyu(0.05); var t = Zaman.Simdi; var o = a.Otohedef;
            if (!(o.Aktif && Hazir(a))) { vardi = false; D.KorAktif = false; continue; }
            if (D.Hedef) D.KorAktif = false;
            if (!D.Hedef)
            {
                vardi = false;
                bool kor = o.KorSaldiri && D.OcrSay["hedef_ok"] == 0 && D.OcrSay["hedef_yok"] >= 20;
                D.KorAktif = kor && t - sonAra < o.KorSure;
                if (D.KorAktif) { D.Mesaj = "Kör saldırı (hedef okunamıyor)"; continue; }
                bool zSurekli = a.Surekli.Any(b => b.Aktif && b.Tus.Equals(o.HedefTus, StringComparison.OrdinalIgnoreCase));
                if (!zSurekli && t - sonAra >= o.AramaAralik && TG(o.HedefTus))
                { Klavye.Bas(Klavye.HEDEF, o.HedefTus); sonAra = t; D.Mesaj = "Hedef aranıyor"; Vt.Olay("arac_hedef", o.HedefTus); }
                else if (zSurekli && kor && t - sonAra >= o.AramaAralik) sonAra = t;
                continue;
            }
            if (!vardi || D.HedefAd != onceki || D.HedefHp > enDusuk + 20) { vardi = true; onceki = D.HedefAd; enDusuk = D.HedefHp; sonIlerleme = t; }
            if (o.OyuncuyaSaldirma && D.HedefTur == "oyuncu")
            { Klavye.Bas(Klavye.HEDEF, o.DegistirTus); vardi = false; D.Mesaj = "Oyuncu → TAB"; Vt.Olay("arac_hedef", "oyuncu"); Zaman.Uyu(0.4); continue; }
            if (Karar.HedefUzak(a, t) && t - SonD("uzak_tab", 0) >= 1.5 && TG(o.DegistirTus))
            {
                Klavye.Bas(Klavye.HEDEF, o.DegistirTus); D.Son["uzak_tab"] = t; vardi = false; Vt.Olay("arac_hedef", "uzak"); D.Son["takilma"] = t; D.UzakTablar.Ekle(t);
                D.Mesaj = $"Hedef uzak ({D.HedefMesafe:0} m) → TAB"; Zaman.Uyu(0.4); continue;
            }
            if (D.HedefHp < enDusuk - 0.3) { enDusuk = D.HedefHp; sonIlerleme = t; D.SonHasarT = t; }
            if (t - sonIlerleme > o.TakilmaSn && TG(o.DegistirTus))
            {
                Klavye.Bas(Klavye.HEDEF, o.DegistirTus); vardi = false; D.Mesaj = "Takıldı → TAB"; Vt.Olay("arac_hedef", "takildi");
                D.Son["takilma"] = t; D.Takilmalar.Ekle(t); Zaman.Uyu(0.4);
            }
        }
    }
}
