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
        public void FareMutlak(double x, double y) { }
        public void FareDugme(bool sag, bool yukari) { }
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
}
