using DevExpress.XtraCharts;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>DevExpress ChartControl için tekrar kullanılan seri oluşturucular.</summary>
public static class ChartBuilder
{
    /// <summary>Grafiği cam kartın içine uydurur: kenarlıksız, cam renginde zemin.</summary>
    public static void StyleGlass(ChartControl chart)
    {
        chart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
        chart.BackColor = Glass.CardColor;
    }

    private static void GlassPane(ChartControl chart)
    {
        if (chart.Diagram is not XYDiagram diagram) return;
        diagram.DefaultPane.BorderVisible = false;
        diagram.DefaultPane.BackColor = Glass.CardColor;
        diagram.DefaultPane.FillStyle.FillMode = DevExpress.XtraCharts.FillMode.Solid;
        diagram.AxisY.GridLines.Color = DashTheme.Border;
        diagram.AxisX.Label.TextColor = DashTheme.Muted;
        diagram.AxisY.Label.TextColor = DashTheme.Muted;
    }

    public static void FillMonthly(ChartControl chart, IEnumerable<ChartPoint> points)
    {
        chart.Series.Clear();
        var series = new Series("Servis tutarı (TL)", ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var point in points) series.Points.Add(new SeriesPoint(MonthLabel(point.Label), point.Amount));
        series.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
        series.Label.TextPattern = "{V:n0}";
        ((BarSeriesView)series.View).Color = DashTheme.Brand;
        chart.Series.Add(series);
        GlassPane(chart);
    }

    public static void FillShare(ChartControl chart, IEnumerable<PartUsage> parts)
    {
        chart.Series.Clear();
        var series = new Series("Parça payı", ViewType.Doughnut);
        foreach (var part in parts) series.Points.Add(new SeriesPoint(part.Part, part.Total));
        series.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
        series.Label.TextPattern = "{A}: {VP:P0}";
        chart.Series.Add(series);
    }

    /// <summary>Genel bakıştaki sade alan grafiği: kenarlıksız, yatay ızgara çizgili, açıklamasız.</summary>
    public static void StyleArea(ChartControl chart)
    {
        chart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
        chart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        chart.BackColor = Glass.CardColor;
        chart.EmptyChartText.Text = "Henüz tamamlanmış servis yok";
    }

    /// <summary>Aylık tutarları yukarıdan aşağı solan dolgulu yumuşak alan serisi olarak çizer.</summary>
    public static void FillArea(ChartControl chart, IEnumerable<MonthAmount> months)
    {
        chart.Series.Clear();
        var series = new Series("Servis tutarı", ViewType.SplineArea) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var m in months) series.Points.Add(new SeriesPoint(m.Month.ToString("MMM"), m.Amount));
        var view = (SplineAreaSeriesView)series.View;
        view.Color = Color.FromArgb(150, DashTheme.Brand);
        view.Border.Color = DashTheme.Brand;
        view.Border.Thickness = 2;
        view.LineTensionPercent = 40;
        view.FillStyle.FillMode = DevExpress.XtraCharts.FillMode.Gradient;
        if (view.FillStyle.Options is PolygonGradientFillOptions gradient)
        {
            gradient.Color2 = Color.FromArgb(10, DashTheme.Brand);
            gradient.GradientMode = PolygonGradientMode.TopToBottom;
        }
        series.CrosshairLabelPattern = "{A}: {V:n0} TL";
        chart.Series.Add(series);

        if (chart.Diagram is not XYDiagram diagram) return;
        diagram.DefaultPane.BorderVisible = false;
        diagram.DefaultPane.BackColor = Glass.CardColor;
        diagram.DefaultPane.FillStyle.FillMode = DevExpress.XtraCharts.FillMode.Solid;
        diagram.AxisX.GridLines.Visible = false;
        diagram.AxisX.Tickmarks.Visible = false;
        diagram.AxisX.Color = DashTheme.Border;
        diagram.AxisX.Label.TextColor = DashTheme.Muted;
        diagram.AxisY.Visibility = DevExpress.Utils.DefaultBoolean.True;
        diagram.AxisY.Color = Color.Transparent;
        diagram.AxisY.GridLines.Color = DashTheme.Border;
        diagram.AxisY.GridLines.LineStyle.DashStyle = DashStyle.Dash;
        diagram.AxisY.Label.TextColor = DashTheme.Muted;
        diagram.AxisY.Label.TextPattern = "{V:n0}";
        diagram.AxisY.Tickmarks.Visible = false;
        diagram.AxisY.Tickmarks.MinorVisible = false;
    }

    /// <summary>"2026-11" → "Kas 2026".</summary>
    private static string MonthLabel(string yearMonth) =>
        DateTime.TryParseExact(yearMonth + "-01", "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var date)
            ? date.ToString("MMM yyyy")
            : yearMonth;
}
