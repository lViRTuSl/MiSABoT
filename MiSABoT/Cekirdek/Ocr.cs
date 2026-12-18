using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
namespace MiSABoT;

/// <summary>Yazı okuma: PaddleOCR (PP-OCR Latin, Türkçe harfli) tanıma modeli ONNX Runtime ile.
/// Algılama modeli yok: bot okuyacağı yeri zaten bildiği için kırpıntı satırlara (yatay izdüşüm) bölünür, her satır tanınır.
/// Model gömülü değilse modeller/ klasöründen, o da yoksa ilk açılışta bir kez indirilir (~8 MB).</summary>
public static class Ocr
{
    public const string URL = "https://huggingface.co/monkt/paddleocr-onnx/resolve/main/languages/latin/";
    static InferenceSession oturum; static string[] sozluk; static string inputAd; static readonly object k = new();
    public static bool Hazir => oturum != null;
    public static string Durum = "yüklenmedi";
    public readonly record struct Satir(string Metin, double Guven, int Y, int H);

    public static bool Yukle(string klasor = null)
    {
        lock (k)
        {
            if (oturum != null) return true;
            try
            {
                byte[] model = null; string[] dict = null;
                var asm = typeof(Ocr).Assembly;
                using (var s = asm.GetManifestResourceStream("ocr.rec.onnx")) if (s != null) { var m = new MemoryStream(); s.CopyTo(m); model = m.ToArray(); }
                using (var s = asm.GetManifestResourceStream("ocr.dict.txt")) if (s != null) dict = new StreamReader(s).ReadToEnd().Split('\n');
                klasor ??= Path.Combine(Ayarlar.Klasor, "modeller");
                var mf = Path.Combine(klasor, "rec.onnx"); var df = Path.Combine(klasor, "dict.txt");
                if (model == null && File.Exists(mf) && File.Exists(df)) { model = File.ReadAllBytes(mf); dict = File.ReadAllLines(df); }
                if (model == null) { Durum = "model yok"; return false; }
                Kur(model, dict); return true;
            }
            catch (Exception e) { Durum = "hata: " + e.Message; return false; }
        }
    }
    /// <summary>Model gömülü değilse ve diskte yoksa indirir (bir kez).</summary>
    public static bool Indir(string klasor = null)
    {
        klasor ??= Path.Combine(Ayarlar.Klasor, "modeller"); Directory.CreateDirectory(klasor);
        try
        {
            using var h = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            foreach (var f in new[] { "dict.txt", "rec.onnx" })
            {
                var b = h.GetByteArrayAsync(URL + f).GetAwaiter().GetResult();
                File.WriteAllBytes(Path.Combine(klasor, f + ".tmp"), b); Uyum.Tasi(Path.Combine(klasor, f + ".tmp"), Path.Combine(klasor, f), true);
            }
            return Yukle(klasor);
        }
        catch (Exception e) { Durum = "indirilemedi: " + e.Message; return false; }
    }
    [System.Runtime.InteropServices.DllImport("kernel32", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibraryW(string yol);
    static bool natif;
    /// <summary>onnxruntime.dll exe içinde sıkıştırılmış durur (exe küçük kalsın); ilk kullanımda modeller/ altına açılıp yüklenir.</summary>
    static void NatifHazirla()
    {
        if (natif) return; natif = true;
        using var s = typeof(Ocr).Assembly.GetManifestResourceStream("natif.onnxruntime.dll.gz"); if (s == null) return;
        var d = Path.Combine(Ayarlar.Klasor, "modeller", "ort-" + typeof(InferenceSession).Assembly.GetName().Version); Directory.CreateDirectory(d);
        var f = Path.Combine(d, "onnxruntime.dll");
        if (!File.Exists(f))
        {
            using (var z = new System.IO.Compression.GZipStream(s, System.IO.Compression.CompressionMode.Decompress))
            using (var o = File.Create(f + ".tmp")) z.CopyTo(o);
            Uyum.Tasi(f + ".tmp", f, true);
        }
        if (LoadLibraryW(f) == IntPtr.Zero) throw new Exception("onnxruntime yüklenemedi: " + System.Runtime.InteropServices.Marshal.GetLastWin32Error());
    }
    public static void Kur(byte[] model, string[] dict)
    {
        NatifHazirla();
        var o = new SessionOptions { InterOpNumThreads = 1, IntraOpNumThreads = 2, GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL };
        oturum = new InferenceSession(model, o); inputAd = oturum.InputMetadata.Keys.First();
        if (dict == null || dict.Length < 10)
            dict = oturum.ModelMetadata.CustomMetadataMap.TryGetValue("character", out var c) ? c.Split('\n') : Array.Empty<string>();
        var l = new List<string> { "" }; l.AddRange(dict.Select(x => x.TrimEnd('\r')).Where(x => x.Length > 0)); l.Add(" ");
        sozluk = l.ToArray(); Durum = $"hazır ({sozluk.Length} karakter)";
    }

    /// <summary>Tek satırlık kırpıntıyı okur.</summary>
    public static (string metin, double guven) SatirOku(Goruntu g)
    {
        if (oturum == null || g == null || g.G < 4 || g.Y < 4) return ("", 0);
        const int H = 48; int w = Uyum.Clamp((int)Math.Ceiling(H * (double)g.G / g.Y), 16, 1600);
        var r = g.Boyutla(w, H); var t = new DenseTensor<float>(new[] { 1, 3, H, w });
        for (int y = 0; y < H; y++) for (int x = 0; x < w; x++)
            {
                int i = r.Ix(x, y);
                t[0, 0, y, x] = (r.P[i] / 255f - 0.5f) / 0.5f; t[0, 1, y, x] = (r.P[i + 1] / 255f - 0.5f) / 0.5f; t[0, 2, y, x] = (r.P[i + 2] / 255f - 0.5f) / 0.5f;
            }
        float[] o; int T, C;
        lock (k)
        {
            using var res = oturum.Run(new[] { NamedOnnxValue.CreateFromTensor(inputAd, t) });
            var ot = res.First().AsTensor<float>(); T = ot.Dimensions[1]; C = ot.Dimensions[2]; o = ot.ToArray();
        }
        return Coz(o, T, C);
    }
    /// <summary>CTC açgözlü çözüm: boş=0, tekrar edenler birleşir.</summary>
    public static (string, double) Coz(float[] o, int T, int C)
    {
        var sb = new System.Text.StringBuilder(); int onceki = -1; double top = 0; int n = 0;
        for (int t = 0; t < T; t++)
        {
            int en = 0; float ev = o[t * C];
            for (int c = 1; c < C; c++) if (o[t * C + c] > ev) { ev = o[t * C + c]; en = c; }
            if (en != 0 && en != onceki && en < sozluk.Length) { sb.Append(sozluk[en]); top += ev; n++; }
            onceki = en;
        }
        return (sb.ToString().Trim(), n == 0 ? 0 : top / n);
    }

    /// <summary>Yazı satırlarını yatay izdüşümle bulur: her satırda arka plandan belirgin ayrışan piksel oranı.</summary>
    /// <param name="uyarla">Eşik sabit 55 yerine kırpıntının kendi karşıtlığından (soluk/altın yazı, koyu yarı saydam zemin için).</param>
    public static List<(int y, int h)> Satirlar(Goruntu g, int enAzH = 6, bool uyarla = false)
    {
        var gri = g.Gri(); int W = gri.G, Hh = gri.Y; var sira = gri.P.OrderBy(x => x).ToArray(); int arka = sira[sira.Length / 2];
        int esik = 55;
        if (uyarla) { var fark = gri.P.Select(x => Math.Abs(x - arka)).OrderBy(x => x).ToArray(); esik = (int)Uyum.Clamp(fark[(int)(fark.Length * 0.99)] * 0.45, 18, 55); }
        var mur = new double[Hh];
        for (int y = 0; y < Hh; y++) { int c = 0; for (int x = 0; x < W; x++) if (Math.Abs(gri.P[y * W + x] - arka) > esik) c++; mur[y] = (double)c / W; }
        var l = new List<(int, int)>(); int bas = -1, bosluk = 0;
        for (int y = 0; y <= Hh; y++)
        {
            bool dolu = y < Hh && mur[y] > 0.01;
            if (dolu) { if (bas < 0) bas = y; bosluk = 0; }
            else if (bas >= 0 && ++bosluk > 2 || bas >= 0 && y == Hh)
            {
                int son = y - bosluk + 1; if (y == Hh) son = y;
                if (son - bas >= enAzH) l.Add((Math.Max(0, bas - 3), Math.Min(Hh, son + 3) - Math.Max(0, bas - 3)));
                bas = -1; bosluk = 0;
            }
        }
        return l;
    }
    /// <summary>Çok satırlı kırpıntı: satırlara böler ve okur. Küçük yazılar büyütülür.</summary>
    public static List<Satir> Oku(Goruntu g, double buyut = 1, bool uyarla = false)
    {
        var l = new List<Satir>(); if (g == null || oturum == null) return l;
        if (buyut != 1) g = g.Olcekle(buyut);
        var t0 = Zaman.Simdi;
        foreach (var (y, h) in Satirlar(g, (int)(6 * buyut), uyarla))
        {
            var (m, gv) = SatirOku(g.Kirp(0, y, g.G, h)); if (m.Length > 0) l.Add(new Satir(m, gv, (int)(y / buyut), (int)(h / buyut)));
        }
        D.OcrMs = (Zaman.Simdi - t0) * 1000;
        return l;
    }
    public static string Metin(Goruntu g, double buyut = 1) => string.Join(" ", Oku(g, buyut).Select(s => s.Metin));
}
