using DevExpress.XtraEditors;

namespace OtoNabiz.Desktop;

/// <summary>
/// Ana pencerede açılan ekranların ortak temeli: sayfa doğrudan arka plan üzerindeyse yuvarlak cam
/// yüzey, bir kartın içindeyse düz cam dolgu çizer. Diyaloglarda normal tema kullanılır.
/// </summary>
public abstract class GlassPage : XtraUserControl
{
    private const float SheetRadius = 14;
    private static readonly Padding SheetPadding = new(10, 4, 10, 10);

    protected GlassPage()
    {
        Dock = DockStyle.Fill;
        // AllPaintingInWmPaint: zemin ekrana tamponsuz ayrıca silinmez (yalnız çift tamponlu tek çizim).
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (!Glass.IsActive(this))
        {
            base.OnPaintBackground(e);
            return;
        }
        if (Parent is BackdropPanel) Glass.PaintSheet(this, e, SheetRadius);
        else Glass.PaintCard(this, e);
    }

    /// <summary>Sayfa yüzeyi olarak yerleşince içerik yuvarlak köşelerden içeride kalsın.</summary>
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        Padding = Parent is BackdropPanel ? SheetPadding : Padding.Empty;
    }
}
