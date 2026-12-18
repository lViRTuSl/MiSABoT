namespace MiSABoT;

/// <summary>Telefondan (ntfy) ya da arayüzden gelen komutlar. Eski Android uygulamasının tüm düğmeleri burada.</summary>
public partial class Motor
{
    public static readonly string[] ANAHTARLAR = { "hp_pot", "mp_pot", "rot", "buff_aktif", "oto", "alan", "baglan", "olunce_durdur", "gozlem_modu", "oyun_yard" };
    public const string YARDIM = "Komutlar: baslat, dur, durum, istat, ekran, merkez, yeniden, ac/kapat <hp_pot|mp_pot|rot|buff_aktif|oto|alan|baglan|olunce_durdur|gozlem_modu|oyun_yard>, portal kapali|acik|oto, koymod kapali|durdur|don, oyuny kapali|oto|acik, beceri ogren, beceri profil kendi|otomatik, guncelleme acik|kapali|kontrol, rapor, sor <soru> (Gemini)";
    /// <summary>Arayüz istatistik grafiğini PNG olarak verir (Windows tarafı doldurur).</summary>
    public Func<byte[]> IstatResim;
    public event Action Degisti;

    public bool AnahtarOku(string k) => k switch
    {
        "hp_pot" => a.Hp.Aktif, "mp_pot" => a.Mp.Aktif, "rot" => a.Rotasyon.Aktif, "buff_aktif" => a.BuffAktif, "oto" => a.Otohedef.Aktif, "alan" => a.Alan.Aktif,
        "baglan" => a.Arayuz.YenidenBaglan, "olunce_durdur" => a.OlunceDurdur, "gozlem_modu" => a.GozlemModu, "oyun_yard" => a.OyunYard, _ => false
    };

    public string AnahtarYaz(string k, bool v)
    {
        switch (k)
        {
            case "hp_pot": a.Hp.Aktif = v; break; case "mp_pot": a.Mp.Aktif = v; break; case "rot": a.Rotasyon.Aktif = v; break; case "buff_aktif": a.BuffAktif = v; break;
            case "oto": a.Otohedef.Aktif = v; break; case "baglan": a.Arayuz.YenidenBaglan = v; break; case "olunce_durdur": a.OlunceDurdur = v; break;
            case "gozlem_modu": a.GozlemModu = v; break; case "oyun_yard": a.OyunYard = v; break;
            case "alan":
                if (v && (a.Alan.Dugme == null || !File.Exists(Yol("alan_mini.png")) || !File.Exists(Yol("alan_harita.png")))) return "alan merkezi öğretilmemiş: oyunda alanın ortasında F12";
                a.Alan.Aktif = v; break;
            default: return $"bilinmeyen anahtar: {k}";
        }
        Ayarlar.Kaydet(); Degisti?.Invoke(); return $"{k} {(v ? "açıldı" : "kapatıldı")}";
    }

