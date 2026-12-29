using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace OtoNabiz.Desktop;

/// <summary>DevExpress düğmesini <see cref="HoverArt"/> ile çizer. Her karede yalnız düğmenin kendi alanı yenilenir.</summary>
public sealed class OvalButton
{
    private static readonly ParentPainter Background = new();

    private readonly SimpleButton button;
    private readonly bool primary;
    private readonly Fade hover;
    private bool pressed;

    private OvalButton(SimpleButton button, bool primary)
    {
        this.button = button;
        this.primary = primary;
        hover = new Fade(button.Refresh);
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
        button.MouseEnter += (_, _) => Hover(true);
        button.MouseLeave += (_, _) => Hover(false);
        button.MouseDown += (_, e) => Press(e.Button == MouseButtons.Left);
        button.MouseUp += (_, _) => Press(false);
        button.EnabledChanged += (_, _) =>
        {
            pressed = false;
            Hover(button.Enabled && button.IsHandleCreated && button.ClientRectangle.Contains(button.PointToClient(Control.MousePosition)), instant: true);
        };
    }

    private void Hover(bool on, bool instant = false)
    {
        hover.To(on, instant);
        button.Invalidate();
    }

    private void Press(bool on)
    {
        pressed = on;
        button.Invalidate();
    }

    private void Draw(Graphics g)
    {
        Background.PaintBehind(button, g);
        var icon = button.ImageOptions.SvgImage is { } svg ? HoverArt.Icon(svg, button.ImageOptions.SvgImageSize) : null;
        var bounds = new RectangleF(1, 1, button.Width - 2, button.Height - 2);
        HoverArt.Draw(g, bounds, button.Text, button.Font, icon, Colors(), button.Enabled ? hover.Value : 0, borderWidth: button.Focused ? 2f : 1.5f);
    }

    private HoverColors Colors()
    {
        if (!button.Enabled) return new(DashTheme.Page, DashTheme.Border, DashTheme.Muted, DashTheme.Outline);
        var accent = primary ? DashTheme.Accent : DashTheme.Brand;
        if (pressed) accent = DashTheme.Mix(accent, Color.Black, 0.3f);
        return primary
            ? new(DashTheme.Brand, DashTheme.Brand, Color.White, accent, WhiteIcon: true)
            : new(DashTheme.Card, button.Focused ? DashTheme.Brand : DashTheme.Outline, DashTheme.Text, accent);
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
