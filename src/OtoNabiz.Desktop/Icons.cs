using DevExpress.Images;
using DevExpress.Utils.Svg;

namespace OtoNabiz.Desktop;

/// <summary>DevExpress'in hazır SVG simge kütüphanesinden kullanılan simgeler.</summary>
internal static class Icons
{
    private const string Bo = "svgimages/business%20objects/";
    private const string Ib = "svgimages/icon%20builder/";
    private const string Oi = "svgimages/outlook%20inspired/";

    public const string Dashboard = "svgimages/dashboards/gauges.svg";
    public const string Customers = Bo + "bo_contact.svg";
    public const string Car = Oi + "driving.svg";
    public const string Order = "svgimages/setup/pagesetup.svg";
    public const string Part = Bo + "bo_product_group.svg";
    public const string Calendar = Bo + "bo_scheduler.svg";
    public const string Report = Ib + "business_report.svg";
    public const string Assistant = Ib + "actions_question.svg";
    public const string Employees = Bo + "bo_user.svg";
    public const string Logout = "svgimages/xaf/action_exit.svg";

    public const string Add = Ib + "actions_add.svg";
    public const string Edit = Ib + "actions_edit.svg";
    public const string Delete = Ib + "actions_trash.svg";
    public const string Refresh = Ib + "actions_refresh.svg";
    public const string Excel = "svgimages/export/exporttoxlsx.svg";
    public const string Pdf = "svgimages/export/exporttopdf.svg";
    public const string Print = Ib + "actions_print.svg";
    public const string Open = Oi + "open.svg";
    public const string Health = Bo + "bo_kpi_scorecard.svg";
    public const string StockIn = Ib + "shopping_delivery.svg";
    public const string StockFix = Ib + "business_calculator.svg";
    public const string History = Bo + "bo_audit_changehistory.svg";
    public const string Complete = Oi + "markcomplete.svg";
    public const string Cancel = Oi + "cancel.svg";
    public const string Payment = Oi + "payment.svg";
    public const string Preview = "svgimages/xaf/action_printing_preview.svg";
    public const string Send = Ib + "actions_send.svg";
    public const string New = Ib + "actions_new.svg";
    public const string Lock = Ib + "security_lock.svg";
    public const string Warning = Ib + "security_warning.svg";
    public const string Bell = Ib + "actions_bell.svg";
    public const string Cash = Ib + "business_cash.svg";
    public const string Info = Ib + "actions_info.svg";

    public static SvgImage? Get(string key) => ImageResourceCache.Default.GetSvgImage(key);
}
