using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using DevExpress.LookAndFeel;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace OtoNabiz.Desktop;

/// <summary>
/// DevExpress düğmesini oval çizer ve fareyle üzerine gelince kısa bir renk geçişi uygular.
/// Basılma rengi beklemeden görünür. Her karede yalnız düğmenin kendi alanı yeniden çizilir.
/// </summary>
public sealed class OvalButton
{
    private const int IconGap = 6;
    private static readonly ConditionalWeakTable<SvgImage, Dictionary<Size, Image>> IconCache = [];
    private static readonly ImageAttributes WhiteIcon = CreateWhiteIcon();
    private static readonly ParentPainter Background = new();

    private readonly SimpleButton button;
    private readonly bool primary;
    private readonly Fade hover;
    private bool pressed;

    private OvalButton(SimpleButton button, bool primary)
    {
        this.button = button;
        this.primary = primary;
        hover = new Fade(button.Invalidate);
    }

    /// <param name="primary">Ekranın ana işlemi (Giriş yap, Kaydet) için koyu dolgu.</param>
    public static SimpleButton Apply(SimpleButton button, bool primary = false)
    {
        // Düz stil: temanın kendi (daha ağır) düğme çizimi ve animasyonu devreye girmez.
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.SetStyle(LookAndFeelStyle.Flat, useWindowsXPTheme: false, useDefaultLookAndFeel: false);
        new OvalButton(button, primary).Attach();
        return button;
    }

    private void Attach()
    {
        button.Paint += (_, e) => Draw(e.Graphics);
        button.MouseEnter += (_, _) => hover.To(true);
        button.MouseLeave += (_, _) => hover.To(false);
        button.MouseDown += (_, e) => Press(e.Button == MouseButtons.Left);
        button.MouseUp += (_, _) => Press(false);
        button.EnabledChanged += (_, _) =>
        {
            pressed = false;
            hover.To(button.Enabled && button.IsHandleCreated && button.ClientRectangle.Contains(button.PointToClient(Control.MousePosition)), instant: true);
        };
    }

    private void Press(bool on)
    {
        pressed = on;
        button.Invalidate();
    }

    private void Draw(Graphics g)
    {
        Background.PaintBehind(button, g);
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var (fill, border, text) = Colors();
        var bounds = new RectangleF(1, 1, button.Width - 2, button.Height - 2);
        using (var path = DashTheme.Rounded(bounds, Math.Min(bounds.Width, bounds.Height) / 2))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border, button.Focused ? 2f : 1f))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
        g.Restore(state);
        DrawContent(g, text);
    }

    private (Color Fill, Color Border, Color Text) Colors()
    {
        if (!button.Enabled) return (DashTheme.Page, DashTheme.Border, DashTheme.Muted);
        var normal = primary ? DashTheme.Brand : DashTheme.Card;
        var hot = primary ? DashTheme.Mix(DashTheme.Brand, Color.White, 0.18f) : DashTheme.Mix(Color.White, DashTheme.Brand, 0.12f);
        var down = primary ? DashTheme.Mix(DashTheme.Brand, Color.Black, 0.25f) : DashTheme.Mix(Color.White, DashTheme.Brand, 0.28f);
        var edge = primary ? down : DashTheme.Mix(DashTheme.Outline, DashTheme.Brand, button.Focused ? 1f : hover.Value);
        return (pressed ? down : DashTheme.Mix(normal, hot, hover.Value), edge, primary ? Color.White : DashTheme.Text);
    }

    /// <summary>Simge ve yazıyı birlikte ortalar.</summary>
    private void DrawContent(Graphics g, Color color)
    {
        const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        var font = button.Font;
        var textWidth = TextRenderer.MeasureText(g, button.Text, font, new Size(int.MaxValue, int.MaxValue), flags).Width;
        var icon = button.ImageOptions.SvgImage is { } svg ? Icon(svg, button.ImageOptions.SvgImageSize) : null;
        var iconWidth = icon == null ? 0 : icon.Width + (textWidth > 0 ? IconGap : 0);
        var x = Math.Max(4, (button.Width - iconWidth - textWidth) / 2);
        if (icon != null)
        {
            var target = new Rectangle(x, (button.Height - icon.Height) / 2, icon.Width, icon.Height);
            // Koyu dolguda renkli simge seçilmez; aynı simge beyaz çizilir.
            g.DrawImage(icon, target, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, primary && button.Enabled ? WhiteIcon : null);
        }
        TextRenderer.DrawText(g, button.Text, font, new Rectangle(x + iconWidth, 0, button.Width - x - iconWidth - 2, button.Height), color, flags | TextFormatFlags.EndEllipsis);
    }

    private static ImageAttributes CreateWhiteIcon()
    {
        var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix([[0, 0, 0, 0, 0], [0, 0, 0, 0, 0], [0, 0, 0, 0, 0], [0, 0, 0, 1, 0], [1, 1, 1, 0, 1]]));
        return attributes;
    }

    /// <summary>SVG her karede yeniden işlenmesin diye bitmap olarak saklanır.</summary>
    private static Image Icon(SvgImage svg, Size size)
    {
        var sizes = IconCache.GetOrCreateValue(svg);
        if (!sizes.TryGetValue(size, out var image)) sizes[size] = image = SvgBitmap.Create(svg).Render(size, null);
        return image;
    }

    /// <summary>Oval köşelerin dışında düğmenin arkasındaki yüzeyi (cam kart, pencere zemini) gösterir.</summary>
    private sealed class ParentPainter : Control
    {
        public void PaintBehind(Control child, Graphics g)
        {
            if (child.Parent is not { } parent) return;
            var state = g.Save();
            g.TranslateTransform(-child.Left, -child.Top);
            using (var e = new PaintEventArgs(g, child.Bounds))
            {
                InvokePaintBackground(parent, e);
                InvokePaint(parent, e);
            }
            g.Restore(state);
        }
    }
}
