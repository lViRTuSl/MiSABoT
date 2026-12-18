using MiSABoT;
using Xunit;

public class KararTestleri
{
    [Fact]
    public void AdKumele()
    {
        var e = Karar.AdKumele(new[] { ("Kulboynuz", 20), ("Kuiboynuz", 2), ("Kara Kurt", 5) });
        Assert.Equal("Kulboynuz", e["Kuiboynuz"]);
        Assert.Equal("Kara Kurt", e["Kara Kurt"]);
    }

    static Karar.BeceriBilgi B(string tur) => new("x", 5, 0, null, null, tur != "kapali", false, null, false, false, tur);

    [Fact]
    public void BeceriAyristirHedefli()
    {
        var b = Karar.BeceriAyristir(new[] { ("Bekleme", "6 sn"), ("Hazırlık", "0,5 sn"), ("Hedef", "Gerekli"), ("Hasar", "120") }, "ÖLÜM DARBESİ", "Yakın dövüş", "");
        Assert.Equal("hedefli", b.Tur);
        Assert.Equal(6, b.Bekleme);
        Assert.True(b.Yakin);
        Assert.Equal("Ölüm Darbesi", b.Ad);
        var s = Karar.BeceriSatiri(b, "1");
        Assert.True(s.Aktif);
        Assert.Equal(2, s.Bekleme);
    }

    [Fact]
    public void BeceriAyristirGorunmez()
    {
        var b = Karar.BeceriAyristir(new[] { ("Bekleme", "30 sn") }, "Gizlenme", "", "Görünmez olursun");
        Assert.Equal("kapali", b.Tur);
        Assert.True(b.Gorunmez);
        Assert.False(Karar.BeceriSatiri(b, "F3").Aktif);
    }

    [Fact]
    public void YuvaPlani()
    {
        var p = Karar.YuvaPlani(new[] { B("alan"), B("hedefli"), B("kapali"), B("hedefli") });
        var d = p.ToDictionary(x => x.kart, x => x.tus);
        Assert.Equal("1", d[1]);
        Assert.Equal("2", d[3]);
        Assert.Equal("4", d[0]);
        Assert.Equal("F3", d[2]);
    }
}
