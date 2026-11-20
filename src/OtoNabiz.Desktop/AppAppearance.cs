using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace OtoNabiz.Desktop;

/// <summary>Uygulama genelinde Türkçe kültür, DevExpress teması ve Türkçe bileşen metinleri.</summary>
public static class AppAppearance
{
    public static void Configure()
    {
        var turkish = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = turkish;
        CultureInfo.DefaultThreadCurrentUICulture = turkish;
        Thread.CurrentThread.CurrentCulture = turkish;
        Thread.CurrentThread.CurrentUICulture = turkish;
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 10);
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        Localizer.Active = new TurkishEditorsLocalizer();
        GridLocalizer.Active = new TurkishGridLocalizer();
        DevExpress.XtraBars.Localization.BarLocalizer.Active = new TurkishBarLocalizer();
    }
}
