using System.Drawing.Drawing2D;

namespace OtoNabiz.Desktop;

/// <summary>Genel bakış panelinin renk ve yazı tipi ölçüleri (beyaz kart, ince kenarlık, gri zemin).</summary>
public static class DashTheme
{
    public static readonly Color Page = Color.FromArgb(244, 245, 247);
    public static readonly Color Card = Color.White;
    public static readonly Color Border = Color.FromArgb(228, 228, 231);
    public static readonly Color Outline = Color.FromArgb(190, 194, 202);
    public static readonly Color Text = Color.FromArgb(24, 24, 27);
    public static readonly Color Muted = Color.FromArgb(113, 113, 122);
    public static readonly Color Brand = Color.FromArgb(30, 58, 95);
    public static readonly Color Accent = Color.FromArgb(232, 112, 26);
    public static readonly Color Positive = Color.FromArgb(5, 150, 105);
    public static readonly Color Negative = Color.FromArgb(220, 38, 38);
    public static readonly Color Live = Color.FromArgb(16, 185, 129);

    public static readonly Font Title = new("Segoe UI Semibold", 11f);
    public static readonly Font Body = new("Segoe UI", 9.5f);
    public static readonly Font Small = new("Segoe UI", 8.5f);
    public static readonly Font Big = new("Segoe UI Semibold", 22f);
    public static readonly Font Medium = new("Segoe UI Semibold", 16f);

    public const int Radius = 10;

    /// <summary>İki rengin karışımı: 0 ilk renk, 1 ikinci renk.</summary>
    public static Color Mix(Color a, Color b, float amount) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * amount), (int)(a.G + (b.G - a.G) * amount), (int)(a.B + (b.B - a.B) * amount));

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>
/// Başlık + açıklama + isteğe bağlı sağ üst rozetten oluşan yuvarlak köşeli kart.
/// İçerik <see cref="Body"/> paneline eklenir.
/// </summary>
public sealed class DashCard : Panel
{
    private const int HeaderPadding = 16;
    private readonly bool separator;
    private Control? badge;
    private string title;
    private string description;

    public Panel Body { get; } = new GlassFillPanel { Dock = DockStyle.Fill };

    /// <summary>Başlık büyük sayı olarak gösterilecekse (ör. "6.900 TL") <see cref="DashTheme.Big"/>.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Font TitleFont { get; set; } = DashTheme.Title;

    public DashCard(string title, string description, bool separator = true, int headerHeight = 64)
    {
        this.title = title;
        this.description = description;
        this.separator = separator;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = DashTheme.Page;
        Margin = new Padding(8);
        Padding = new Padding(1, headerHeight, 1, DashTheme.Radius);
        Controls.Add(Body);
    }

    /// <summary>Başlık satırının sağına yerleştirilen kontrol (ör. değişim rozeti).</summary>
    public void SetBadge(Control control)
    {
        badge = control;
        badge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        badge.Location = new Point(Width - badge.Width - HeaderPadding, HeaderPadding);
        Controls.Add(badge);
        badge.BringToFront();
    }

    public void SetText(string newTitle, string newDescription)
    {
        title = newTitle;
        description = newDescription;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) => Glass.PaintSheet(this, e, DashTheme.Radius);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        using var border = new Pen(Color.FromArgb(40, 24, 24, 27));
        var textWidth = Width - 2 * HeaderPadding - (badge is { Visible: true } ? badge.Width + 12 : 0);
        var titleHeight = TitleFont.Height + 2;
        TextRenderer.DrawText(g, title, TitleFont, new Rectangle(HeaderPadding, 12, textWidth, titleHeight),
            DashTheme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, description, DashTheme.Small, new Rectangle(HeaderPadding, 14 + titleHeight, textWidth, 20),
            DashTheme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        if (separator) g.DrawLine(border, 1, Padding.Top - 1, Width - 2, Padding.Top - 1);
    }
}

/// <summary>Önceki döneme göre yüzde değişimi gösteren yeşil/kırmızı rozet.</summary>
public sealed class DeltaBadge : Control
{
    private double? change;
    private string suffix = "";

