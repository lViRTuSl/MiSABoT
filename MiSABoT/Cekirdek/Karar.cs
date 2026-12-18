using System.Text.RegularExpressions;
namespace MiSABoT;

/// <summary>Durumdan karar çıkaran saf (ekrana/tuşa dokunmayan) kurallar. Hepsi birim testli.</summary>
public static class Karar
{
    static void Red(string s) { D.RedSay++; D.OrnekSebep ??= s; }

    /// <summary>OCR "cur / max": max bilinenle aynı olmalı; değişen max 3 tutarlı okumayla kabul; %3 içi fark rakam karışması sayılır.</summary>
    public static bool SayiKabul(string tur, long cur, long mx, double t)
    {
        if (cur > mx || mx <= 0) { Red("red_" + tur); return false; }
        var bilinen = D.Maks[tur];
        if (bilinen != null && mx != bilinen && Math.Abs(mx - bilinen.Value) <= 0.03 * bilinen.Value) { mx = bilinen.Value; cur = Math.Min(cur, mx); D.MaksAday[tur] = (null, 0); }
        if (bilinen != null && mx != bilinen)
        {
            var (aday, n) = D.MaksAday[tur]; D.MaksAday[tur] = (mx, aday == mx ? n + 1 : 1);
            if (D.MaksAday[tur].n < 3) { Red("red_" + tur + "_maks"); return false; }
        }
        D.Maks[tur] = mx; D.MaksAday[tur] = (null, 0);
        double y = 100.0 * cur / mx;
        if (tur == "hp") { D.HpOcr = y; D.HpSayi = $"{cur}/{mx}"; } else { D.MpOcr = y; D.MpSayi = $"{cur}/{mx}"; }
        D.SayiZaman[tur] = t; D.SonOkuma[tur].Ekle(y); return true;
    }

    /// <summary>Seviye: ilk tespit 3, bir üst 2, başka değer 30 ardışık aynı okuma ister; düşmez/zıplamaz.</summary>
    public static void SeviyeKabul(int sv)
    {
        if (D.SeviyeElle > 0) return;
        if (sv == D.Seviye) { D.SvAday = (null, 0); return; }
        var (aday, n) = D.SvAday; n = aday == sv ? n + 1 : 1; D.SvAday = (sv, n);
        if (D.Seviye != null && sv != D.Seviye + 1) D.OrnekSebep ??= "red_seviye";
        int gerek = D.Seviye == null ? 3 : sv == D.Seviye + 1 ? 2 : 30;
        if (n < gerek) return;
        if (D.Seviye != null && sv == D.Seviye + 1) SeviyeAtladi($"{D.Seviye} → {sv}", sv);
        else if (D.Seviye != null) Vt.Olay("seviye_duzeltme", $"{D.Seviye} → {sv}");
        D.Seviye = sv; D.SvAday = (null, 0);
    }
    public static void SeviyeAtladi(string neden, int? yeni = null)
    {
        var t = Zaman.Simdi; bool tekrar = t - D.SonSeviyeBildir < 1200;
        if (!tekrar) D.SonSeviyeBildir = t;
        Vt.Olay("seviye", $"{(yeni?.ToString() ?? "?")} ({neden})" + (tekrar ? " tekrar" : ""));
        if (!tekrar) { Ses.Soyle("Seviye atladın. Tebrikler."); Uzak.Bildir("Seviye atladın" + (yeni != null ? $": {yeni}" : "")); }
    }

    static double Ortanca(List<double> l) { var s = l.OrderBy(x => x).ToList(); int n = s.Count; return n == 0 ? 0 : n % 2 == 1 ? s[n / 2] : (s[n / 2 - 1] + s[n / 2]) / 2; }
    /// <summary>Mesafe: 60 m altı adaylardan geçmişe en yakını; ani sıçrama (>25) reddedilir; son 3 okumanın ortancası.</summary>
    public static void MesafeKabul(List<double> adaylar, double t)
    {
        adaylar = adaylar.Where(x => x <= 60).ToList(); var ham = D.MesafeHam.Liste();
        double? ms = adaylar.Count == 0 ? null : ham.Count > 0 ? adaylar.OrderBy(x => Math.Abs(x - Ortanca(ham))).First() : adaylar[0];
        if (ms == null) { Red("red_mesafe"); return; }
        D.MesafeHam.Ekle(ms.Value); ham = D.MesafeHam.Liste();
        if (ham.Count >= 2 && Math.Abs(ms.Value - Ortanca(ham)) > 25) { Red("red_mesafe_sicrama"); D.MesafeHam.SonuSil(); return; }
        D.HedefMesafe = Ortanca(ham); D.MesafeT = t; D.MesafeGecmis.Ekle(D.HedefMesafe.Value);
    }

