using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace MiSABoT;

[TypeConverter(typeof(ExpandableObjectConverter))] public class PotAyar { public string Tus { get; set; } = "F5"; public double Esik { get; set; } = 60; public double Bekleme { get; set; } = 1.0; public bool Aktif { get; set; } = true; }
public class Buff { public bool Aktif { get; set; } = true; public string Ad { get; set; } = ""; public string Tus { get; set; } = ""; public double Sure { get; set; } = 60; public double Erken { get; set; } = 3; public string Mod { get; set; } = "her_zaman"; [JsonIgnore] public double Son; }
public class Beceri
{
    public bool Aktif { get; set; } = true; public string Ad { get; set; } = ""; public string Tus { get; set; } = "";
    public double Bekleme { get; set; } public double Tekrar { get; set; } public double Cast { get; set; } public string Hedef { get; set; } = "hepsi"; public double Mesafe { get; set; } = 5; public bool Dovus { get; set; }
    [JsonIgnore] public double Son;
}
public class SurekliTus { public bool Aktif { get; set; } = true; public string Ad { get; set; } = ""; public string Tus { get; set; } = ""; public double Aralik { get; set; } = 1.0; public string Kosul { get; set; } = "her_zaman"; public bool Parilti { get; set; } [JsonIgnore] public double Son; }
public class Rotasyon { public bool Aktif { get; set; } = true; public double MinHp { get; set; } public List<Beceri> Beceriler { get; set; } = new(); }
[TypeConverter(typeof(ExpandableObjectConverter))] public class OtoHedef
{
    public bool Aktif { get; set; } = true; public string HedefTus { get; set; } = "z"; public string DegistirTus { get; set; } = "TAB"; public string YaklasTus { get; set; } = "r";
    public double BeceriMesafe { get; set; } = 5; public string AtilmaTus { get; set; } = "q"; public double AtilmaMesafe { get; set; } = 10; public double AtilmaAralik { get; set; } = 8;
    public string PortalMod { get; set; } = "kapali"; public bool KorSaldiri { get; set; } = true; public double KorSure { get; set; } = 6; public double TakilmaSn { get; set; } = 4;
    public double AramaAralik { get; set; } = 1; public bool OyuncuyaSaldirma { get; set; } = true; public double MaxMesafe { get; set; }
}
[TypeConverter(typeof(ExpandableObjectConverter))] public class OcrAyar { public double HedefAralik { get; set; } = 0.25; public double TpAralik { get; set; } = 1.0; public double OyuncuAralik { get; set; } = 0.5; }
[TypeConverter(typeof(ExpandableObjectConverter))] public class COkuma { public bool Aktif { get; set; } = true; public string Tus { get; set; } = "c"; public double AralikDk { get; set; } = 5; public double BosSn { get; set; } = 30; }
[TypeConverter(typeof(ExpandableObjectConverter))] public class ArayuzAyar { public bool TepsiyeKucult { get; set; } = true; public bool GizliBasla { get; set; } public bool Ses { get; set; } = true; public bool YenidenBaglan { get; set; } = true; }
[TypeConverter(typeof(ExpandableObjectConverter))] public class GuncellemeAyar { public bool Otomatik { get; set; } = true; }
[TypeConverter(typeof(ExpandableObjectConverter))] public class AlanAyar
{
    public bool Aktif { get; set; } public double Yaricap { get; set; } = 50; public string HaritaTus { get; set; } = "m"; public string BinekTus { get; set; } = "h"; public string OgretTus { get; set; } = "F12";
    public double[] Dugme { get; set; } public int[] MiniBoyut { get; set; } public bool MiniEnBuyuk { get; set; }
}
[TypeConverter(typeof(ExpandableObjectConverter))] public class PanelAyar { public bool Aktif { get; set; } = true; public int X { get; set; } = 20; public int Y { get; set; } = 260; public double Saydamlik { get; set; } = 0.8; }
public class BarKalib { public int Sol { get; set; } public int Sag { get; set; } public int Y { get; set; } public int[] Renk { get; set; } public bool Dogrulandi { get; set; } }
public class SlotKalib { public double[] Alan { get; set; } public double Ref { get; set; } public double Esik { get; set; } = 25; }
public class Kalibrasyon
{
    public BarKalib Hp { get; set; } public BarKalib Mp { get; set; }
    public Dictionary<string, double[]> Alanlar { get; set; } = new();
    public Dictionary<string, SlotKalib> Slot { get; set; } = new();
    public int[] PencereBoyut { get; set; }
}
public class UzakAyar { public bool Aktif { get; set; } = true; public string Konu { get; set; } = ""; public string Sunucu { get; set; } = "https://ntfy.sh"; public bool Bildirim { get; set; } = true; }
public class TeshisAyar { public bool Aktif { get; set; } = true; public string Depo { get; set; } = "lViRTuSl/MiSABoT"; public string Dal { get; set; } = "teshis"; public string Anahtar { get; set; } = ""; }
public class GeminiAyar
{
    public bool Aktif { get; set; } public string Anahtar { get; set; } = ""; public string Model { get; set; } = "otomatik";
    public List<string> Modeller { get; set; } = new(); public double ModelT { get; set; } public string Kullanilan { get; set; } = "";
    public double AnalizDk { get; set; } = 60; public bool OtoUygula { get; set; } public double SonAnaliz { get; set; }
}

