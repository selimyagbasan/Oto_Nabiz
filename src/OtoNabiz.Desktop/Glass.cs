namespace OtoNabiz.Desktop;

/// <summary>
/// Buzlu cam (frosted glass) görünümü. WinForms'ta canlı bulanıklık olmadığı için arka plan
/// görseli önceden bulanıklaştırılmıştır (Assets/workshop_bg.jpg). Her kontrol, formdaki konumuna
/// karşılık gelen görsel parçasını çizer; böylece görsel sabit durur ve kartlar onun üstünde
/// yarı saydam beyaz katman gibi görünür.
/// </summary>
public static class Glass
{
    /// <summary>Kartların beyaz perde opaklığı (0–255). Yüksek değer = daha okunur, daha az saydam.</summary>
    public const int CardAlpha = 200;

    private static readonly Image? Source = LoadImage();
    private static readonly object Sync = new();
    private static Size cacheSize;
    private static Bitmap? plain;
    private static Bitmap? veiled;

    /// <summary>Kartın içindeki DevExpress kontrollerine (grafik, tablo) verilen yaklaşık cam rengi.</summary>
    public static readonly Color CardColor = Blend(AverageColor(), Color.White, CardAlpha / 255.0);

    /// <summary>Kontrolün arkasına, formdaki konumuna denk gelen arka plan parçasını çizer.</summary>
    public static void PaintBackdrop(Control control, PaintEventArgs e) => Blit(control, e, veil: false);

    /// <summary>Arka plan + yarı saydam beyaz perde: cam kartın içi (perde önceden işlenmiş görselden tek kopya).</summary>
    public static void PaintCard(Control control, PaintEventArgs e) => Blit(control, e, veil: true);

    /// <summary>Cam görünüm yalnız ana pencerede kullanılır; diyalog pencereleri normal temayla çizilir.</summary>
    public static bool IsActive(Control control) => control.FindForm() is MainForm;

    /// <summary>
    /// Yuvarlak köşeli cam yüzey: köşelerin dışında arka plan, içinde beyaz perde, ince koyu kenar ve
    /// içte parlak çizgi. Kartlar ve sayfa yüzeyleri bununla çizilir.
    /// </summary>
    public static void PaintSheet(Control control, PaintEventArgs e, float radius)
    {
        var g = e.Graphics;
        var w = control.Width;
        var h = control.Height;
        var form = control.FindForm();
        if (form == null || Source == null || w < 4 || h < 4)
        {
            PaintSheetPlain(control, e, radius);
            return;
        }
        // Yüzeyin büyük kısmı tek bir hızlı kopya (perdeli görsel); yumuşatmalı çizim yalnız köşelerde.
        PaintCard(control, e);
        var offset = Offset(form, control);
        var corner = (int)Math.Ceiling(radius) + 2;
        // e.ClipRectangle gerçek yenilenen bölgedir; g.ClipBounds saydam alt kontrol çizimlerinde sonsuz döner.
        var clip = e.ClipRectangle;
        using var path = DashTheme.Rounded(new RectangleF(0.5f, 0.5f, w - 1.5f, h - 1.5f), radius);
        foreach (var square in new[]
        {
            new Rectangle(0, 0, corner, corner), new Rectangle(w - corner, 0, corner, corner),
            new Rectangle(0, h - corner, corner, corner), new Rectangle(w - corner, h - corner, corner, corner)
        })
        {
            if (!square.IntersectsWith(clip)) continue;
            BlitArea(g, Cached(form.ClientSize, veil: false), Rectangle.Intersect(square, clip), offset);
            var source = new Rectangle(square.X + offset.X, square.Y + offset.Y, square.Width, square.Height);
            source.Intersect(new Rectangle(Point.Empty, form.ClientSize));
            if (source.IsEmpty) continue;
            // Yalnız köşe parçası kadar doku: tam pencere görselini kopyalamaz.
            using var fill = new TextureBrush(Cached(form.ClientSize, veil: true), source);
            fill.TranslateTransform(source.X - offset.X, source.Y - offset.Y);
            var state = g.Save();
            g.SetClip(square, System.Drawing.Drawing2D.CombineMode.Intersect);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillPath(fill, path);
            g.Restore(state);
        }
        // Kenar çizgileri yalnız yenilenen bölge yüzeyin kenarına değiyorsa çizilir.
        if (!Rectangle.Inflate(new Rectangle(0, 0, w, h), -3, -3).Contains(clip)) DrawEdges(g, path, w, h, radius);
    }

    private static void PaintSheetPlain(Control control, PaintEventArgs e, float radius)
    {
        var g = e.Graphics;
        PaintBackdrop(control, e);
        var w = control.Width;
        var h = control.Height;
        if (w < 4 || h < 4) return;
        using var path = DashTheme.Rounded(new RectangleF(0.5f, 0.5f, w - 1.5f, h - 1.5f), radius);
        using var fill = new SolidBrush(Color.FromArgb(CardAlpha, Color.White));
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.FillPath(fill, path);
        DrawEdges(g, path, w, h, radius);
    }