    /// <summary>Pot gerekli mi: taze sayı okuması varsa son 2 okuma eşik altında; yoksa renk barı 0,6 sn (doğrulanmamışsa 1,2) eşik altında.</summary>
    public static bool PotGerekli(Ayar a, string bar, double t)
    {
        var p = bar == "hp" ? a.Hp : a.Mp; double esik = p.Esik;
        var kb = bar == "hp" ? a.Kalibrasyon.Hp : a.Kalibrasyon.Mp; bool dogru = kb?.Dogrulandi ?? true;
        double renk = bar == "hp" ? D.HpRenk : D.MpRenk;
        if (t - D.SayiZaman[bar] < 1.5)
        {
            if (dogru && renk >= esik + 15) return false;
            var son = D.SonOkuma[bar].Liste(); return son.Count == 2 && son.All(v => v > 0 && v < esik);
        }
        if (renk > 0 && renk < esik)
        {
            if (D.RenkDusuk[bar] == 0) D.RenkDusuk[bar] = t;
            return t - D.RenkDusuk[bar] >= (dogru ? 0.6 : 1.2);
        }
        D.RenkDusuk[bar] = 0; return false;
    }

    /// <summary>açık: hep saldır · kapalı: hep TAB · oto: HP düşmüyorsa 5 dk kapalı.</summary>
    public static bool PortalSaldir(Ayar a) => a.Otohedef.PortalMod switch
    {
        "oto" => D.PortalKapaliT == 0 || Zaman.Simdi - D.PortalKapaliT >= 300,
        "acik" => true, _ => false
    };
    /// <summary>"En uzak hedef" aşıldı mı (0 = sınırsız). Alan sınırına yaklaşınca 15 m. Yalnız taze ve dokunulmamış hedef.</summary>
    public static bool HedefUzak(Ayar a, double t)
    {
        double m = a.Otohedef.MaxMesafe;
        if (a.Alan.Aktif && D.AlanSapma != null && D.AlanSapma > 0.75 * a.Alan.Yaricap) m = Math.Min(m > 0 ? m : 999, 15);
        return m > 0 && D.Hedef && D.HedefMesafe != null && t - D.MesafeT < 1.5 && D.HedefMesafe > m && D.HedefHp >= 99;
    }
    /// <summary>OCR'ın bozduğu adı daha önce görülen en sık benzer adla birleştirir.</summary>
    public static string AdEsle(string ad)
    {
        if (ad.Length < 4) return ad;
        var aday = D.AdSayac.Keys.Select(k => (k, s: Metin.Benzerlik(ad, k))).Where(x => x.s >= 0.72).OrderByDescending(x => x.s).Take(5).Select(x => x.k).ToList();
        var sec = aday.Count > 0 ? aday.OrderByDescending(x => D.AdSayac[x]).ThenByDescending(x => x.Length).First() : ad;
        D.AdSayac.AddOrUpdate(sec, 1, (_, v) => v + 1);
        return Duzelt.TryGetValue(Metin.Katla(sec), out var d) ? d : sec;
    }
    /// <summary>Elle düzeltilen yaratık adları (Ad Sözlüğü): katlanmış okunuş → doğru yazım. ad_duzelt.json'da kalır.</summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Duzelt = DuzeltYukle();
    static System.Collections.Concurrent.ConcurrentDictionary<string, string> DuzeltYukle()
    {
        try { var f = Path.Combine(Ayarlar.Klasor, "ad_duzelt.json"); if (File.Exists(f)) return new(System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f))); } catch { }
        return new();
    }
    public static void DuzeltEkle(string okunus, string dogru)
    {
        var k = Metin.Katla(okunus); if (k.Length < 3) return;
        foreach (var a in D.AdSayac.Keys.Where(x => Metin.Benzerlik(Metin.Katla(x), k) >= 0.78)) Duzelt[Metin.Katla(a)] = dogru;
        Duzelt[k] = dogru;
        try { File.WriteAllText(Path.Combine(Ayarlar.Klasor, "ad_duzelt.json"), System.Text.Json.JsonSerializer.Serialize(Duzelt)); } catch { }
        Vt.Yaz("UPDATE karsilasma SET ad=$1 WHERE ad=$0", okunus, dogru);
    }
    /// <summary>Okunuş kümeleri: {okunuş: temsilci} (en sık okunuş temsilci).</summary>
    public static Dictionary<string, string> AdKumele(IEnumerable<(string ad, int n)> sayac, double esik = 0.78, IDictionary<string, string> duzelt = null)
    {
        var temsil = new List<(string k, string ad)>(); var esle = new Dictionary<string, string>();
        foreach (var (ad, _) in sayac.OrderByDescending(x => x.n))
        {
            var k = Metin.Katla(ad); if (k.Length < 3) continue;
            string en = null; double eo = 0;
            foreach (var (tk, ta) in temsil) { var o = Metin.Benzerlik(k, tk); if (o > eo) { en = ta; eo = o; } }
            if (en != null && eo >= esik) esle[ad] = en; else { temsil.Add((k, ad)); esle[ad] = ad; }
        }
        if (duzelt != null) foreach (var kv in esle.ToList()) if (duzelt.TryGetValue(Metin.Katla(kv.Value), out var d)) esle[kv.Key] = d;
        return esle;
    }

    // ---- Beceri öğrenme (V sayfası) ----
    public record BeceriBilgi(string Ad, double? Bekleme, double Hazirlik, bool? Hedef, bool? Alan, bool Hasar, bool Yakin, double? Menzil, bool Gorunmez, bool Uzak, string Tur);
    public static BeceriBilgi BeceriAyristir(IEnumerable<(string et, string de)> hucreler0, string ad, string etiket, string aciklama)
    {
        var hucreler = hucreler0.ToList();
        double? bek = null, menzil = null; double haz = 0; bool? hedef = null, alan = null; bool hasar = false, yakin = Metin.TrSade(etiket ?? "").Contains("YAKIN");
        foreach (var (et, de) in hucreler)
        {
            var e = Metin.TrSade(et ?? ""); var d = Metin.TrSade(de ?? "");
            if (e.StartsWith("BEKLEME")) bek = Metin.SureOku(de);
            else if (e.StartsWith("HAZIR")) haz = Metin.SureOku(de) ?? 0;
            else if (e.StartsWith("HEDEF")) hedef = d.Contains("GEREKT") || d.Contains("MEZ") ? false : d.Contains("GEREKL") ? true : null;
            else if (e.StartsWith("ALAN")) alan = d.Contains("ALAN") ? true : d.Contains("TEK") ? false : null;
            else if (e.StartsWith("HASAR")) hasar = true;
            else if (e.StartsWith("MENZIL")) { var m = Regex.Match(d, @"\d+(?:[.,]\d+)?"); menzil = m.Success ? double.Parse(m.Value.Replace(",", "."), System.Globalization.CultureInfo.InvariantCulture) : null; }
        }
        var metin = Metin.TrSade(string.Join(" ", ad ?? "", etiket ?? "", aciklama ?? ""));
        bool gor = new[] { "GORUNMEZ", "KAYBOL", "GIZLEN", "SAKLAN" }.Any(metin.Contains);
        var es = Metin.TrSade(etiket ?? "");
        bool uzak = !yakin && ((menzil ?? 0) > 3 || new[] { "UZAK", "BUYU", "MENZIL", "OK " }.Any(es.Contains));
        // Erdem 18 Ara: hedef gerektiren ya da tek hedefli → hedefli (1-2-3); alan etkili → alan (F1-5-4); hasarsız/görünmezlik → pasif (F2).
        int okunan = hucreler.Count(h => new[] { "BEKLEME", "HAZIR", "HEDEF", "ALAN", "HASAR", "MENZIL" }.Any(Metin.TrSade(h.et ?? "").StartsWith));
        bool pasif = (gor && hedef != true) || (!hasar && okunan >= 3);
        string tur = pasif ? "kapali" : hedef == true || alan == false ? "hedefli" : alan == true || hedef == false ? "alan" : hasar ? "alan" : "kapali";
        var bil = Bilinen(Metin.AdDuzelt(ad));
        if (bil is { } bb) return new BeceriBilgi(bb.ad, bek, haz, hedef, alan, hasar, yakin, menzil, gor, uzak, bb.tur);
        return new BeceriBilgi(Metin.AdDuzelt(ad), bek, haz, hedef, alan, hasar, yakin, menzil, gor, uzak, tur);
    }
    /// <summary>Bilgi kutusundan en az bir bilinen etiket (Bekleme/Hazırlık/Hedef/Alan/Hasar/Menzil) okundu mu? Okunmadıysa beceri "pasif" sayılmaz, "bilinmiyor" olur.</summary>
    public static bool BilgiOkundu(IEnumerable<(string et, string de)> hucreler) =>
        hucreler.Any(h => new[] { "BEKLEME", "HAZIR", "HEDEF", "ALAN", "HASAR", "MENZIL" }.Any(Metin.TrSade(h.et ?? "").StartsWith));
    public static Beceri BeceriSatiri(BeceriBilgi b, string tus)
    {
        bool kapali = b.Tur != "hedefli" && b.Tur != "alan";
        return new Beceri
        {
            Aktif = !kapali, Ad = string.IsNullOrEmpty(b.Ad) ? "Beceri" : b.Ad, Tus = tus ?? "",
            Bekleme = b.Bekleme is double cd && cd > 0 ? Math.Round(cd, 1) : 0, Tekrar = b.Bekleme is double cd2 && cd2 > 0 ? Math.Round(Math.Max(1.0, cd2 / 3), 1) : 3.0,
            Cast = Math.Round(Math.Min(3.0, b.Hazirlik + 0.3), 1), Hedef = "hepsi",
            Mesafe = b.Uzak ? (b.Menzil ?? 0) : b.Tur == "alan" ? 3 : 0, Dovus = b.Tur == "alan" && !b.Uzak
        };
    }
    /// <summary>Beceri çubuğu yuva merkezleri (pencere genişliğine oran), y oranı ve yarıçap oranı.</summary>
    public static readonly Dictionary<string, double> YUVA = new()
    {
        ["r"] = .3038, ["q"] = .3273, ["e"] = .3507, ["1"] = .3830, ["2"] = .4059, ["3"] = .4294, ["4"] = .4523, ["5"] = .4752,
        ["F1"] = .5472, ["F2"] = .5706, ["F3"] = .5941, ["F4"] = .6175, ["F5"] = .6410
    };
    public const double YUVA_Y = .916, YUVA_BOY = .0105;
    public static readonly string[] BECERI_YUVALAR = { "1", "2", "3", "4", "5", "F1", "F2", "F3" };
    /// <summary>Yuva bölgeleri (Erdem 18 Ara): hedefli 1-2-3, alan F1-5-4, pasif F2. Bölge dolarsa F3, sonra öteki bölgelerin boş yuvaları. F4-F5 iksir.</summary>
    public static readonly Dictionary<string, string[]> BOLGE = new() { ["hedefli"] = new[] { "1", "2", "3" }, ["alan"] = new[] { "F1", "5", "4" }, ["kapali"] = new[] { "F2" } };
    static readonly Dictionary<string, string[]> TASMA = new()
    {
        ["hedefli"] = new[] { "F3", "4", "5", "F1", "F2" }, ["alan"] = new[] { "F3", "3", "2", "1", "F2" }, ["kapali"] = new[] { "F3", "F1", "5", "4", "3", "2", "1" }
    };
    /// <summary>Rotasyon (tablo) sırası: 1, 2, 3, F1, 5, 4, F2, F3.</summary>
    public static readonly string[] TABLO_SIRA = { "1", "2", "3", "F1", "5", "4", "F2", "F3" };
    /// <summary>[(kart_no, tuş)]. Bar yok sayılır, düzen her öğrenmede baştan kurulur; beceriler kart sırasıyla bölgelerine dizilir. "bilinmiyor" bara konmaz.</summary>
    public static List<(int kart, string tus)> YuvaPlani(IList<BeceriBilgi> bl)
    {
        var serbest = BECERI_YUVALAR.ToList(); var plan = new List<(int, string)>(); var kalan = new List<int>();
        foreach (var tur in new[] { "hedefli", "alan", "kapali" })
            for (int i = 0; i < bl.Count; i++)
            {
                if (bl[i].Tur != tur) continue;
                var k = BOLGE[tur].FirstOrDefault(serbest.Contains); if (k == null) { kalan.Add(i); continue; }
                plan.Add((i, k)); serbest.Remove(k);
            }
        foreach (var i in kalan) { var k = TASMA[bl[i].Tur].FirstOrDefault(serbest.Contains); if (k != null) { plan.Add((i, k)); serbest.Remove(k); } }
        return plan;
    }
    /// <summary>Bilinen beceriler (oyun bilgisi, misarehber 14 Ara): okunan ad bunlardan birine çok benziyorsa doğru yazımı ve türü kullanılır.
    /// Ekranda okunan bekleme/hazırlık değişmez. Bilinmeyen (başka sınıf) beceriler yalnız ekrandan okunur.</summary>
    public static readonly (string ad, string tur)[] BILINEN =
    {
        ("Ölüm Sarmalı", "alan"), ("Hayalet Darbe", "alan"), ("Gölge Akını", "hedefli"), ("Gölgede Kaybol", "kapali"),
        ("Gölge Yükselişi", "hedefli"), ("Hançer Girdabı", "alan"), ("Geri Adım", "hedefli")
    };
    public static (string ad, string tur)? Bilinen(string okunan)
    {
        var k = Metin.Katla(Metin.TrSade(okunan ?? "")); if (k.Length < 4) return null;
        (string, string)? en = null; double eb = 0, ik = 0;
        foreach (var b in BILINEN) { var r = Metin.Benzerlik(k, Metin.Katla(Metin.TrSade(b.ad))); if (r > eb) { ik = eb; eb = r; en = b; } else if (r > ik) ik = r; }
        return eb >= 0.75 && eb - ik >= 0.08 ? en : null;
    }
}

