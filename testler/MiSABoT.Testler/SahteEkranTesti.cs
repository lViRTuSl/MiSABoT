using MiSABoT;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

/// <summary>Uçtan uca: sahte oyun ekranı (1280x720) çizer, gerçek motor döngülerini (algı, oto bar bulma, pot, klavye) çalıştırır,
/// barlar bulunuyor mu ve HP düşünce doğru tuş basılıyor mu bakar. Oyun öndeyken, arka plandayken ve arka plan kapalıyken.</summary>
public class SahteEkranTesti
{
    sealed class SahteOyun : IPlatform
    {
        public const int G = 1280, Y = 720;
        public readonly Goruntu Ekran = new(G, Y);
        public volatile bool Onde = true;
        public readonly System.Collections.Concurrent.ConcurrentQueue<int> Basilan = new();
        public SahteOyun() { for (int i = 0; i < G * Y; i++) { Ekran.P[i * 4] = 22; Ekran.P[i * 4 + 1] = 20; Ekran.P[i * 4 + 2] = 18; Ekran.P[i * 4 + 3] = 255; } }
        /// <summary>HP (kırmızı) ve MP (mavi) barları, yüzde doluluk; boş kısım koyu gri.</summary>
        public void Barlar(double hp, double mp)
        {
            lock (Ekran) foreach (var (y, yuzde, r, g, b) in new[] { (40, hp, 220, 40, 40), (56, mp, 40, 90, 230) })
                    for (int yy = y; yy < y + 8; yy++) for (int x = 80; x < 280; x++)
                        { bool dolu = x < 80 + 200 * yuzde / 100; Ekran.Koy(x, yy, (byte)(dolu ? b : 45), (byte)(dolu ? g : 45), (byte)(dolu ? r : 45)); }
        }
        public IntPtr OyunPenceresi(string baslik) => (IntPtr)1;
        public Dikdortgen? PencereRect(IntPtr h) => new Dikdortgen(0, 0, G, Y);
        public IntPtr OndekiPencere() => Onde ? (IntPtr)1 : (IntPtr)2;
        public bool OnePlana(IntPtr h) => true;
        public Goruntu Yakala(Dikdortgen r)
        {
            var o = new Goruntu(r.W, r.H);
            lock (Ekran) for (int y = 0; y < r.H; y++) for (int x = 0; x < r.W; x++)
                    {
                        int sx = r.X + x, sy = r.Y + y; if (sx < 0 || sy < 0 || sx >= G || sy >= Y) continue;
                        Array.Copy(Ekran.P, (sy * G + sx) * 4, o.P, (y * r.W + x) * 4, 4);
                    }
            return o;
        }
        public bool TusBasili(int vk) => false;
        public (int x, int y) Fare() => (0, 0);
        double fx, fy; public Action<double, double, bool> TikOlay;
        public void FareMutlak(double x, double y) { fx = x; fy = y; }
        public void FareDugme(bool sag, bool yukari) { if (!yukari) TikOlay?.Invoke(fx, fy, sag); }
        public void ImlecKoy(int x, int y) { }
        public void TusGonder(IList<int> vk, bool yukari) { if (!yukari) foreach (var v in vk) Basilan.Enqueue(v); }
        public bool EkranGorunur(IEnumerable<Dikdortgen> bolgeler) => true;
        public bool PencereOkunur(IntPtr h) => true;
        public void SesCal(byte[] wav) { }
        public void Bip(int hz, int ms) { }
    }

    static bool Bekle(Func<bool> k, double sn) { var t = DateTime.UtcNow.AddSeconds(sn); while (DateTime.UtcNow < t) { if (k()) return true; Thread.Sleep(50); } return k(); }

