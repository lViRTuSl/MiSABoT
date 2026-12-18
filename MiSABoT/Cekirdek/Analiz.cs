using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace MiSABoT;

/// <summary>Botun topladığı verinin (özet, alan ölçümleri, ağ dinleme, olaylar, hatalar, ayarlar) Gemini'ye verilip yorumlatılması.
/// Gerçek ince ayar (eğitim) yapılmaz: her analizde önceki analizlerden kalan kısa "öğrenilen bilgiler" de bağlam olarak gönderilir,
/// böylece model botu tanıdıkça yorumları birikir. Ham veri değil özet gönderilir (az token).
/// Bulgular gemini/ klasörüne rapor olarak yazılır; ayar önerileri yalnız izinli ayarlara ve sınırlı aralıkta uygulanabilir.</summary>
public static class Analiz
{
    public class Oneri { [JsonPropertyName("yol")] public string Yol { get; set; } [JsonPropertyName("deger")] public double Deger { get; set; } }
    public class Bulgu
    {
        [JsonPropertyName("baslik")] public string Baslik { get; set; } = ""; [JsonPropertyName("aciklama")] public string Aciklama { get; set; } = "";
        [JsonPropertyName("onem")] public int Onem { get; set; } = 1; [JsonPropertyName("tur")] public string Tur { get; set; } = "bilgi";
        [JsonPropertyName("ayar")] public Oneri Ayar { get; set; } [JsonIgnore] public bool Uygulandi;
        public override string ToString() => $"[{(Onem >= 3 ? "!" : Onem == 2 ? "•" : "·")}] {Baslik}" + (Ayar != null ? $"  → {Ayar.Yol}={Ayar.Deger:0.##}" + (Uygulandi ? " (uygulandı)" : "") : "");
    }
    public class Sonuc { [JsonPropertyName("ozet")] public string Ozet { get; set; } = ""; [JsonPropertyName("bulgular")] public List<Bulgu> Bulgular { get; set; } = new(); [JsonPropertyName("bilgi")] public List<string> Bilgi { get; set; } = new(); }

    /// <summary>Gemini'nin değiştirebileceği ayarlar ve izinli aralıkları.</summary>
    public static readonly Dictionary<string, (double min, double max, string aciklama)> IZINLI = new()
    {
        ["Hp.Esik"] = (20, 85, "can iksiri içme eşiği %"), ["Mp.Esik"] = (5, 70, "mana iksiri eşiği %"), ["TusAraligi"] = (0.3, 3, "iki beceri tuşu arası en az sn"),
        ["Alan.Yaricap"] = (20, 95, "alan sınırı, mini harita yarı boyunun %'si"), ["Otohedef.TakilmaSn"] = (2, 15, "hedefe vuramazsa takıldı sayma sn"),
        ["Otohedef.AtilmaAralik"] = (3, 30, "atılma becerisi en az aralık sn"), ["Otohedef.KorSure"] = (2, 20, "hedef okunamazken kör saldırı sn"),
    };

    public static Sonuc Son; public static string SonDosya; public static volatile bool Calisiyor;
    static string Kok => Path.Combine(Ayarlar.Klasor, "gemini");
    static string BilgiYol => Path.Combine(Ayarlar.Klasor, "gemini_bilgi.json");

