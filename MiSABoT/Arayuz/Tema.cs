using System.ComponentModel;

namespace MiSABoT.Arayuz;

static class Tema
{
    public static readonly Color Bg = Color.FromArgb(24, 26, 31), Kart = Color.FromArgb(34, 37, 44), Kart2 = Color.FromArgb(46, 50, 59), Yazi = Color.FromArgb(230, 232, 236),
        Soluk = Color.FromArgb(140, 146, 158), Vurgu = Color.FromArgb(88, 166, 255), Yesil = Color.FromArgb(80, 200, 120), Sari = Color.FromArgb(240, 190, 70), Kirmizi = Color.FromArgb(235, 90, 90),
        Mavi = Color.FromArgb(70, 140, 240), Mor = Color.FromArgb(170, 120, 240);
    public static readonly Font F = new("Segoe UI", 9.5f), FKucuk = new("Segoe UI", 8f), FKalin = new("Segoe UI Semibold", 10f), FBuyuk = new("Segoe UI Semibold", 15f), FBaslik = new("Segoe UI Semibold", 8.5f);

    public static void Uygula(Control c)
    {
        c.BackColor = c is TextBox or ComboBox or NumericUpDown or ListBox or RichTextBox ? Kart2 : c is Button ? Kart2 : c.BackColor == Kart ? Kart : Bg;
        c.ForeColor = Yazi; if (c.Font == Control.DefaultFont) c.Font = F;
        if (c is Button b) { b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Color.FromArgb(70, 75, 88); b.Cursor = Cursors.Hand; }
        if (c is DataGridView g) Izgara(g);
        if (c is TabControl t) foreach (TabPage p in t.TabPages) { p.BackColor = Bg; p.ForeColor = Yazi; }
        foreach (Control x in c.Controls) Uygula(x);
    }

    public static void Izgara(DataGridView g)
    {
        g.BackgroundColor = Kart; g.GridColor = Kart2; g.BorderStyle = BorderStyle.None; g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Kart2, ForeColor = Soluk, Font = FBaslik, SelectionBackColor = Kart2 };
        g.DefaultCellStyle = new DataGridViewCellStyle { BackColor = Kart, ForeColor = Yazi, SelectionBackColor = Color.FromArgb(50, 80, 120), SelectionForeColor = Yazi };
        g.RowHeadersVisible = false; g.AllowUserToResizeRows = false; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
    }

    public static Label Etiket(string t, Font f = null, Color? r = null) => new() { Text = t, AutoSize = true, Font = f ?? F, ForeColor = r ?? Yazi, Margin = new Padding(3, 3, 3, 3) };
    public static Button Dugme(string t, Action a, int w = 0) { var b = new Button { Text = t, AutoSize = w == 0, Width = w > 0 ? w : 75, Height = 30, Margin = new Padding(3) }; b.Click += (_, _) => a(); return b; }

    public static Panel Kartla(string baslik, Control icerik)
    {
        var p = new Panel { BackColor = Kart, Padding = new Padding(12, 8, 12, 10), Dock = DockStyle.Top, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
        icerik.Dock = DockStyle.Top; p.Controls.Add(icerik);
        if (baslik != null) p.Controls.Add(new Label { Text = baslik.ToUpperInvariant(), Font = FBaslik, ForeColor = Soluk, Dock = DockStyle.Top, Height = 20 });
        return p;
    }

    public static string Sor(IWin32Window sahip, string baslik, string soru, string deger = "")
    {
        using var f = new Form { Text = baslik, Width = 460, Height = 160, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false };
        var l = new Label { Text = soru, Left = 12, Top = 12, Width = 420 }; var t = new TextBox { Left = 12, Top = 38, Width = 420, Text = deger };
        var ok = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Left = 276, Top = 72, Width = 75 }; var ip = new Button { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Left = 357, Top = 72, Width = 75 };
        f.Controls.AddRange(new Control[] { l, t, ok, ip }); f.AcceptButton = ok; f.CancelButton = ip; Uygula(f); f.BackColor = Bg;
        return f.ShowDialog(sahip) == DialogResult.OK ? t.Text.Trim() : null;
    }
}

/// <summary>Renkli ilerleme çubuğu (Windows temasından bağımsız).</summary>
sealed class Cubuk : Control
{
    double deger; public Color Renk = Tema.Vurgu;
    public double Deger { get => deger; set { var v = Uyum.Clamp(value, 0, 100); if (Math.Abs(v - deger) > 0.05) { deger = v; Invalidate(); } } }
    public Cubuk() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); Height = 14; }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Tema.Kart2); using var b = new SolidBrush(Renk);
        e.Graphics.FillRectangle(b, 0, 0, (int)(Width * deger / 100), Height);
    }
}
