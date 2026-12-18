using System.Drawing.Imaging;

namespace MiSABoT.Arayuz;

/// <summary>Derleme sunucusunda arayüz görüntüsü almak için: sahte değerlerle pencereyi çizer, her sayfayı PNG olarak kaydeder. Oyuna ve ağa dokunmaz.</summary>
public partial class AnaForm
{
    static bool Onizlemede;
    /// <summary>Her sayfayı iki pencere boyutunda, verilen ekran ölçeğinde çizer; yazı kesilmesi, çakışma ve taşmaları rapor.txt'ye yazar.</summary>
    public static void Onizle(string klasor, float olcek)
    {
        Directory.CreateDirectory(klasor); Onizlemede = true; Tema.Olcek(olcek, true);
        Ayarlar.Klasor = Path.Combine(Path.GetTempPath(), "misabot-onizleme") + Path.DirectorySeparatorChar; Directory.CreateDirectory(Ayarlar.Klasor);
        P.I = new WinPlatform(); Ayarlar.Yukle(); Vt.Hazirla();
        D.Hwnd = (IntPtr)1; D.Oyunda = true; D.EkranAcik = true; D.Rect = new Dikdortgen(0, 0, 1920, 1080); D.Acik = true;
        D.Hp = 82; D.Mp = 64; D.HpSayi = "7.410 / 9.025"; D.MpSayi = "866 / 1.354"; D.Seviye = 47; D.Tp = 38.42;
        D.Hedef = true; D.HedefAd = "Kulboynuz Savaşçısı"; D.HedefSv = 46; D.HedefTur = "normal"; D.HedefHp = 63; D.HedefHpSayi = (12600, 20000);
        D.Oldurme = 37; D.TpKazanc = 4.6; D.AracSn = 5400; D.PotSay["hp"] = 12; D.PotSay["mp"] = 5;
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var f = new AnaForm(new Motor(), new Program.DevamBilgi(false, false, 0)) { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), MaximumSize = new Size(8000, 8000) };
        f.zaman.Stop();
        if (olcek == 1f)
        {   // Gerçek pencere görünümü (çerçeveyle), ekrana sığan boyutta
            f.Size = new Size(1000, 680); f.Show(); f.Guncelle(); for (int n = 0; n < 8; n++) { Application.DoEvents(); Thread.Sleep(40); }
            using var b = new Bitmap(f.Width, f.Height); f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(klasor, "ekran-genel.png"), ImageFormat.Png); f.Hide();
        }
        // Form ekrandan büyük olamaz (Windows sınırı); içeriği pencere istemci alanı boyutunda bir panele taşıyıp öyle çiziyoruz.
        var kap = new Panel { BackColor = Tema.Bg, Font = f.Font, ForeColor = f.ForeColor }; while (f.Controls.Count > 0) kap.Controls.Add(f.Controls[0]); kap.CreateControl();
        var rapor = new List<string>(); int yuzde = (int)Math.Round(olcek * 100);
        foreach (var (w, h) in new[] { (1240, 840), (1000, 680) })
        {
            kap.Size = new Size(Tema.S(w - 16), Tema.S(h - 39)); kap.PerformLayout(); Application.DoEvents();
            for (int i = 0; i < f.tabs.TabPages.Count; i++)
            {
                f.tabs.SelectedIndex = i; f.Guncelle(); for (int n = 0; n < 6; n++) { Application.DoEvents(); Thread.Sleep(40); }
                var ad = $"{yuzde}-{w}x{h}-{i}-{f.tabs.TabPages[i].Baslik}".Replace(' ', '_');
                using (var b = new Bitmap(kap.Width, kap.Height)) { kap.DrawToBitmap(b, new Rectangle(0, 0, kap.Width, kap.Height)); b.Save(Path.Combine(klasor, ad + ".png"), ImageFormat.Png); }
                var once = rapor.Count; Denetle(f.tabs.TabPages[i], rapor);
                for (int k = once; k < rapor.Count; k++) rapor[k] = ad + " | " + rapor[k];
            }
        }
        File.AppendAllLines(Path.Combine(klasor, "rapor.txt"), rapor.Count == 0 ? new[] { $"{yuzde}%: sorun yok" } : rapor);
        f.kapaniyor = true; f.Close();
    }

    static string Ad(Control c) => $"{c.GetType().Name}'{(c.Text.Length > 0 ? c.Text.Replace("\n", " ").Substring(0, Math.Min(40, c.Text.Length)) : c.Name)}'";

    /// <summary>Görünür denetimlerde: yazı sığmıyor mu (KESİK: kırpılıyor, KISA: üç noktayla kısalıyor), kardeşler üst üste mi, alt denetim üstünden taşıyor mu.</summary>
    static void Denetle(Control c, List<string> r)
    {
        if (!c.Visible || c.Width <= 0 || c.Height <= 0) return;
        var t = c.Text ?? "";
        if (t.Length > 0)
        {
            int ic = 0; bool uc = false;
            switch (c)
            {
                case Label l when l.AutoSize && l.MaximumSize.Width > 0: break;
                case Label l when l.AutoSize: break;
                case Label l:
                    {
                        var z = TextRenderer.MeasureText(t, l.Font, new Size(Math.Max(1, l.ClientSize.Width - l.Padding.Horizontal), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                        if (z.Height > l.ClientSize.Height - l.Padding.Vertical + 2 || z.Width > l.ClientSize.Width - l.Padding.Horizontal + 2) r.Add($"{(l.AutoEllipsis ? "KISA" : "KESİK")} {Ad(c)} yazı {z.Width}x{z.Height} > alan {l.ClientSize.Width - l.Padding.Horizontal}x{l.ClientSize.Height - l.Padding.Vertical}");
                        break;
                    }
                case YDugme: ic = c.Width - Tema.S(8); uc = true; break;
                case Anahtar: ic = c.Width - Tema.S(38) - Tema.S(10); uc = true; break;
                case NavOge: ic = c.Width - Tema.S(62); uc = true; break;
                case ButtonBase or Gezgin: ic = c.Width - 16; break;
            }
            if (ic > 0 || c is YDugme or Anahtar or NavOge)
            {
                var yw = TextRenderer.MeasureText(t, c.Font).Width;
                if (yw > ic) r.Add($"{(uc ? "KISA" : "KESİK")} {Ad(c)} yazı {yw} > alan {ic}");
            }
        }
        if (c is Secici sc)
        {
            var alan = (c.Width - 2 * Tema.S(3)) / Math.Max(1, sc.Adlar.Length);
            foreach (var a in sc.Adlar) { var yw = TextRenderer.MeasureText(a, Tema.FKucuk).Width; if (yw > alan - 6) r.Add($"KISA Secici'{a}' yazı {yw} > alan {alan - 4}"); }
        }
        var gor = c.Controls.Cast<Control>().Where(x => x.Visible && x.Width > 0 && x.Height > 0).ToList();
        var sinir = c is ScrollableControl s && s.AutoScroll ? new Rectangle(0, 0, c.ClientSize.Width, int.MaxValue / 2) : c.ClientRectangle;
        if (c is not (DataGridView or PropertyGrid or NumericUpDown or ComboBox or TextBoxBase or ListBox or UpDownBase))
        {
            for (int i = 0; i < gor.Count; i++)
            {
                var b = gor[i].Bounds; if (c is ScrollableControl s2 && s2.AutoScroll) b.Offset(-s2.AutoScrollPosition.X, -s2.AutoScrollPosition.Y);
                if (b.Right > sinir.Right + 1 || b.Bottom > sinir.Bottom + 1 || b.Left < -1 || b.Top < -1) r.Add($"TAŞMA {Ad(gor[i])} {b} > {Ad(c)} {sinir.Size}");
                for (int j = i + 1; j < gor.Count; j++)
                {
                    var k = Rectangle.Intersect(gor[i].Bounds, gor[j].Bounds);
                    if (k.Width > 1 && k.Height > 1) r.Add($"ÇAKIŞMA {Ad(gor[i])} / {Ad(gor[j])} {k}");
                }
            }
        }
        foreach (var x in gor) Denetle(x, r);
    }
}