    public static List<string> Bilgiler() { try { return File.Exists(BilgiYol) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(BilgiYol)) ?? new() : new(); } catch { return new(); } }

    static string SonSatirlar(string dosya, int n, Func<string, bool> suz = null)
    {
        var f = Path.Combine(Ayarlar.Klasor, dosya); if (!File.Exists(f)) return "";
        try { using var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); using var r = new StreamReader(fs); var l = r.ReadToEnd().Split('\n').Select(x => x.TrimEnd()).Where(x => x != "" && (suz == null || suz(x))).ToList(); return string.Join("\n", l.Skip(Math.Max(0, l.Count - n))); }
        catch { return ""; }
    }

    /// <summary>Gemini'ye gidecek özet paket (birkaç KB).</summary>
    public static string Paket()
    {
        var a = Ayarlar.A; var sb = new StringBuilder();
        sb.AppendLine($"Sürüm {Guncelleme.Surum}, {DateTime.Now:yyyy-MM-dd HH:mm}. Sınıf: Ninja. Bot ekranı okur (OCR, şablon eşleştirme), tuş gönderir; ağ trafiğini yalnız pasif dinler.");
        var oz = SonSatirlar("misabot_ozet.md", 60); if (oz != "") sb.AppendLine("\n## Bot özeti\n" + oz);
        // alan ölçümleri
        var ao = SonSatirlar("alan_olcum.txt", 900).Split('\n').Where(x => x.Length > 9).ToList();
        if (ao.Count > 0)
        {
            int okunan = ao.Count(x => x.Contains("skor=")), dis = ao.Count(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"disari=[1-9]"));
            var sap = ao.Select(x => System.Text.RegularExpressions.Regex.Match(x, @"^\S+ %(\d+)")).Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).ToList();
            sb.AppendLine($"\n## Alan (merkezden sapma, mini harita yarı boyunun %'si; sınır %{a.Alan.Yaricap:0}, alan {(a.Alan.Aktif ? "açık" : "kapalı")})");
            sb.AppendLine($"- {ao.Count} ölçüm, {okunan} okundu, {ao.Count - okunan} okunamadı, {dis} kez sınır dışında okundu; ortalama sapma %{(sap.Count > 0 ? sap.Average() : 0):0}, en çok %{(sap.Count > 0 ? sap.Max() : 0)}");
        }
        // ağ
        sb.AppendLine($"\n## Ağ (pasif dinleme)\n- durum {AgDestek.Durum}, gecikme {(AgDestek.Gecikme >= 0 ? AgDestek.Gecikme.ToString("0") + " ms" : "?")}, kayıp %{AgDestek.Kayip:0.0}, harita '{AgDestek.Harita}', kopuk {AgDestek.Kopuk}");
        // olaylar
        try
        {
            var bas = Zaman.Unix - 86400;
            var ol = Vt.Sorgu("SELECT tur, deger, COUNT(*) n FROM olay WHERE t>$0 AND tur NOT IN ('tus','anlik') GROUP BY tur, deger ORDER BY n DESC LIMIT 40", bas);
            if (ol.Count > 0) { sb.AppendLine("\n## Son 24 saat olaylar (tür, değer, adet)"); foreach (var r in ol) sb.AppendLine($"- {r[0]} | {Kis(r[1]?.ToString(), 60)} | {r[2]}"); }
            var ka = Vt.Sorgu("SELECT ad, COUNT(*), AVG(sure), AVG(oldu), AVG(alinan) FROM karsilasma WHERE bas>$0 GROUP BY ad ORDER BY COUNT(*) DESC LIMIT 12", bas);
            if (ka.Count > 0) { sb.AppendLine("\n## Karşılaşmalar (yaratık, adet, ort sn, öldürme oranı, alınan hasar %)"); foreach (var r in ka) sb.AppendLine($"- {r[0]} | {r[1]} | {Vt.Sayi(r[2]):0.0} | {Vt.Sayi(r[3]):0.00} | {Vt.Sayi(r[4]):0.0}"); }
        }
        catch (Exception e) { sb.AppendLine("(veritabanı okunamadı: " + e.Message + ")"); }
        // hatalar ve önemli günlük satırları
        var ha = SonSatirlar("hatalar.txt", 400, x => !x.TrimStart().StartsWith("konum:") && !x.TrimStart().StartsWith("at "));
        if (ha != "") { sb.AppendLine("\n## Hatalar (adet)"); foreach (var g in ha.Split('\n').Select(x => Kis(System.Text.RegularExpressions.Regex.Replace(x, @"^[\d\-: .]+", ""), 120)).GroupBy(x => x).OrderByDescending(g => g.Count()).Take(10)) sb.AppendLine($"- {g.Count()} × {g.Key}"); }
        var gu = SonSatirlar("gunluk.txt", 40, x => !x.Contains("Bar genişliği") && !x.Contains("🔊"));
        if (gu != "") sb.AppendLine("\n## Son günlük satırları\n" + gu);
        // ayarlar
        sb.AppendLine("\n## Ayarlar");
        sb.AppendLine($"- Hp.Esik {a.Hp.Esik:0}, Mp.Esik {a.Mp.Esik:0}, TusAraligi {a.TusAraligi:0.##}, Alan.Yaricap {a.Alan.Yaricap:0}, Otohedef: TakilmaSn {a.Otohedef.TakilmaSn:0.#}, AtilmaAralik {a.Otohedef.AtilmaAralik:0.#}, KorSure {a.Otohedef.KorSure:0.#}");
        foreach (var b in a.Rotasyon.Beceriler.Where(b => b.Aktif)) sb.AppendLine($"- beceri {b.Tus}: {b.Ad}, bekleme {b.Bekleme:0.#} sn, tekrar {b.Tekrar:0.#} sn, hedef {b.Hedef}");
        return sb.ToString();
    }
    static string Kis(string s, int n) => s == null ? "" : s.Length > n ? s.Substring(0, n) : s;

    public static string Istem(string paket, List<string> bilgi)
    {
        var izin = string.Join("; ", IZINLI.Select(k => $"{k.Key} ({k.Value.aciklama}, {k.Value.min}-{k.Value.max})"));
        return "Sen Misa Online (MMORPG) için yazılmış MiSABoT adlı ekran okuyan oyun asistanının veri analistisin. Aşağıda botun son verilerinin özeti var.\n" +
            "Görevin: botun çalışmasındaki anlamlı örüntüleri, sorunları ve iyileştirmeleri bulmak (okuma hataları, takılmalar, gereksiz alan dönüşleri, verim, iksir/beceri kullanımı, ağ sorunları).\n" +
            "Kurallar: Türkçe yaz. Yalnız veride gördüğüne dayan, tahmini 'olası' diye belirt. Oyun kurallarını çiğneyen, bellek okuma, paket gönderme ya da hile öner­me.\n" +
            $"Ayar önerisi yalnız şu ayarlar için ve aralık içinde verilebilir: {izin}. Emin değilsen ayar önerme.\n" +
            "'bilgi' listesine sonraki analizlerde işine yarayacak, kalıcı, kısa (en çok 15 kelime) gerçekleri yaz; önceki bilgilerden hâlâ doğru olanları tekrar yazma.\n" +
            "Yalnız şu JSON'u döndür: {\"ozet\":\"2-3 cümle\",\"bulgular\":[{\"baslik\":\"kısa\",\"aciklama\":\"1-2 cümle, neye dayandığı\",\"onem\":1-3,\"tur\":\"bilgi|uyari|oneri\",\"ayar\":{\"yol\":\"Hp.Esik\",\"deger\":45} ya da null}],\"bilgi\":[\"...\"]}. En çok 8 bulgu.\n\n" +
            (bilgi.Count > 0 ? "## Önceki analizlerden öğrenilenler\n- " + string.Join("\n- ", bilgi) + "\n\n" : "") + paket;
    }

    public static Sonuc Coz(string yanit)
    {
        if (string.IsNullOrWhiteSpace(yanit)) return null;
        var s = yanit.Trim(); int i = s.IndexOf('{'), j = s.LastIndexOf('}'); if (i < 0 || j <= i) return null;
        try { var r = JsonSerializer.Deserialize<Sonuc>(s.Substring(i, j - i + 1)); if (r == null) return null; r.Bulgular ??= new(); r.Bilgi ??= new(); r.Bulgular = r.Bulgular.Where(b => b != null && !string.IsNullOrWhiteSpace(b.Baslik)).Take(8).ToList(); foreach (var b in r.Bulgular) b.Onem = Math.Max(1, Math.Min(3, b.Onem)); return r; }
        catch { return null; }
    }

    /// <summary>Analizi çalıştırır, raporu yazar, bilgileri biriktirir, izinliyse önerileri uygular. Dönen metin kullanıcıya gösterilir.</summary>
    public static string Calistir(string neden = "zamanli")
    {
        if (string.IsNullOrWhiteSpace(Ayarlar.A.Gemini.Anahtar)) return "Gemini anahtarı girilmemiş.";
        if (Calisiyor) return "Analiz zaten sürüyor."; Calisiyor = true;
        try
        {
            var bilgi = Bilgiler(); var paket = Paket();
            var yanit = Gemini.Uret(Istem(paket, bilgi), azamiToken: 4096, json: true);
            Ayarlar.A.Gemini.SonAnaliz = Zaman.Unix; Ayarlar.Kaydet();
            if (yanit == null) { Gunluk.Yaz("Gemini analizi yapılamadı: " + Gemini.SonHata); return "Gemini yanıt vermedi: " + Gemini.SonHata; }
            var r = Coz(yanit); if (r == null) { Gunluk.Yaz("Gemini analizi okunamadı"); Yaz(null, yanit, paket); return "Gemini yanıtı okunamadı (gemini klasörüne yazıldı)."; }
            foreach (var b in r.Bulgular.Where(b => b.Ayar != null)) { if (!IZINLI.ContainsKey(b.Ayar.Yol ?? "")) b.Ayar = null; else if (Ayarlar.A.Gemini.OtoUygula) Uygula(b); }
            var yeni = bilgi.Concat(r.Bilgi.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => Kis(x.Trim(), 160))).Distinct().ToList();
            File.WriteAllText(BilgiYol, JsonSerializer.Serialize(yeni.Skip(Math.Max(0, yeni.Count - 60)).ToList(), new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            Son = r; Yaz(r, yanit, paket);
            Vt.Olay("gemini", $"analiz {r.Bulgular.Count} bulgu ({neden})");
            var onemli = r.Bulgular.Where(b => b.Onem >= 3).ToList();
            Gunluk.Yaz($"Gemini analizi ({Gemini.Kullanilan}): {r.Bulgular.Count} bulgu" + (onemli.Count > 0 ? " · " + string.Join("; ", onemli.Select(b => b.Baslik)) : ""));
            if (onemli.Count > 0) try { Uzak.Bildir("Gemini: " + string.Join("\n", onemli.Select(b => b.Baslik + " — " + b.Aciklama)), "mag"); } catch { }
            return r.Ozet;
        }
        catch (Exception e) { Gunluk.Yaz("Gemini analizi: " + e.Message); return "Analiz hatası: " + e.Message; }
        finally { Calisiyor = false; }
    }

    static void Yaz(Sonuc r, string ham, string paket)
    {
        try
        {
            Directory.CreateDirectory(Kok); var ad = "analiz_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            foreach (var e in new DirectoryInfo(Kok).GetFiles("analiz_*").OrderByDescending(x => x.Name).Skip(60)) e.Delete();
            var sb = new StringBuilder($"# Gemini analizi — {DateTime.Now:yyyy-MM-dd HH:mm} — model {Gemini.Kullanilan}\n\n");
            if (r != null)
            {
                sb.AppendLine(r.Ozet + "\n");
                foreach (var b in r.Bulgular.OrderByDescending(b => b.Onem)) sb.AppendLine($"- **{b.Baslik}** ({b.Tur}, önem {b.Onem}): {b.Aciklama}" + (b.Ayar != null ? $" → öneri {b.Ayar.Yol} = {b.Ayar.Deger:0.##}" + (b.Uygulandi ? " (uygulandı)" : "") : ""));
                if (r.Bilgi.Count > 0) sb.AppendLine("\n## Yeni öğrenilenler\n- " + string.Join("\n- ", r.Bilgi));
            }
            else sb.AppendLine("Yanıt çözülemedi:\n\n" + ham);
            sb.AppendLine($"\n<details><summary>Gönderilen özet ({paket.Length} karakter)</summary>\n\n```\n{paket}\n```\n</details>");
            SonDosya = Path.Combine(Kok, ad + ".md"); File.WriteAllText(SonDosya, sb.ToString());
            File.WriteAllText(Path.Combine(Ayarlar.Klasor, "gemini_son.md"), sb.ToString());
        }
        catch { }
    }

    /// <summary>İzinli bir ayar önerisini aralığa sıkıştırıp uygular.</summary>
    public static string Uygula(Bulgu b)
    {
        if (b?.Ayar == null || !IZINLI.TryGetValue(b.Ayar.Yol ?? "", out var iz)) return "Bu öneri uygulanamaz.";
        double v = Math.Max(iz.min, Math.Min(iz.max, b.Ayar.Deger));
        object hedef = Ayarlar.A; var parca = b.Ayar.Yol.Split('.');
        for (int i = 0; i < parca.Length - 1; i++) hedef = hedef.GetType().GetProperty(parca[i])?.GetValue(hedef); if (hedef == null) return "Ayar bulunamadı.";
        var p = hedef.GetType().GetProperty(parca[^1], BindingFlags.Public | BindingFlags.Instance); if (p == null || p.PropertyType != typeof(double)) return "Ayar bulunamadı.";
        var eski = (double)p.GetValue(hedef); p.SetValue(hedef, v); Ayarlar.Kaydet(); b.Uygulandi = true;
        Gunluk.Yaz($"Gemini önerisi uygulandı: {b.Ayar.Yol} {eski:0.##} → {v:0.##}"); Vt.Olay("gemini", $"uygula {b.Ayar.Yol} {eski:0.##}->{v:0.##}");
        return $"{b.Ayar.Yol}: {eski:0.##} → {v:0.##}";
    }

    /// <summary>Zamanlı analiz: Gemini açıksa ve son analizden AnalizDk geçtiyse, bot en az 10 dk çalıştıysa.</summary>
    public static void Zamanla(double calismaSn)
    {
        var g = Ayarlar.A.Gemini; if (!Gemini.Hazir || g.AnalizDk <= 0 || Calisiyor) return;
        if (Zaman.Unix - g.SonAnaliz < g.AnalizDk * 60 || calismaSn < 600) return;
        new Thread(() => Calistir()) { IsBackground = true, Name = "gemini" }.Start();
    }
}
