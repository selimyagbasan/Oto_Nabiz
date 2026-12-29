using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using DevExpress.Utils.Svg;

namespace OtoNabiz.Desktop;

/// <param name="Fill">Fare üzerinde değilken dolgu.</param>
/// <param name="Accent">Noktanın ve büyüyerek düğmeyi kaplayan dairenin rengi.</param>
public readonly record struct HoverColors(Color Fill, Color Border, Color Text, Color Accent, bool WhiteIcon = false);

/// <summary>
/// "Interactive hover button" etkisi (21st.dev, @dillionverma) için GDI+ çizimi: simgenin ya da noktanın
/// yerinden büyüyen daire ovali kaplar, yazı sağa kayarak söner, yerine beyaz yazı ve ok gelir.
/// Hem düğmeler hem sol menü bununla çizilir.
/// </summary>
public static class HoverArt
{
    private const int Slide = 48;
    private const int DotSize = 8;
    private const int Gap = 6;
    private const int ArrowSize = 12;
    private const TextFormatFlags TextFlags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
        | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
    private static readonly ConditionalWeakTable<SvgImage, Dictionary<Size, Image>> IconCache = [];

    /// <param name="amount">0: normal görünüm, 1: fare üzerindeki görünüm.</param>
    /// <param name="left">Yazı ortalanmayacaksa içeriğin soldan uzaklığı (menü).</param>
    public static void Draw(Graphics g, RectangleF bounds, string text, Font font, Image? icon, HoverColors colors, float amount, int? left = null, float borderWidth = 1.5f)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        using var oval = DashTheme.Rounded(bounds, Math.Min(bounds.Width, bounds.Height) / 2);
        using (var fill = new SolidBrush(amount >= 1 ? colors.Accent : colors.Fill)) g.FillPath(fill, oval);

        g.SetClip(oval, CombineMode.Intersect);
        var textWidth = TextRenderer.MeasureText(g, text, font, new Size(int.MaxValue, int.MaxValue), TextFlags).Width;
        var markWidth = icon?.Width ?? DotSize;
        var x = bounds.X + (left ?? Math.Max(Gap, (bounds.Width - markWidth - Gap - textWidth) / 2));
        if (amount < 1) DrawRest(g, bounds, text, font, icon, colors, amount, x, markWidth);
        if (amount > 0 || icon == null) DrawCircle(g, bounds, colors.Accent, amount, x + markWidth / 2f, icon == null);
        if (amount > 0) DrawHover(g, bounds, text, font, colors.Accent, amount, textWidth);
        g.Restore(state);

        // Kenar en son çizilir; kırpmanın tırtıklı sınırını örter.
        state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        using (var pen = new Pen(DashTheme.Mix(colors.Border, colors.Accent, amount), borderWidth)) g.DrawPath(pen, oval);
        g.Restore(state);
    }

    private static void DrawRest(Graphics g, RectangleF bounds, string text, Font font, Image? icon, HoverColors colors, float amount, float x, int markWidth)
    {
        if (icon != null)
        {
            using var look = IconLook(1 - amount, colors.WhiteIcon);
            var target = new Rectangle((int)x, (int)(bounds.Y + (bounds.Height - icon.Height) / 2), icon.Width, icon.Height);
            g.DrawImage(icon, target, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, look);
        }
        var start = (int)(x + markWidth + Gap + Slide * amount);
        DrawText(g, text, font, start, bounds, DashTheme.Mix(colors.Text, colors.Fill, amount), amount == 0);
    }

    private static void DrawCircle(Graphics g, RectangleF bounds, Color color, float amount, float dotX, bool hasDot)
    {
        var centerX = dotX + (bounds.X + bounds.Width / 2 - dotX) * amount;
        var centerY = bounds.Y + bounds.Height / 2;
        var small = hasDot ? DotSize / 2f : 0f;
        var full = MathF.Sqrt(bounds.Width * bounds.Width + bounds.Height * bounds.Height) / 2 + 2;
        var radius = small + (full - small) * amount;
        using var circle = new GraphicsPath();
        circle.AddEllipse(centerX - radius, centerY - radius, radius * 2, radius * 2);
        using var brush = new SolidBrush(color);
        g.FillPath(brush, circle);
        if (amount > 0) g.SetClip(circle, CombineMode.Intersect); // Beyaz yazı yalnız dairenin içinde görünür.
    }

    private static void DrawHover(Graphics g, RectangleF bounds, string text, Font font, Color back, float amount, int textWidth)
    {
        var color = DashTheme.Mix(back, Color.White, amount);
        var x = bounds.X + Math.Max(Gap, (bounds.Width - textWidth - Gap - ArrowSize) / 2) + Slide * (1 - amount);
        DrawText(g, text, font, (int)x, bounds, color, ellipsis: false);
        var tip = new PointF((int)x + textWidth + Gap + ArrowSize, bounds.Y + bounds.Height / 2);
        const float head = ArrowSize * 0.4f;
        using var pen = new Pen(color, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLine(pen, tip.X - ArrowSize, tip.Y, tip.X, tip.Y);
        g.DrawLines(pen, [new PointF(tip.X - head, tip.Y - head), tip, new PointF(tip.X - head, tip.Y + head)]);
    }

    private static void DrawText(Graphics g, string text, Font font, int x, RectangleF bounds, Color color, bool ellipsis)
    {
        var area = new Rectangle(x, (int)bounds.Y, Math.Max(1, (int)bounds.Right - x - 2), (int)bounds.Height);
        TextRenderer.DrawText(g, text, font, area, color, ellipsis ? TextFlags | TextFormatFlags.EndEllipsis : TextFlags);
    }

    /// <summary>Simgenin saydamlığı; koyu dolguda seçilsin diye istenirse beyaz.</summary>
    private static ImageAttributes IconLook(float opacity, bool white)
    {
        var keep = white ? 0f : 1f;
        var add = white ? 1f : 0f;
        var look = new ImageAttributes();
        look.SetColorMatrix(new ColorMatrix([[keep, 0, 0, 0, 0], [0, keep, 0, 0, 0], [0, 0, keep, 0, 0], [0, 0, 0, opacity, 0], [add, add, add, 0, 1]]));
        return look;
    }

    /// <summary>SVG her karede yeniden işlenmesin diye bitmap olarak saklanır.</summary>
    public static Image Icon(SvgImage svg, Size size)
    {
        var sizes = IconCache.GetOrCreateValue(svg);
        if (!sizes.TryGetValue(size, out var image)) sizes[size] = image = SvgBitmap.Create(svg).Render(size, null);
        return image;
    }
}