public class Ayar
{
    [Category("Genel"), Description("Oyun penceresinin başlığında geçen yazı.")] [DisplayName("Oyun pencere başlığı")] public string PencereBasligi { get; set; } = "Misa Online";
    [Category("Genel"), Description("İki beceri tuşu arasındaki en az süre (sn).")] [DisplayName("Tuşlar arası süre (sn)")] public double TusAraligi { get; set; } = 1.0;
    [Category("Genel")] [DisplayName("Renk toleransı")] public double RenkToleransi { get; set; } = 45;
    [Category("Pot")] [DisplayName("HP pot")] public PotAyar Hp { get; set; } = new();
    [Category("Pot")] [DisplayName("MP pot")] public PotAyar Mp { get; set; } = new() { Tus = "F4", Esik = 20 };
    [Category("Pot"), Description("HP ve MP aynı anda gerekirse iki tuşa birlikte bas.")] [DisplayName("HP ve MP pot birlikte")] public bool PotBirlikte { get; set; } = true;
    [Browsable(false)] [DisplayName("Bufflar")] public List<Buff> Buffler { get; set; } = new();
    [Browsable(false)] [DisplayName("Rotasyon")] public Rotasyon Rotasyon { get; set; } = new();
    [Browsable(false)] [DisplayName("Sürekli tuşlar")] public List<SurekliTus> Surekli { get; set; } = new();
    [Category("Savaş")] [DisplayName("Otomatik hedef")] public OtoHedef Otohedef { get; set; } = new();
    [Category("Okuma")] [DisplayName("Yazı okuma (OCR)")] public OcrAyar Ocr { get; set; } = new();
    [Category("Genel")] [DisplayName("Barları kendiliğinden bul")] public bool OtoKalibrasyon { get; set; } = true;
    [Category("Pot")] [DisplayName("Pot kullan")] public bool PotAktif { get; set; } = true;
    [Category("Savaş")] [DisplayName("Bufflar açık")] public bool BuffAktif { get; set; } = true;
    [Category("Durdurma"), Description("Karakter ölünce botu durdur.")] [DisplayName("Ölünce durdur")] public bool OlunceDurdur { get; set; } = true;
    [Category("Durdurma"), Description("Köye düşünce: kapali / durdur / don (alana geri koş).")] [DisplayName("Köye düşünce")] public string KoyMod { get; set; } = "kapali";
    [Category("Durdurma")] [DisplayName("Köy benzerlik eşiği")] public double KoyEsik { get; set; } = 0.8;
    [Category("Oyun yardımcısı"), Description("Oyunun Y otomatik avcısını yönet.")] [DisplayName("Oyunun yardımcısı")] public bool OyunYard { get; set; }
    [Category("Oyun yardımcısı"), Description("oto: süre bitince devral; acik: hep açık tut.")] [DisplayName("Oyun yardımcısı modu")] public string OyunYardMod { get; set; } = "oto";
    [Category("Oyun yardımcısı")] [DisplayName("Oyun yardımcısı tuşu")] public string OyunYardTus { get; set; } = "y";
    [Category("Oyun yardımcısı")] [DisplayName("Oyun yardımcısı kontrolü (dk)")] public double OyunYardKontrolDk { get; set; } = 5;
    [Category("Okuma")] [DisplayName("Sayı okuma")] public COkuma COkuma { get; set; } = new();
    [Category("Genel"), Description("0 ise seviye ekrandan okunur.")] [DisplayName("Seviye (elle)")] public int SeviyeElle { get; set; }
    [Category("Genel"), Description("Tuşa basmaz, yalnız izler ve öğrenir.")] [DisplayName("Gözlem modu")] public bool GozlemModu { get; set; }
    [Category("Ağ destek"), Description("Oyunun şifresiz UDP trafiğini yalnız dinler (Npcap gerekir): gecikme, kayıp, kopma, harita, sunucu mesajları. Paket göndermez.")] [DisplayName("Paket okuyan destek")] public bool AgDestek { get; set; } = true;
    [Category("Ağ destek"), Description("Oyunun tüm ağ trafiğini (UDP + TCP) arka planda toplar; oturumlara bölüp sıkıştırarak ve her paketi etiketleyerek kayitlar/arsiv klasöründe biriktirir. Yalnız dinler, bilgisayardan dışarı gönderilmez.")] [DisplayName("Veri arşivi (geliştirme)")] public bool AgKayit { get; set; } = true;
    [Category("Ağ destek"), Description("Arşivin toplam boyut sınırı (MB). Aşılınca en eski parçalar silinir.")] [DisplayName("Arşiv sınırı (MB)")] public int ArsivMB { get; set; } = 2048;
    [Category("Genel"), Description("Oyun arka plandayken (üstü başka pencereyle kapalıyken) de okur ve tuşları oyuna doğrudan iletir. Simge durumundaki oyun okunamaz.")] [DisplayName("Arka planda çalış")] public bool ArkaPlan { get; set; } = true;
    [Category("Arayüz")] [DisplayName("Arayüz")] public ArayuzAyar Arayuz { get; set; } = new();
    [Category("Güncelleme")] [DisplayName("Güncelleme")] public GuncellemeAyar Guncelleme { get; set; } = new();
    [Category("Alan")] [DisplayName("Alan sınırı")] public AlanAyar Alan { get; set; } = new();
    [Category("Arayüz")] [DisplayName("Oyun üstü panel")] public PanelAyar Panel { get; set; } = new();
    [Browsable(false)] [DisplayName("Kalibrasyon")] public Kalibrasyon Kalibrasyon { get; set; } = new();
    [Browsable(false)] [DisplayName("Telefon (ntfy)")] public UzakAyar Uzak { get; set; } = new();
    [Browsable(false)] [DisplayName("Gemini")] public GeminiAyar Gemini { get; set; } = new();
    [Browsable(false)] [DisplayName("Teşhis yükleme")] public TeshisAyar Teshis { get; set; } = new();
    [Browsable(false)] [DisplayName("Beceri profili")] public string Profil { get; set; } = "Kendi ayarım";
    [Browsable(false)] public Dictionary<string, Rotasyon> Profiller { get; set; } = new();

