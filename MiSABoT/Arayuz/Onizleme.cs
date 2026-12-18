using System.Drawing.Imaging;

namespace MiSABoT.Arayuz;

/// <summary>Derleme sunucusunda arayüz görüntüsü almak için: sahte değerlerle pencereyi çizer, her sayfayı PNG olarak kaydeder. Oyuna ve ağa dokunmaz.</summary>
public partial class AnaForm
{
    public static void Onizle(string klasor)
    {
        Directory.CreateDirectory(klasor);
        Ayarlar.Klasor = Path.Combine(Path.GetTempPath(), "misabot-onizleme") + Path.DirectorySeparatorChar; Directory.CreateDirectory(Ayarlar.Klasor);
        P.I = new WinPlatform(); Ayarlar.Yukle(); Vt.Hazirla();
        D.Hwnd = (IntPtr)1; D.Oyunda = true; D.EkranAcik = true; D.Rect = new Dikdortgen(0, 0, 1920, 1080); D.Acik = true;
        D.Hp = 82; D.Mp = 64; D.HpSayi = "7.410 / 9.025"; D.MpSayi = "866 / 1.354"; D.Seviye = 47; D.Tp = 38.42;
        D.Hedef = true; D.HedefAd = "Kulboynuz Savaşçısı"; D.HedefSv = 46; D.HedefTur = "normal"; D.HedefHp = 63; D.HedefHpSayi = (12600, 20000);
        D.Oldurme = 37; D.TpKazanc = 4.6; D.PotSay["hp"] = 12; D.PotSay["mp"] = 5;
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var f = new AnaForm(new Motor(), new Program.DevamBilgi(false, false, 0)) { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), Width = 1240, Height = 840 };
        f.zaman.Stop(); f.Show();
        for (int i = 0; i < f.tabs.TabPages.Count; i++)
        {
            f.tabs.SelectedIndex = i; f.Guncelle(); for (int n = 0; n < 6; n++) { Application.DoEvents(); Thread.Sleep(40); }
            using var b = new Bitmap(f.Width, f.Height); f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height));
            b.Save(Path.Combine(klasor, $"{i}-{f.tabs.TabPages[i].Baslik}.png".Replace(' ', '_')), ImageFormat.Png);
        }
        f.kapaniyor = true; f.Close();
    }
}
