using MiSABoT;
using Xunit;

public class MetinTestleri
{
    [Theory]
    [InlineData("Sv. 17 Kulboynuz", 17)]
    [InlineData("Sv.170 Kurt", 17)]
    [InlineData("kurt", null)]
    public void Seviye(string m, int? b) => Assert.Equal(b, Metin.SeviyeBul(m));

    [Fact]
    public void Oran()
    {
        Assert.Equal((772L, 800L), Metin.OranBul("772 / 800"));
        Assert.Equal((1234L, 5000L), Metin.OranBul("1.234/5.000"));
        Assert.Null(Metin.OranBul("900 / 800"));
    }

    [Fact]
    public void Yuzde()
    {
        Assert.Equal(45.5, Metin.YuzdeBul("%45,5"));
        Assert.Equal(80, Metin.YuzdeBul("80 %"));
        Assert.Null(Metin.YuzdeBul("150%"));
    }

    [Fact]
    public void Sure()
    {
        Assert.Equal(12, Metin.SureOku("12 sn"));
        Assert.Equal(90, Metin.SureOku("1,5 dk"));
        Assert.Null(Metin.SureOku("yok"));
    }

    [Fact]
    public void KatlaVeBenzerlik()
    {
        Assert.Equal("kuiboynuz", Metin.Katla("Kulboynuz."));
        Assert.Equal("cigs", Metin.Katla("Çığş"));
        Assert.Equal(1.0, Metin.Benzerlik("abc", "abc"));
        Assert.True(Metin.Benzerlik("kulboynuz", "kuiboynuz") > 0.85);
    }

    [Fact]
    public void Portal()
    {
        Assert.True(Metin.PortalMi("Kara Portalı"));
        Assert.True(Metin.PortalMi("Pôrtal"));
        Assert.False(Metin.PortalMi("Kurt Sürüsü"));
    }

    [Fact]
    public void AdBirlestir() => Assert.Equal("Kara Kurt", Metin.AdBirlestir("KaraKurt", "Kara Kurt"));

    [Fact]
    public void CPaneli() => Assert.Equal((12345L, 987654321L), Metin.CCift("TP 12.345 / 987.654.321"));

    [Fact]
    public void OyunYardimcisi()
    {
        var k = Metin.OyunYAyristir("Misa Yardımcısı", "06:26:40 kaldı · 12 yaratık", "+401.269 TP");
        Assert.True(k.Yazi);
        Assert.Equal(6 * 3600 + 26 * 60 + 40, k.Kalan);
        Assert.Equal(12, k.Yaratik);
        Assert.Equal(401269L, k.Tp);
        Assert.False(Metin.OyunYAyristir("Envanter", "", "").Yazi);
    }

    [Fact]
    public void Tuslar()
    {
        Assert.True(Metin.TusGecerli("F1"));
        Assert.True(Metin.TusGecerli("ALT+4"));
        Assert.False(Metin.TusGecerli("XYZ"));
        Assert.False(Metin.TusGecerli(""));
    }

    [Fact]
    public void Surum() => Assert.True(Metin.SurumSayi("v2.0.10") > Metin.SurumSayi("2.0.9"));
}
