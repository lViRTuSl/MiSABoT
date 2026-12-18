using System.Runtime.InteropServices;

namespace MiSABoT.Arayuz;

/// <summary>Derleme sunucusunda (Windows) arayüz otomasyon testi: pencereyi gerçekten açar, her sayfadaki her düğme/kutu/tablo için
/// "fare oraya tıklarsa bu denetime mi gider, etkin mi" denetler; Beceriler sayfasında gerçek fare tıklamalarıyla işlevleri dener.
/// Oyuna ve ağa dokunmaz (geçici ayar klasörü). Sonuç: klasör/arayuz_testi.txt, hata varsa çıkış kodu 1.</summary>
public partial class AnaForm
{
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern bool IsChild(IntPtr ust, IntPtr alt);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Point p);

    public static int ArayuzTesti(string klasor)
    {
        Directory.CreateDirectory(klasor); Onizlemede = true; Tema.Olcek(1f, true);
        Ayarlar.Klasor = Path.Combine(Path.GetTempPath(), "misabot-arayuz-testi") + Path.DirectorySeparatorChar;
        try { if (Directory.Exists(Ayarlar.Klasor)) Directory.Delete(Ayarlar.Klasor, true); } catch { }
        Directory.CreateDirectory(Ayarlar.Klasor);
        P.I = new WinPlatform(); Ayarlar.Yukle(); Vt.Hazirla();
        var a = Ayarlar.A; a.Uzak.Aktif = false;
        a.Rotasyon.Beceriler = new() { new() { Ad = "A", Tus = "1", Bekleme = 9 }, new() { Ad = "B", Tus = "2", Bekleme = 6 }, new() { Ad = "C", Tus = "F1", Bekleme = 12, Dovus = true } };
        D.Hwnd = IntPtr.Zero; D.Rect = null;
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var r = new List<string>(); int hata = 0;
        void Sonuc(bool ok, string s) { r.Add((ok ? "GEÇTİ  " : "HATA   ") + s); if (!ok) hata++; }
        var e = Screen.PrimaryScreen.WorkingArea;
        var f = new AnaForm(new Motor(), new Program.DevamBilgi(false, false, 0)) { StartPosition = FormStartPosition.Manual, Location = e.Location, TopMost = true };
        f.Size = new Size(Math.Min(1240, e.Width), Math.Min(840, e.Height)); f.zaman.Interval = 250;
        void Pompa(int ms) { var t0 = Environment.TickCount; while (Environment.TickCount - t0 < ms) { Application.DoEvents(); Thread.Sleep(15); } }
        bool Bekle(Func<bool> k, int ms = 1500) { var t0 = Environment.TickCount; while (Environment.TickCount - t0 < ms) { Application.DoEvents(); if (k()) return true; Thread.Sleep(20); } return k(); }
        f.Show(); f.Activate(); Pompa(600);
        r.Add($"Ekran {e.Width}x{e.Height}, pencere {f.Width}x{f.Height}");

        // Gerçek fare tıklaması; olmazsa denetime doğrudan fare iletisi (masaüstü girişi kapalı sunucular için) — ikisi de denetimin kendi koduyla işlenir.
        string Tikla(Control c, Point ic, Func<bool> sonra)
        {
            var ek = c.PointToScreen(ic); SetCursorPos(ek.X, ek.Y); Pompa(60);
            mouse_event(0x02, 0, 0, 0, UIntPtr.Zero); Pompa(40); mouse_event(0x04, 0, 0, 0, UIntPtr.Zero);
            if (Bekle(sonra)) return "fare";
            var h = WindowFromPoint(ek); var p = ek; ScreenToClient(h, ref p); var l = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF));
            PostMessage(h, 0x201, (IntPtr)1, l); Pompa(40); PostMessage(h, 0x202, IntPtr.Zero, l);
            return Bekle(sonra) ? "ileti" : null;
        }
        bool Ulasir(Control c, out string neden)
        {
            neden = "";
            if (!f.Enabled) { neden = "pencere kilitli (açık mesaj kutusu?)"; return false; }
            if (!c.Enabled || !IsWindowEnabled(c.Handle)) { neden = "devre dışı"; return false; }
            // Denetimin sayfada görünen kısmının ortası (sayfa kaydırılınca kesilen kısım hariç)
            var gor = c.RectangleToScreen(c.ClientRectangle);
            for (var p = c.Parent; p != null; p = p.Parent) gor.Intersect(p.RectangleToScreen(p.ClientRectangle));
            gor.Intersect(e); if (gor.Width < 3 || gor.Height < 3) { neden = "görünmüyor"; return true; }
            var ek = new Point(gor.X + gor.Width / 2, gor.Y + gor.Height / 2);
            var h = WindowFromPoint(ek); if (h == c.Handle || IsChild(c.Handle, h)) return true;
            var ust = Control.FromChildHandle(h); neden = $"tıklama başka denetime gidiyor: {(ust == null ? h.ToString() : Ad(ust))}"; return false;
        }
        static bool Etkilesimli(Control c) => c is YDugme or Anahtar or Secici or ComboBox or NumericUpDown or DataGridView or TextBox or CheckBox or RadioButton or PropertyGrid or Button;
        IEnumerable<Control> Tum(Control c) { foreach (Control x in c.Controls) { yield return x; foreach (var y in Tum(x)) yield return y; } }

        // 1) Her sayfa: her etkileşimli denetim görünür olunca fareyle ulaşılabilir ve etkin mi
        for (int i = 0; i < f.tabs.TabPages.Count; i++)
        {
            f.tabs.SelectedIndex = i; Pompa(250); var sy = f.tabs.TabPages[i]; int say = 0, kotu = 0;
            foreach (var c in Tum(sy).Where(x => Etkilesimli(x) && !(x.Parent is NumericUpDown or ComboBox or PropertyGrid)).ToList())
            {
                if (!c.Visible || c.Width < 4 || c.Height < 4 || !Tum(sy).Contains(c)) continue;
                var gorunur = true; for (var p = c; p != null && p != sy; p = p.Parent) if (!p.Visible) gorunur = false; if (!gorunur) continue;
                sy.ScrollControlIntoView(c); Pompa(30); say++;
                if (!Ulasir(c, out var nd0)) { kotu++; Sonuc(false, $"{sy.Baslik}: {Ad(c)} → {nd0}"); }
            }
            Sonuc(kotu == 0, $"{sy.Baslik}: {say} denetim tıklanabilir");
        }

        // 2) Beceriler sayfası işlevleri (gerçek tıklamayla)
        var bi = Enumerable.Range(0, f.tabs.TabPages.Count).First(i => f.tabs.TabPages[i].Baslik == "Beceriler"); f.tabs.SelectedIndex = bi; Pompa(300);
        var sb = f.tabs.TabPages[bi]; var g = f.gRot; sb.ScrollControlIntoView(g); Pompa(100);
        Sonuc(f.cbProfil.SelectedItem != null && f.cbProfil.Text != "", $"Profil kutusu dolu: '{f.cbProfil.Text}'");
        Sonuc(g.Rows.Count >= 3 && $"{g.Rows[0].Cells["Ad"].Value}" == "A", $"Rotasyon tablosu bağlı ({g.Rows.Count} satır)");
        string Kol(string ad) => g.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == ad).Name;
        Point Hucre(string kol, int sat) { var rc = g.GetCellDisplayRectangle(g.Columns[Kol(kol)].Index, sat, false); return new Point(rc.X + rc.Width / 2, rc.Y + rc.Height / 2); }
        var l = a.Rotasyon.Beceriler;
        foreach (var (kol, ad) in new[] { ("Aktif", "Aktif"), ("Dovus", "Yalnız dövüşte") })
            for (int s = 0; s < 2; s++)
            {
                bool once = kol == "Aktif" ? l[s].Aktif : l[s].Dovus;
                var yk = Tikla(g, Hucre(kol, s), () => (kol == "Aktif" ? l[s].Aktif : l[s].Dovus) != once);
                Sonuc(yk != null, $"{ad} kutusu {s + 1}. satır tıklayınca değişti ({yk ?? "değişmedi"})");
                if (yk != null) Tikla(g, Hucre(kol, s), () => (kol == "Aktif" ? l[s].Aktif : l[s].Dovus) == once);
            }
        var kayitli = File.Exists(Ayarlar.Dosya) ? File.ReadAllText(Ayarlar.Dosya) : ""; Sonuc(kayitli.Contains("\"Ad\": \"A\""), "Tablo değişikliği ayar dosyasına kaydedildi");
        YDugme Dugme(string t) => Tum(sb).OfType<YDugme>().First(d => d.Text == t);
        Tikla(g, Hucre("Ad", 1), () => g.CurrentRow?.Index == 1);
        var dA = Dugme("Aşağı"); sb.ScrollControlIntoView(dA); Pompa(50);
        var yA = Tikla(dA, new Point(dA.Width / 2, dA.Height / 2), () => l[2].Ad == "B");
        Sonuc(y(yA), $"Aşağı düğmesi satırı taşıdı ({yA ?? "taşımadı"}): {string.Join(",", l.Select(x => x.Ad))}");
        var dY = Dugme("Yukarı"); var yY = Tikla(dY, new Point(dY.Width / 2, dY.Height / 2), () => l[1].Ad == "B");
        Sonuc(y(yY), $"Yukarı düğmesi satırı taşıdı ({yY ?? "taşımadı"}): {string.Join(",", l.Select(x => x.Ad))}");
        var n = f.nMinHp; var n0 = n.Value; var yN = Tikla(n, new Point(n.Width - 6, 4), () => n.Value != n0);
        Sonuc(y(yN) && a.Rotasyon.MinHp == (double)n.Value, $"HP durdur kutusu arttı ({yN ?? "değişmedi"}) → {n.Value}");
        var dO = Dugme("Becerileri oyundan öğren"); var yO = Tikla(dO, new Point(dO.Width / 2, dO.Height / 2), () => f.lBeceriDurum.Visible);
        Sonuc(y(yO), $"Becerileri oyundan öğren tepki verdi ({yO ?? "tepki yok"}): {f.lBeceriDurum.Text}");
        var bitti = Bekle(() => f.SonBilgi.Contains("Oyun penceresi"), 6000);
        Sonuc(bitti && f.Enabled, $"Öğrenme bitince pencere kilitlenmedi, sonuç alt şeritte: '{f.SonBilgi}'");
        var dS = Dugme("Seçili tuşun simgesini öğret"); f.gSur.ClearSelection(); f.gSur.CurrentCell = null; sb.ScrollControlIntoView(dS); Pompa(50);
        var yS = Tikla(dS, new Point(dS.Width / 2, dS.Height / 2), () => f.SonBilgi.StartsWith("Önce Sürekli"));
        Sonuc(y(yS) && f.Enabled, $"Simge öğret (satır seçilmeden) uyarı verdi, pencere açık ({yS ?? "tepki yok"})");
        f.lBilgi.Visible = false; Pompa(50);
        foreach (var x in Tum(sb).Where(x => Etkilesimli(x) && !(x.Parent is NumericUpDown or ComboBox)).ToList()) if (x.Visible) { sb.ScrollControlIntoView(x); Pompa(20); if (!Ulasir(x, out var nd)) Sonuc(false, $"İşlemlerden sonra {Ad(x)} → {nd}"); }
        static bool y(string s) => s != null;

        File.WriteAllLines(Path.Combine(klasor, "arayuz_testi.txt"), r.Append(hata == 0 ? "SONUÇ: tümü geçti" : $"SONUÇ: {hata} hata"));
        f.kapaniyor = true; f.Close(); return hata == 0 ? 0 : 1;
    }
}