    static (SahteOyun o, Motor m) Kur(bool onde, bool arkaPlan, string ek = null)
    {
        Ayarlar.Klasor = Path.Combine(Path.GetTempPath(), "misabot-test-" + Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar; Directory.CreateDirectory(Ayarlar.Klasor);
        Ayarlar.Yukle(); var a = Ayarlar.A; a.ArkaPlan = arkaPlan; a.PotAktif = true; a.GozlemModu = false; a.OtoKalibrasyon = true;
        var o = new SahteOyun { Onde = onde }; o.Barlar(100, 100); P.I = o;
        D.Acik = true; var m = new Motor(); D.Hedef = false; D.KorAktif = false; m.Baslat(ad => ad is "klavye" or "algi" or "oto" or "pot" || ad == ek);
        return (o, m);
    }
    static void Bitir() { D.Calis = false; D.Acik = false; Thread.Sleep(300); }

    [Theory]
    [InlineData(true, true)]   // oyun önde
    [InlineData(false, true)]  // oyun arka planda, arka plan modu açık
    public void HpDusunceHpPotuBasilir(bool onde, bool arkaPlan)
    {
        var (o, _) = Kur(onde, arkaPlan);
        try
        {
            var a = Ayarlar.A;
            Assert.True(Bekle(() => a.Kalibrasyon.Hp != null && a.Kalibrasyon.Mp != null, 15), "Barlar bulunamadı");
            Assert.InRange(a.Kalibrasyon.Hp.Y, 40, 48); Assert.InRange(a.Kalibrasyon.Mp.Y, 56, 64);
            Assert.True(Bekle(() => D.Hp > 95 && D.Mp > 95, 3), $"Dolu barlar yanlış okundu: HP {D.Hp:0} MP {D.Mp:0}");
            Assert.True(D.Oyunda);
            Thread.Sleep(1500); Assert.Empty(o.Basilan); // barlar doluyken pot yok
            o.Barlar(25, 100);
            Assert.True(Bekle(() => D.Hp is > 15 and < 35, 3), $"HP %25 okunmadı: {D.Hp:0}");
            var hpVk = Tuslar.Vkler(a.Hp.Tus).First(); var mpVk = Tuslar.Vkler(a.Mp.Tus).First();
            Assert.True(Bekle(() => o.Basilan.Contains(hpVk), 4), "HP potu basılmadı");
            Assert.DoesNotContain(mpVk, o.Basilan);
        }
        finally { Bitir(); }
    }

    [Fact]
    public void ArkaPlanKapaliykenOyunOndeDegilseTusBasilmaz()
    {
        var (o, _) = Kur(false, false);
        try
        {
            Assert.True(Bekle(() => !D.Oyunda, 2));
            o.Barlar(20, 10); Thread.Sleep(3000);
            Assert.Empty(o.Basilan);
        }
        finally { Bitir(); }
    }

    [Fact]
    public void SurekliTuslarArkaPlandaAraliklaBasilir()
    {
        var (o, _) = Kur(false, true, "surekli");
        try
        {
            var a = Ayarlar.A;
            Assert.True(Bekle(() => a.Kalibrasyon.Hp != null && D.Hp > 95, 15), "Barlar bulunamadı");
            while (o.Basilan.TryDequeue(out _)) { }
            Thread.Sleep(3500);
            var l = o.Basilan.ToList(); int z = Tuslar.Vkler("z").First(), e = Tuslar.Vkler("e").First();
            Assert.InRange(l.Count(x => x == z), 2, 5); // 1 sn aralıkla
            Assert.DoesNotContain(e, l);                // "hedef varken" koşullu tuş, hedef yokken basılmaz
        }
        finally { Bitir(); }
    }

    /// <summary>Mini harita: simgeler 1,25 ölçekte de bulunur; boyut düğmesi (sol tık döngüsü) ortadan başlayınca en büyükte durur.</summary>
    [Fact]
    public void MiniHaritaBulunurVeEnBuyugeGelir()
    {
        var (o, m) = Kur(true, true, "mini");
        try
        {
            var a = Ayarlar.A; a.Alan.Aktif = false; a.Alan.MiniEnBuyuk = false; a.Alan.MiniBoyut = null;
            const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var rnd = new Random(5); int sag = 1259, ust = 40;
            void Ciz(int w, int h, double olc)
            {
                int sol = sag - w + 1, alt = ust + h - 1;
                lock (o.Ekran)
                {
                    for (int y = 0; y < 440; y++) for (int x = 660; x < 1280; x++) o.Ekran.Koy(x, y, 22, 20, 18);
                    for (int y = ust; y <= alt; y++) for (int x = sol; x <= sag; x++) { byte v = (byte)(70 + ((x / 7 + y / 5) % 3) * 25 + rnd.Next(10)); o.Ekran.Koy(x, y, v, (byte)(v + 10), v); }
                    foreach (var (ad, sx, sy) in new[] { ("mini_ayar", sag - 21 * olc, alt - 19 * olc), ("mini_boyut", sol - 2 * olc, alt - 12 * olc), ("mini_m", sag - 18 * olc, (double)ust) })
                    {
                        var t = Sablon.Al(ad); if (Math.Abs(olc - 1) > 1e-6) t = t.Olcekle(olc);
                        for (int y = 0; y < t.Y; y++) for (int x = 0; x < t.G; x++) { byte v = t.P[y * t.G + x]; o.Ekran.Koy((int)Math.Round(sx) + x, (int)Math.Round(sy) + y, v, v, v); }
                    }
                }
            }
            Assert.True(Bekle(() => D.Rect != null && D.Oyunda, 15), "Oyun algılanmadı");
            var bul = typeof(Motor).GetMethod("MiniKutuBul", BF)!;
            Ciz(370, 285, 1.25);
            var b = (Dikdortgen?)bul.Invoke(m, null);
            Assert.True(b != null, "1,25 ölçekte bulunamadı"); Assert.InRange(b.Value.W, 366, 374); Assert.InRange(b.Value.H, 281, 289); Assert.InRange(b.Value.X, sag - 372, sag - 366);

            var boylar = new[] { (220, 169), (300, 231), (370, 285) }; int i = 1, tik = 0;
            o.TikOlay = (x, y, s) =>
            {
                var (w, h) = boylar[i]; int sol = sag - w + 1, alt = ust + h - 1;
                if (!s && Math.Abs(x - (sol + 6)) < 8 && Math.Abs(y - (alt - 5)) < 8) { tik++; i = (i + 1) % boylar.Length; Ciz(boylar[i].Item1, boylar[i].Item2, 1); }
            };
            Ciz(300, 231, 1);
            Assert.True((bool)typeof(Motor).GetMethod("MiniEnBuyuk", BF)!.Invoke(m, null), "En büyüğe getirilemedi");
            Assert.Equal(2, i); Assert.InRange(a.Alan.MiniBoyut[0], 366, 374); Assert.True(a.Alan.MiniEnBuyuk); Assert.InRange(tik, 3, 5);
        }
        finally { Bitir(); }
    }

    /// <summary>Alan uçtan uca: sahte mini harita, gerçek alan döngüsü. Merkezden %13 uzakta dönüş yok; %70'te (sınır %60) harita açılır.</summary>
    [Fact]
    public void AlanKucukYurumedeDonmezSinirdaDoner()
    {
        var (o, m) = Kur(true, true, "alan");
        try
        {
            var a = Ayarlar.A; var dunya = MiSABoT.Testler.AlanTestleri.Dunya(); var kutu = new Dikdortgen(960, 40, 300, 230);
            void Ciz(int dx, int dy, int tohum)
            {
                var g = MiSABoT.Testler.AlanTestleri.Gorunum(dunya, 700 + dx, 550 + dy, tohum: tohum);
                lock (o.Ekran) for (int y = 0; y < g.Y; y++) for (int x = 0; x < g.G; x++) { byte v = g.P[y * g.G + x]; o.Ekran.Koy(kutu.X + x, kutu.Y + y, v, v, v); }
                // köşe simgeleri (oyundaki gibi kutu kenarlarında): ayar sağ alt, boyut sol alt, M sağ üst
                int sag = kutu.X + kutu.W - 1, alt = kutu.Y + kutu.H - 1;
                foreach (var (ad, sx, sy) in new[] { ("mini_ayar", sag - 21, alt - 19), ("mini_boyut", kutu.X - 2, alt - 12), ("mini_m", sag - 18, kutu.Y) })
                {
                    var t = Sablon.Al(ad);
                    lock (o.Ekran) for (int y = 0; y < t.Y; y++) for (int x = 0; x < t.G; x++) { byte v = t.P[y * t.G + x]; o.Ekran.Koy(sx + x, sy + y, v, v, v); }
                }
            }
            // beceri yuvaları renkli (binek sanılmasın)
            lock (o.Ekran) for (int y = (int)(Karar.YUVA_Y * SahteOyun.Y) - 20; y < (int)(Karar.YUVA_Y * SahteOyun.Y) + 20; y++) for (int x = 300; x < 1000; x++) o.Ekran.Koy(x, y, 40, 60, 210);
            Ciz(0, 0, 1);
            var refg = MiSABoT.Testler.AlanTestleri.Gorunum(dunya, 700, 550, tohum: 1); var rg = new Goruntu(refg.G, refg.Y);
            for (int i = 0; i < refg.P.Length; i++) rg.Koy(i % refg.G, i / refg.G, refg.P[i], refg.P[i], refg.P[i]);
            File.WriteAllBytes(Path.Combine(Ayarlar.Klasor, "alan_mini.png"), Png.Kodla(rg));
            File.WriteAllBytes(Path.Combine(Ayarlar.Klasor, "alan_harita.png"), Png.Kodla(rg));
            a.Alan.Aktif = true; a.Alan.Yaricap = 60; a.Alan.Dugme = new[] { 0.5, 0.5 }; a.Alan.MiniBoyut = new[] { 300, 230 };
            typeof(Motor).GetField("mini", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(m, (Dikdortgen?)kutu);
            typeof(Motor).GetField("miniT", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(m, Zaman.Simdi + 1e6);
            Assert.True(Bekle(() => a.Kalibrasyon.Hp != null && D.Oyunda, 15), "Oyun algılanmadı");
            // kutu simgelerden doğru bulunmalı (2.4.0'da merkez/sol üst karışıp ~10 px kayıyordu, boy 170/370 oynuyordu)
            var bk = (Dikdortgen?)typeof(Motor).GetMethod("MiniKutuBul", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(m, null);
            Assert.True(bk != null, "Mini harita kutusu bulunamadı");
            Assert.InRange(bk.Value.X, kutu.X - 3, kutu.X + 3); Assert.InRange(bk.Value.Y, kutu.Y - 3, kutu.Y + 3);
            Assert.InRange(bk.Value.W, kutu.W - 4, kutu.W + 4); Assert.InRange(bk.Value.H, kutu.H - 4, kutu.H + 4);
            var mVk = Tuslar.Vkler(a.Alan.HaritaTus).First();
            Ciz(15, 3, 2);                                                   // ~10 m yürüdü
            Assert.True(Bekle(() => D.AlanSapma is > 5 and < 20, 8), $"Kayma okunmadı: {D.AlanSapma}");
            Thread.Sleep(4000);
            Assert.DoesNotContain(mVk, o.Basilan);
            Assert.False(D.Binek);
            Ciz(80, 0, 3);                                                   // %70: sınırın dışında
            Assert.True(Bekle(() => o.Basilan.Contains(mVk), 10), $"Sınır dışında harita açılmadı (sapma {D.AlanSapma})");
            Assert.True(File.Exists(Path.Combine(Ayarlar.Klasor, "alan_olcum.txt")));
            Assert.NotEmpty(Directory.GetDirectories(Path.Combine(Ayarlar.Klasor, "ornekler"), "alan_*"));
        }
        finally { Bitir(); }
    }
}