/// <summary>Sesli uyarılar: gömülü wav'lar (sesler.json: metin→dosya), yoksa bip. Aynı söz 5 sn içinde tekrarlanmaz.</summary>
public static class Ses
{
    static Dictionary<string, string> harita; static readonly Dictionary<string, double> son = new(); static readonly object k = new();
    static void Yukle()
    {
        if (harita != null) return;
        harita = new();
        try
        {
            using var s = typeof(Ses).Assembly.GetManifestResourceStream("sesler.sesler.json");
            if (s != null) harita = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? new();
        }
        catch { }
    }
    public static bool Var(string metin) { Yukle(); return harita.ContainsKey(metin); }
    public static void Soyle(string metin, int hz = 900, double tekrar = 5)
    {
        Gunluk.Yaz("🔊 " + metin);
        if (!Ayarlar.A.Arayuz.Ses || P.I == null) return;
        lock (k) { if (son.TryGetValue(metin, out var t) && Zaman.Simdi - t < tekrar) return; son[metin] = Zaman.Simdi; }
        Yukle();
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                if (harita.TryGetValue(metin, out var f))
                {
                    using var s = typeof(Ses).Assembly.GetManifestResourceStream("sesler." + f);
                    if (s != null) { var ms = new MemoryStream(); s.CopyTo(ms); P.I.SesCal(ms.ToArray()); return; }
                }
                P.I.Bip(hz, 200);
            }
            catch { }
        });
    }
}