    private static void DrawEdges(Graphics g, System.Drawing.Drawing2D.GraphicsPath path, int w, int h, float radius)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var inner = DashTheme.Rounded(new RectangleF(1.5f, 1.5f, w - 3.5f, h - 3.5f), radius - 1);
        using var edge = new Pen(Color.FromArgb(70, 24, 24, 27));
        using var shine = new Pen(Color.FromArgb(230, Color.White), 1.5f);
        g.DrawPath(edge, path);
        g.DrawPath(shine, inner);
    }

    /// <summary>
    /// Yalnız yeniden çizilen bölgeyi (clip) önbellekteki görselden birebir kopyalar. Ölçekleme ve
    /// karıştırma yapılmadığı için (SourceCopy + PArgb) en hızlı GDI+ yoludur.
    /// </summary>
    private static void Blit(Control control, PaintEventArgs e, bool veil)
    {
        var g = e.Graphics;
        var form = control.FindForm();
        if (form == null || Source == null)
        {
            using var brush = new SolidBrush(veil ? Blend(DashTheme.Page, Color.White, CardAlpha / 255.0) : DashTheme.Page);
            g.FillRectangle(brush, control.ClientRectangle);
            return;
        }
        var image = Cached(form.ClientSize, veil);
        var offset = Offset(form, control);
        BlitArea(g, image, Rectangle.Intersect(e.ClipRectangle, control.ClientRectangle), offset);
    }

    /// <summary>Görselin, kontrol koordinatlarındaki <paramref name="area"/> bölgesine denk gelen parçasını birebir kopyalar.</summary>
    private static void BlitArea(Graphics g, Bitmap image, Rectangle area, Point offset)
    {
        if (area.IsEmpty) return;
        var state = g.Save();
        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
        g.DrawImage(image, area, area.X + offset.X, area.Y + offset.Y, area.Width, area.Height, GraphicsUnit.Pixel);
        g.Restore(state);
    }

    private static Point Offset(Form form, Control control) =>
        ReferenceEquals(form, control) ? Point.Empty : form.PointToClient(control.PointToScreen(Point.Empty));

    /// <summary>Form boyutuna "cover" ölçeklenmiş düz ve perdeli görseller; boyut değişmedikçe yeniden üretilmez.</summary>
    private static Bitmap Cached(Size size, bool veil)
    {
        // Boyut basamaklara yuvarlanır: pencere sürüklenerek boyutlandırılırken görsel her pikselde
        // yeniden üretilmez. Görsel bulanık olduğu için küçük ölçek farkı fark edilmez.
        size = new Size(RoundUp(size.Width), RoundUp(size.Height));
        lock (Sync)
        {
            if (plain == null || cacheSize != size)
            {
                plain?.Dispose();
                veiled?.Dispose();
                plain = Render(size, null);
                veiled = Render(size, Color.FromArgb(CardAlpha, Color.White));
                cacheSize = size;
            }
            return veil ? veiled! : plain;
        }
    }

    private const int SizeStep = 256;

    private static int RoundUp(int value) => (Math.Max(1, value) + SizeStep - 1) / SizeStep * SizeStep;

    private static Bitmap Render(Size size, Color? overlay)
    {
        // PArgb: GDI+ ekrana kopyalarken piksel dönüşümü yapmaz, çizim belirgin biçimde hızlanır.
        var bitmap = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bitmap);
        // Görsel zaten bulanık olduğu için yüksek kaliteli ölçekleme fark yaratmaz; bilinear yeterli ve hızlı.
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
        var scale = Math.Max((float)size.Width / Source!.Width, (float)size.Height / Source.Height);
        var w = Source.Width * scale;
        var h = Source.Height * scale;
        g.DrawImage(Source, (size.Width - w) / 2, (size.Height - h) / 2, w, h);
        if (overlay is { } color)
        {
            using var brush = new SolidBrush(color);
            g.FillRectangle(brush, 0, 0, size.Width, size.Height);
        }
        return bitmap;
    }

    private static Image? LoadImage()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "workshop_bg.jpg");
        try
        {
            return File.Exists(path) ? Image.FromStream(new MemoryStream(File.ReadAllBytes(path))) : null;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return null; // Görsel yoksa düz gri zemin kullanılır.
        }
    }

    private static Color AverageColor()
    {
        if (Source == null) return DashTheme.Page;
        using var tiny = new Bitmap(Source, new Size(1, 1));
        return tiny.GetPixel(0, 0);
    }

    private static Color Blend(Color back, Color front, double amount) => Color.FromArgb(
        (int)(back.R + (front.R - back.R) * amount),
        (int)(back.G + (front.G - back.G) * amount),
        (int)(back.B + (front.B - back.B) * amount));
}

/// <summary>Arka plan görselini gösteren kapsayıcı (sayfa zemini). Kaydırılınca görsel sabit kalır.</summary>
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

/// <summary>Cam kartın içi: arka plan + beyaz perde.</summary>
public sealed class GlassFillPanel : Panel
{
    public GlassFillPanel()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => Glass.PaintCard(this, e);
}

/// <summary>Arka planı görünen tablo yerleşimi (kartlar arasındaki boşluklarda görsel görünür).</summary>
public sealed class BackdropTable : TableLayoutPanel
{
    public BackdropTable()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => Glass.PaintBackdrop(this, e);
}
