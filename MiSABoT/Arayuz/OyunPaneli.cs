using System.Runtime.InteropServices;

namespace MiSABoT.Arayuz;

/// <summary>Oyun üstü panel: odak çalmaz, görev çubuğunda görünmez, yalnız oyun öndeyken görünür. Sürükleyerek taşınır.
/// Düğmeler: ana ekran, başlat/durdur, portal, köy, istatistik (basılı tutunca), özellik çipleri.</summary>
sealed class OyunPaneli : Form
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    readonly Motor m; Ayar a => Ayarlar.A;
    readonly Label metin = new() { AutoSize = true, ForeColor = Tema.Yazi, Font = new Font("Segoe UI", 9f), Margin = new Padding(8, 4, 8, 0) };
    readonly Label alt = new() { AutoSize = true, ForeColor = Tema.Soluk, Font = Tema.FKucuk, Margin = new Padding(8, 0, 8, 6) };
    readonly Dictionary<string, Label> cip = new(); Label bBas, bPortal, bKoy; Form istat;
    static readonly (string k, string ad)[] CIPLER = { ("hp_pot", "HP"), ("mp_pot", "MP"), ("rot", "Beceri"), ("buff_aktif", "Buff"), ("oto", "TAB"), ("alan", "Alan"), ("baglan", "Bağlan"), ("oyun_yard", "OyunY") };

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }

    public OyunPaneli(Motor m)
    {
        this.m = m; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; BackColor = Tema.Bg; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
        StartPosition = FormStartPosition.Manual; Location = new Point(a.Panel.X, a.Panel.Y); Opacity = Math.Clamp(a.Panel.Saydamlik, 0.3, 1);
        var k = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, BackColor = Tema.Bg };
        var ust = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Tema.Bg, Margin = new Padding(6, 5, 6, 0) };
        Dugme(ust, "⌂ Ana ekran", () => m.Istek.Enqueue("goster"), Tema.Vurgu);
        bBas = Dugme(ust, "▶ Başlat", () => m.AcKapa());
        bPortal = Dugme(ust, "Portal", () => m.Komut("portal " + (a.Otohedef.PortalMod switch { "kapali" => "acik", "acik" => "oto", _ => "kapali" }), false));
        bKoy = Dugme(ust, "Köy", () => m.Komut("koymod " + (a.KoyMod switch { "kapali" => "durdur", "durdur" => "don", _ => "kapali" }), false));
        var bi = Dugme(ust, "📊 İstatistik", null);
        bi.MouseDown += (_, _) => IstatAc(); bi.MouseUp += (_, _) => { istat?.Close(); istat = null; };
        var cl = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Tema.Bg, Margin = new Padding(6, 3, 6, 0) };
        foreach (var (an, ad) in CIPLER)
            cip[an] = Dugme(cl, ad, an == "oyun_yard" ? () => m.Komut("oyuny " + (a.OyunYard ? "kapali" : "oto"), false) : () => m.AnahtarYaz(an, !m.AnahtarOku(an)));
        k.Controls.AddRange(new Control[] { ust, cl, metin, alt }); Controls.Add(k);
        Point? tut = null;
        metin.MouseDown += (_, e) => tut = e.Location;
        metin.MouseMove += (_, e) => { if (tut is { } t && e.Button == MouseButtons.Left) Location = new Point(Location.X + e.X - t.X, Location.Y + e.Y - t.Y); };
        metin.MouseUp += (_, _) => { tut = null; a.Panel.X = Location.X; a.Panel.Y = Location.Y; Ayarlar.Kaydet(); };
    }

    Label Dugme(Control ust, string t, Action f, Color? r = null)
    {
        var l = new Label { Text = t, AutoSize = true, Font = Tema.FKucuk, ForeColor = r ?? Tema.Yazi, BackColor = Tema.Kart2, Padding = new Padding(5, 2, 5, 2), Margin = new Padding(0, 0, 3, 0), Cursor = Cursors.Hand };
        if (f != null) l.Click += (_, _) => f(); ust.Controls.Add(l); return l;
    }

    void IstatAc()
    {
        istat?.Close();
        istat = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, TopMost = true, StartPosition = FormStartPosition.Manual, Size = new Size(640, 360), Opacity = 0.92, BackColor = Tema.Bg };
        istat.Location = new Point(Right + 8, Top); istat.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = AnaForm.IstatCiz() }); istat.Show(this);
    }

    public void Yenile(AnaForm f, List<string> uyari)
    {
        bool goster = D.Oyunda;
        if (goster && !Visible) Show(); else if (!goster && Visible && istat == null) { Hide(); return; }
        if (!Visible) return;
        SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040);
        bBas.Text = D.Acik ? "■ Durdur" : "▶ Başlat"; bBas.ForeColor = D.Acik ? Tema.Kirmizi : Tema.Yesil;
        bPortal.Text = "Portal: " + a.Otohedef.PortalMod; bKoy.Text = "Köy: " + a.KoyMod;
        foreach (var (an, l) in cip) { bool ac = m.AnahtarOku(an); l.BackColor = ac ? Color.FromArgb(40, 90, 60) : Tema.Kart2; l.ForeColor = ac ? Tema.Yazi : Tema.Soluk; }
        var hiz = AnaForm.HudTpHiz(); string tp = Motor.TpKesinMetin();
        if (string.IsNullOrEmpty(tp)) tp = hiz is double h && h > 0 && D.Tp is double t ? $"TP %{t:0.00} · %{h:0.00}/dk · seviyeye ~{(int)((100 - t) / h / 60)} sa {(int)((100 - t) / h % 60)} dk" : $"TP %{(D.Tp is double t2 ? t2.ToString("0.00") : "-")} · hız hesaplanıyor…";
        if (a.OyunYard && D.OyBekle && D.Oy is { } oy) tp += $"\nOyun yardımcısı · {(oy.Kalan is int kl ? $"{kl / 3600} sa {kl % 3600 / 60} dk" : "-")} kaldı";
        var (hb, hc, _) = f.HedefVeri();
        var durum = D.Gozlem ? "GÖZLEM" : D.Donus ? "DÖNÜYOR" : D.Acik ? "ÇALIŞIYOR" : "DURDU";
        var sat = new List<string> { $"{durum}   HP %{D.Hp:0}  MP %{D.Mp:0}   Sv{D.Seviye?.ToString() ?? "-"}", tp, hb + (hc != "" ? "   " + hc : "") };
        sat.AddRange(f.OturumBilgi()); sat.Add(D.Mesaj.Length > 46 ? D.Mesaj[..46] : D.Mesaj); sat.AddRange(uyari.Take(1));
        sat.Add("F8 başlat/durdur · F7 rotasyon · F9 kalibre"); sat.Add($"{a.Alan.OgretTus.ToUpperInvariant()} alan merkezi · Ctrl+F10 yeniden · F10 kapat");
        var yeni = string.Join("\n", sat); if (metin.Text != yeni) metin.Text = yeni;
        alt.Text = $"v{Guncelleme.Surum} · " + (Guncelleme.Durum == "" ? (a.Guncelleme.Otomatik ? "güncelleme kontrolü bekleniyor" : "güncelleme kapalı") : Guncelleme.Durum);
    }
}
