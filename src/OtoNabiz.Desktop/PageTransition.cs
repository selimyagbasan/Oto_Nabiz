using System.Diagnostics;
using System.Runtime.InteropServices;

namespace OtoNabiz.Desktop;

/// <summary>
/// "Fade slide tabs" etkisi (21st.dev, @ruixen.ui): eski sayfa sola kayarken yenisi sağdan kayarak üstünde belirir.
/// Canlı kontroller değil sayfaların görüntüleri hareket eder; karıştırmayı GDI AlphaBlend yaptığı için kareler ucuzdur.
/// Yeni sayfa hazırlanırken eski görüntü ekranda kalır, boş ekran görünmez.
/// </summary>
public sealed class PageTransition : Control
{
    public const int DurationMs = 320;
    private const int Slide = 40;

    private readonly TaskCompletionSource done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Layer? backdrop;
    private Layer? before;
    private Layer? after;
    private Layer? buffer;
    private long startedAt;
    private float progress;

    private PageTransition() => SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque, true);

    /// <summary>Görünen sayfanın üstünü kendi görüntüsüyle örter.</summary>
    public static PageTransition Cover(Control host, Control page)
    {
        var cover = new PageTransition { Bounds = page.Bounds };
        cover.before = Layer.From(cover.Size, (bitmap, _) => page.DrawToBitmap(bitmap, new Rectangle(Point.Empty, page.Size)));
        host.Controls.Add(cover);
        cover.BringToFront();
        cover.backdrop = Layer.From(cover.Size, (_, g) => Glass.PaintBackdrop(cover, new PaintEventArgs(g, cover.ClientRectangle)));
        cover.buffer = Layer.From(cover.Size, (_, _) => { });
        cover.Update();
        return cover;
    }

    /// <summary>Yeni sayfaya geçişi oynatır; bitince ya da yarıda kapatılınca tamamlanır.</summary>
    public Task Reveal(Control page)
    {
        if (IsDisposed) return Task.CompletedTask;
        after = Layer.From(Size, (bitmap, _) => page.DrawToBitmap(bitmap, new Rectangle(Point.Empty, page.Size)));
        startedAt = Stopwatch.GetTimestamp();
        Motion.Add(Step);
        return done.Task;
    }

    private void Step()
    {
        progress = Motion.Progress(startedAt, DurationMs);
        if (progress >= 1f) Dispose();
        else Refresh();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (buffer == null || backdrop == null || before == null) return;
        var part = Motion.EaseOut(progress);
        buffer.Copy(backdrop);
        // Eski sayfa dolu kalır, yenisi üstünde belirir: arada ekran kararmaz.
        buffer.Blend(before, -(int)(Slide * part), 1f);
        if (after != null) buffer.Blend(after, (int)(Slide * (1 - part)), part);
        var hdc = e.Graphics.GetHdc();
        try { buffer.CopyTo(hdc); }
        finally { e.Graphics.ReleaseHdc(hdc); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Motion.Remove(Step);
            foreach (var layer in new[] { backdrop, before, after, buffer }) layer?.Dispose();
            backdrop = before = after = buffer = null;
        }
        base.Dispose(disposing);
        done.TrySetResult();
    }

    /// <summary>GDI belleğinde hazır tutulan görüntü.</summary>
    private sealed class Layer : IDisposable
    {
        private const int SrcCopy = 0x00CC0020;
        private readonly Size size;
        private readonly IntPtr dc;
        private readonly IntPtr bitmap;
        private readonly IntPtr previous;

        private Layer(Bitmap source)
        {
            size = source.Size;
            dc = CreateCompatibleDC(IntPtr.Zero);
            bitmap = source.GetHbitmap();
            previous = SelectObject(dc, bitmap);
        }

        public static Layer From(Size size, Action<Bitmap, Graphics> paint)
        {
            using var image = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(image)) paint(image, g);
            return new Layer(image);
        }

        public void Copy(Layer source) => source.CopyTo(dc);

        public void CopyTo(IntPtr target) => BitBlt(target, 0, 0, size.Width, size.Height, dc, 0, 0, SrcCopy);

        public void Blend(Layer source, int offset, float opacity)
        {
            var width = size.Width - Math.Abs(offset);
            if (width <= 0) return;
            var function = new BlendFunction { SourceConstantAlpha = (byte)(255 * Math.Clamp(opacity, 0f, 1f)) };
            AlphaBlend(dc, Math.Max(0, offset), 0, width, size.Height, source.dc, Math.Max(0, -offset), 0, width, size.Height, function);
        }

        public void Dispose()
        {
            SelectObject(dc, previous);
            DeleteObject(bitmap);
            DeleteDC(dc);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BlendFunction
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr target, int x, int y, int w, int h, IntPtr source, int sx, int sy, int operation);
        [DllImport("msimg32.dll")] private static extern bool AlphaBlend(IntPtr target, int x, int y, int w, int h, IntPtr source, int sx, int sy, int sw, int sh, BlendFunction function);
    }
}
