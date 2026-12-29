using DevExpress.LookAndFeel;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraEditors;

namespace OtoNabiz.Desktop;

/// <summary>Ekranlarda ortak kullanılan yardımcılar: mesajlar, bildirimler, düğmeler ve başlıklar.</summary>
public static class Ui
{
    public const string AppName = "OtoNabız";
    private const int NotificationDelayMs = 2500;
    private static readonly AlertControl Alerts = new()
    {
        AutoFormDelay = NotificationDelayMs,
        FormLocation = AlertFormLocation.BottomRight,
        ShowPinButton = false
    };

    public static void Error(Exception ex) =>
        ShowMessage(ex.Message, MessageBoxIcon.Warning, DialogResult.OK);

    public static bool Confirm(string message) =>
        ShowMessage(message, MessageBoxIcon.Question, DialogResult.Yes, DialogResult.No) == DialogResult.Yes;

    /// <summary>Mesaj kutusunun düğmeleri de uygulamadaki klasik düğmelerle aynı görünür.</summary>
    private static DialogResult ShowMessage(string message, MessageBoxIcon icon, params DialogResult[] buttons)
    {
        var args = new XtraMessageBoxArgs { Caption = AppName, Text = message, Buttons = buttons, Icon = StockIcon(icon) };
        args.Showing += (_, e) =>
        {
            foreach (var result in buttons) Classic(e.Buttons[result]);
        };
        return XtraMessageBox.Show(args);
    }

    private static Icon StockIcon(MessageBoxIcon icon) =>
        icon == MessageBoxIcon.Question ? SystemIcons.Question : SystemIcons.Warning;

    /// <summary>Düğmeye klasik Windows görünümü verir: gri zemin, düz köşe, kabartmalı kenar.</summary>
    public static SimpleButton Classic(SimpleButton button)
    {
        button.LookAndFeel.UseDefaultLookAndFeel = false;
        button.LookAndFeel.SetStyle(LookAndFeelStyle.Style3D, useWindowsXPTheme: false, useDefaultLookAndFeel: false);
        button.Appearance.BackColor = SystemColors.Control;
        button.Appearance.ForeColor = SystemColors.ControlText;
        return button;
    }

    /// <summary>Sağ altta kısa süreli başarı bildirimi gösterir (DevExpress AlertControl).</summary>
    public static void Notify(string message)
    {
        var owner = Form.ActiveForm;
        if (owner is { Visible: true }) Alerts.Show(owner, AppName, message, Icons.Get(Icons.Complete));
    }

    /// <summary>İşlemi çalıştırır; hata olursa uygulamayı kapatmadan kullanıcıya gösterir.</summary>
    public static async Task Run(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) { Error(ex); }
    }

    /// <summary>SVG simgeli, çalışırken kendini kilitleyen (çift tıklamaya karşı) düğme.</summary>
    public static SimpleButton Button(string text, string? icon, Func<Task> action)
    {
        var button = Classic(new SimpleButton { Text = text, AutoSize = true, Height = 36, Margin = new Padding(4), Padding = new Padding(6, 0, 6, 0) });
        if (icon != null)
        {
            button.ImageOptions.SvgImage = Icons.Get(icon);
            button.ImageOptions.SvgImageSize = new Size(18, 18);
        }
        button.Click += async (_, _) =>
        {
            button.Enabled = false;
            await Run(action);
            if (!button.IsDisposed) button.Enabled = true;
        };
        return button;
    }

    public static LabelControl Title(string text) => new()
    {
        Text = text,
        AutoSizeMode = LabelAutoSizeMode.None,
        Height = 56,
        Dock = DockStyle.Top,
        Padding = new Padding(12),
        Appearance = { Font = new Font("Segoe UI Semibold", 18) }
    };

    public static string StatusText(string status) => status switch
    {
        "Open" => "Açık",
        "Completed" => "Tamamlandı",
        "Cancelled" => "İptal",
        _ => status
    };
}