    public DeltaBadge()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = DashTheme.Card;
        Font = DashTheme.Small;
        Size = new Size(140, 24);
    }

    /// <summary>Değişim null ise rozet "karşılaştırma yok" olarak gri gösterilir.</summary>
    public void SetValue(double? value, string label = "")
    {
        change = value;
        suffix = label;
        Width = TextRenderer.MeasureText(Text0(), Font).Width + 26;
        Invalidate();
    }

    private string Text0() => change is { } c
        ? $"{(c > 0 ? "▲" : c < 0 ? "▼" : "•")} {(c > 0 ? "+" : "")}{c:0.#}%{(suffix.Length > 0 ? " " + suffix : "")}"
        : "– önceki dönem yok";

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Glass.PaintCard(this, e);
        var color = change switch { > 0 => DashTheme.Positive, < 0 => DashTheme.Negative, _ => DashTheme.Muted };
        using var path = DashTheme.Rounded(new RectangleF(0, 0, Width - 1, Height - 1), 6);
        using var back = new SolidBrush(Color.FromArgb(26, color));
        g.FillPath(back, path);
        TextRenderer.DrawText(g, Text0(), Font, ClientRectangle, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

/// <summary>
/// Etiket + değer satırları; satırın arkasında payı kadar dolan açık renkli çubuk bulunur.
/// Doluluğu sıfır olan listeler düz anahtar–değer listesi gibi görünür.
/// </summary>
public sealed class ShareBarList : Control
{
    private const int RowHeight = 38;
    private const int Gap = 3;
    private const int SidePadding = 12;
    private IReadOnlyList<ShareItem> items = [];

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = DashTheme.Brand;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string EmptyText { get; set; } = "Kayıt yok";

    public ShareBarList()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        BackColor = DashTheme.Card;
        Font = DashTheme.Body;
    }

    public void SetItems(IReadOnlyList<ShareItem> list)
    {
        items = list;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Glass.PaintCard(this, e);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (items.Count == 0)
        {
            TextRenderer.DrawText(g, EmptyText, DashTheme.Small, ClientRectangle, DashTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        using var fill = new SolidBrush(Color.FromArgb(36, FillColor));
        var y = Gap;
        foreach (var item in items)
        {
            var row = new Rectangle(SidePadding, y, Width - 2 * SidePadding, RowHeight);
            if (item.Percent > 0)
            {
                var width = (float)Math.Max(6, row.Width * Math.Min(100, item.Percent) / 100);
                using var bar = DashTheme.Rounded(new RectangleF(row.X, row.Y, width, row.Height), 6);
                g.FillPath(fill, bar);
            }
            var text = Rectangle.Inflate(row, -10, 0);
            var valueWidth = TextRenderer.MeasureText(item.ValueText, DashTheme.Small).Width;
            TextRenderer.DrawText(g, item.Label, Font, new Rectangle(text.X, text.Y, text.Width - valueWidth - 8, text.Height),
                DashTheme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, item.ValueText, DashTheme.Small, text, DashTheme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.SingleLine);
            y += RowHeight + Gap;
        }
    }
}

/// <summary>
/// Gösterge bloğu: üstte başlık ve açıklama, altta büyük değer ve hemen yanında değişim rozeti
/// (template'teki Web Vitals satırının karşılığı).
/// </summary>
public sealed class MetricBlock : Control
{
    private const int TextLeft = 14;
    private const int ValueTop = 22;
    private readonly DeltaBadge badge = new();
    private readonly string caption;
    private readonly string detail;
    private string value = "-";

    public MetricBlock(string caption, string detail)
    {
        this.caption = caption;
        this.detail = detail;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Fill;
        BackColor = DashTheme.Card;
        Controls.Add(badge);
    }

    public void SetValue(string text, double? change, string changeLabel, bool showBadge = true)
    {
        value = text;
        badge.Visible = showBadge;
        badge.SetValue(change, changeLabel);
        var valueWidth = TextRenderer.MeasureText(value, DashTheme.Medium).Width;
        badge.Location = new Point(TextLeft + valueWidth + 6, ValueTop + 6);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Glass.PaintCard(this, e);
        var head = TextRenderer.MeasureText(caption, DashTheme.Body);
        TextRenderer.DrawText(g, caption, DashTheme.Body, new Point(TextLeft, 2), DashTheme.Text);
        TextRenderer.DrawText(g, "· " + detail, DashTheme.Small, new Point(TextLeft + head.Width, 4), DashTheme.Muted);
        TextRenderer.DrawText(g, value, DashTheme.Medium, new Point(TextLeft - 2, ValueTop), DashTheme.Text);
    }
}
