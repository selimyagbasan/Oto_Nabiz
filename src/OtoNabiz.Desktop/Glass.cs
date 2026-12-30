using System.Drawing.Drawing2D;

namespace OtoNabiz.Desktop;

/// <summary>Ana pencerenin zemini: düz beyaz arka plan üzerinde çok hafif gri kart ve tablo yüzeyleri.</summary>
public static class Glass
{
    /// <summary>Kartların arkasındaki sayfa zemini.</summary>
    public static readonly Color BackdropColor = Color.White;

    /// <summary>Kart, menü, tablo ve grafik yüzeylerinin rengi: griye çok hafif kaymış beyaz.</summary>
    public static readonly Color CardColor = Color.FromArgb(244, 244, 244);

    /// <summary>Beyaz sayfa zeminini çizer.</summary>
    public static void PaintBackdrop(Control control, PaintEventArgs e) => Fill(control, e, BackdropColor);

    /// <summary>Kartın içini düz yüzey rengiyle doldurur.</summary>
    public static void PaintCard(Control control, PaintEventArgs e) => Fill(control, e, CardColor);

    /// <summary>Bu görünüm yalnız ana pencerede kullanılır; diyalog pencereleri normal temayla çizilir.</summary>
    public static bool IsActive(Control control) => control.FindForm() is MainForm;

    /// <summary>Yuvarlak köşeli yüzey: köşelerin dışında beyaz zemin, içinde kart rengi ve ince kenar.</summary>
    public static void PaintSheet(Control control, PaintEventArgs e, float radius)
    {
        PaintBackdrop(control, e);
        if (control.Width < 4 || control.Height < 4) return;
        var g = e.Graphics;
        using var path = DashTheme.Rounded(new RectangleF(0.5f, 0.5f, control.Width - 1.5f, control.Height - 1.5f), radius);
        using var fill = new SolidBrush(CardColor);
        using var edge = new Pen(DashTheme.Border);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillPath(fill, path);
        g.DrawPath(edge, path);
    }

    private static void Fill(Control control, PaintEventArgs e, Color color)
    {
        using var brush = new SolidBrush(color);
        e.Graphics.FillRectangle(brush, Rectangle.Intersect(e.ClipRectangle, control.ClientRectangle));
    }
}

/// <summary>Beyaz sayfa zemini.</summary>
public class BackdropPanel : Panel
{
    public BackdropPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => Glass.PaintBackdrop(this, e);

    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        Invalidate(true);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Invalidate(true);
    }
}

/// <summary>Kart yüzeyinin rengiyle dolu panel.</summary>
public sealed class GlassFillPanel : Panel
{
    public GlassFillPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => Glass.PaintCard(this, e);
}

/// <summary>Beyaz zeminli tablo yerleşimi (kartlar arasındaki boşluklar beyaz kalır).</summary>
public sealed class BackdropTable : TableLayoutPanel
{
    public BackdropTable()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => Glass.PaintBackdrop(this, e);
}