    /// <summary>Komutu uygular, sonucu döndürür; uzaktan geldiyse sonucu telefona da yollar.</summary>
    public string Komut(string satir, bool uzak)
    {
        satir = (satir ?? "").Trim().TrimStart('/'); if (satir == "") return "";
        var p = satir.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries); var k = Metin.TrSade(p[0]).ToLowerInvariant(); var d = p.Length > 1 ? Metin.TrSade(p[1]).ToLowerInvariant().Trim() : "";
        if (uzak) { Vt.Olay("uzak", $"{k} {d}".Trim()); Ses.Soyle("Telefondan komut geldi.", 900, 5); }
        string sonuc;
        satirHam = p.Length > 1 ? p[1] : ""; try { sonuc = Uygula(k, d); } catch (Exception e) { Hata("komut", e); sonuc = $"hata: {e.GetType().Name}"; }
        if (uzak && k is not ("ekran" or "istat")) Uzak.Bildir($"/{k}{(d != "" ? " " + d : "")} → {sonuc}", "speech_balloon");
        Degisti?.Invoke(); return sonuc;
    }

    string satirHam = "";
    string Uygula(string k, string d)
    {
        switch (k)
        {
            case "baslat": AcKapa(true); return "başlatıldı";
            case "dur": AcKapa(false); return "durduruldu";
            case "ac": case "kapat": return AnahtarYaz(d, k == "ac");
            case "portal": if (d is not ("kapali" or "acik" or "oto")) return "kullanım: portal kapali|acik|oto"; a.Otohedef.PortalMod = d; Ayarlar.Kaydet(); return $"portal: {d}";
            case "koymod": if (d is not ("kapali" or "durdur" or "don")) return "kullanım: koymod kapali|durdur|don"; a.KoyMod = d; Ayarlar.Kaydet(); return $"köy modu: {d}";
            case "oyuny":
                if (d is not ("kapali" or "oto" or "acik")) return "kullanım: oyuny kapali|oto|acik";
                a.OyunYard = d != "kapali"; if (d != "kapali") a.OyunYardMod = d; Ayarlar.Kaydet(); return $"OyunY: {d}";
            case "beceri":
                if (d is "ogren") return BeceriOgren() ? "beceri öğrenme başladı (oyunda V sayfası açılacak; bitince bildirim gelir)" : "başka bir öğrenme/kalibrasyon sürüyor";
                if (d.StartsWith("profil ")) return ProfilSec(d[7..].Trim());
                return "kullanım: beceri ogren | beceri profil kendi|otomatik";
            case "guncelleme":
                if (d == "kontrol") { new Thread(() => Guncelleme.Kontrol(true)) { IsBackground = true }.Start(); return "güncelleme şimdi kontrol ediliyor"; }
                if (d is not ("acik" or "kapali")) return "kullanım: guncelleme acik|kapali|kontrol";
                a.Guncelleme.Otomatik = d == "acik"; Ayarlar.Kaydet(); return d == "acik" ? "otomatik güncelleme açıldı" : "otomatik güncelleme kapatıldı (bu sürümde kalır)";
            case "merkez":
                if (a.Alan.Dugme == null || !File.Exists(Yol("alan_harita.png"))) return "alan merkezi öğretilmemiş";
                if (D.Donus) return "zaten dönüyor";
                new Thread(() => Donus("uzak")) { IsBackground = true }.Start(); return "merkeze dönülüyor";
            case "ekran":
                if (D.Rect == null) return "oyun penceresi yok";
                var g = Yakala(D.Rect); if (g.G > 1920) g = g.Boyutla(1920, g.Y * 1920 / g.G);
                return Uzak.Resim(Png.Kodla(g), "ekran.png", $"Ekran {DateTime.Now:HH:mm:ss}") ? "ekran görüntüsü gönderildi" : "ekran gönderilemedi: " + Uzak.SonHata;
            case "istat":
                var o = IstatOzet(); var bu = o?["bu"] as Dictionary<string, object>;
                var m = bu == null ? "Henüz istatistik yok." : $"Bugün {bu["dk"]} dk · {bu["ol"]} öldürme ({bu["ol_sa"]}/sa) · TP %{bu["tp_kaz"]} ({bu["tp_sa"]}/sa) · {bu["don"]} dönüş · {bu["kop"]} kopma";
                var png = IstatResim?.Invoke(); if (png != null) Uzak.Resim(png, "istat.png", m); else Uzak.Bildir(m, "bar_chart");
                return m;
            case "yeniden": Istek.Enqueue("yeniden"); return "MiSABoT yeniden başlatılıyor";
            case "rapor": return "rapor masaüstüne kondu: " + Path.GetFileName(RaporPaketi());
            case "durum":
                var j = Durum(); return $"{((bool)j["acik"] ? "ÇALIŞIYOR" : "DURDU")} · Sv{j["sv"]} · HP %{j["hp"]} · {j["tp"]} · {j["oldurme"]} öldürme" + ((string)j["durma"] != "" ? $" · {j["durma"]}" : "");
            case "sor":
                if (!Gemini.Hazir) return "Gemini kapalı: anahtarı uygulamada Telefon sekmesine girin";
                byte[] ek = D.Rect != null ? Png.Kodla(Yakala(D.Rect)) : null;
                return Gemini.Sor((d == "" ? "Bu Misa Online ekranında ne oluyor? Bot takılmış olabilir mi, neden?" : satirHam) + "\nDurum: " + SaglikMetni(), ek) ?? "Gemini cevap vermedi";
            case "yardim": case "help": return YARDIM;
            default: return $"bilinmeyen komut: {k}. {YARDIM}";
        }
    }
}