    public static Ayar Varsayilan()
    {
        var a = new Ayar();
        foreach (var t in new[] { "1", "2", "3", "4", "5", "F1", "F2" }) a.Rotasyon.Beceriler.Add(new Beceri { Ad = "Beceri " + t, Tus = t, Mesafe = 5 });
        a.Surekli.Add(new SurekliTus { Ad = "Hedef seç (Z)", Tus = "z", Aralik = 1.0 });
        a.Surekli.Add(new SurekliTus { Ad = "Makro (R)", Tus = "r", Aralik = 1.0 });
        a.Surekli.Add(new SurekliTus { Ad = "Kalkan (E)", Tus = "e", Aralik = 2.0, Kosul = "hedef_varken" });
        return a;
    }
}

public static class Ayarlar
{
    public static string Klasor = AppContext.BaseDirectory;
    public static string Dosya => Path.Combine(Klasor, "ayarlar.json");
    public static Ayar A = Ayar.Varsayilan();
    static readonly object k = new();
    public static readonly JsonSerializerOptions J = new() { WriteIndented = true, PropertyNameCaseInsensitive = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static Ayar Coz(string json)
    {
        var a = JsonSerializer.Deserialize<Ayar>(json, J) ?? Ayar.Varsayilan();
        a.Hp ??= new(); a.Mp ??= new() { Tus = "F4", Esik = 20 }; a.Buffler ??= new(); a.Rotasyon ??= new(); a.Rotasyon.Beceriler ??= new(); a.Surekli ??= new();
        a.Otohedef ??= new(); a.Ocr ??= new(); a.COkuma ??= new(); a.Arayuz ??= new(); a.Guncelleme ??= new(); a.Alan ??= new(); a.Panel ??= new();
        a.Kalibrasyon ??= new(); a.Kalibrasyon.Alanlar ??= new(); a.Kalibrasyon.Slot ??= new(); a.Uzak ??= new(); a.Gemini ??= new(); a.Gemini.Modeller ??= new(); if (string.IsNullOrWhiteSpace(a.Gemini.Model) || a.Gemini.Model == "gemini-2.5-flash") a.Gemini.Model = "otomatik"; a.Teshis ??= new(); a.Profiller ??= new();
        // eski sürümde yanlış okunmuş beceri adları bilinen listeyle düzeltilir (ör. "Colgedekaybol" → "Gölgede Kaybol")
        foreach (var r in a.Profiller.Values.Prepend(a.Rotasyon)) foreach (var b in r?.Beceriler ?? new()) if (b?.Ad != null && Karar.Bilinen(b.Ad) is { } k && k.ad != b.Ad) b.Ad = k.ad;
        foreach (var x in new[] { a.KoyMod }) if (x is not ("kapali" or "durdur" or "don")) a.KoyMod = "kapali";
        if (a.OyunYardMod is not ("oto" or "acik")) a.OyunYardMod = "oto";
        if (a.Otohedef.PortalMod is not ("kapali" or "acik" or "oto")) a.Otohedef.PortalMod = "kapali";
        return a;
    }
    public static void Yukle()
    {
        foreach (var f in new[] { Dosya, Dosya + ".yedek" })
        {
            try { if (File.Exists(f)) { A = Coz(File.ReadAllText(f)); KonuHazirla(); return; } } catch { }
        }
        A = Ayar.Varsayilan(); KonuHazirla(); Kaydet();
    }
    static void KonuHazirla()
    {
        if (string.IsNullOrEmpty(A.Uzak.Konu)) A.Uzak.Konu = "misabot-" + Uyum.RastHex(8);
    }
    /// <summary>Atomik yazım: .tmp → yerine koy, eskisi .yedek.</summary>
    public static void Kaydet()
    {
        lock (k)
        {
            try
            {
                var tmp = Dosya + ".tmp"; File.WriteAllText(tmp, JsonSerializer.Serialize(A, J));
                if (File.Exists(Dosya)) File.Replace(tmp, Dosya, Dosya + ".yedek", true); else Uyum.Tasi(tmp, Dosya);
            }
            catch (Exception e) { Gunluk.Yaz("Ayar kaydedilemedi: " + e.Message); }
        }
    }
}

/// <summary>Metin günlüğü: bellekte son 500 satır + günlük.txt (1 MB'ta döner).</summary>
public static class Gunluk
{
    public static readonly Kuyruk<string> Satirlar = new(500);
    public static event Action<string> Yeni;
    static readonly object k = new();
    public static void Yaz(string s)
    {
        var l = $"{DateTime.Now:HH:mm:ss} {s}"; Satirlar.Ekle(l); D.Mesaj = s;
        try
        {
            lock (k)
            {
                var f = Path.Combine(Ayarlar.Klasor, "gunluk.txt");
                if (File.Exists(f) && new FileInfo(f).Length > 1_000_000) Uyum.Tasi(f, f + ".1", true);
                File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd} {l}\n");
            }
        }
        catch { }
        try { Yeni?.Invoke(l); } catch { }
    }
}
