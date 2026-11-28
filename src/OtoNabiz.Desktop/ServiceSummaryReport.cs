using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>
/// Servis özeti raporu (DevExpress XtraReport). Rapor kod ile oluşturulur:
/// üst bilgi (servis/araç), satır tablosu (detay bandı) ve toplam (alt bilgi).
/// </summary>
public sealed class ServiceSummaryReport : XtraReport
{
    private const float ContentWidth = 650f;
    private const float RowHeight = 26f;
    private static readonly float[] ColumnWidths = [90f, 280f, 80f, 100f, 100f];
    private static readonly string[] Headers = ["Tür", "Açıklama", "Miktar", "Birim fiyat", "Tutar (TL)"];
    private static readonly Color HeaderBack = Color.FromArgb(23, 37, 55);

    public ServiceSummaryReport(OrderDto order)
    {
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(60, 60, 50, 50);
        DisplayName = $"OtoNabiz-Servis-{order.Id}";
        DataSource = order.Lines.Select(l => new ReportLine(l.Kind == "Part" ? "Parça" : "İşçilik", l.Description, l.Quantity, l.UnitPrice, l.Total)).ToList();

        var header = new ReportHeaderBand { HeightF = 210 };
        AddHeader(header, order);
        var detail = new DetailBand { HeightF = RowHeight };
        detail.Controls.Add(CreateRow(["[Kind]", "[Description]", "[Quantity]", "[UnitPrice]", "[Total]"], bound: true));
        var footer = new ReportFooterBand { HeightF = 110 };
        AddFooter(footer, order);
        Bands.AddRange([header, detail, footer]);
    }

    private static void AddHeader(Band band, OrderDto o)
    {
        float y = 0;
        XRLabel Line(string text, float height, float size, bool bold = false)
        {
            var label = new XRLabel
            {
                Text = text,
                LocationF = new PointF(0, y),
                SizeF = new SizeF(ContentWidth, height),
                Font = new DXFont("Segoe UI", size, bold ? DXFontStyle.Bold : DXFontStyle.Regular)
            };
            y += height;
            band.Controls.Add(label);
            return label;
        }

        Line("OtoNabız | Servis özeti", 36, 18, bold: true).ForeColor = HeaderBack;
        Line($"Servis #{o.Id}    Tarih: {o.Date:dd.MM.yyyy}    Durum: {Ui.StatusText(o.Status)}", 22, 10);
        Line($"Araç: {o.Plate}    Kilometre: {o.Mileage:N0}    Müşteri: {o.Customer}", 22, 10);
        Line("Şikâyet: " + o.Complaint, 34, 10).Multiline = true;
        Line("Yapılan işlemler: " + o.Findings, 34, 10).Multiline = true;
        y += 14;
        var table = CreateRow(Headers, bound: false);
        table.LocationF = new PointF(0, y);
        table.BackColor = HeaderBack;
        table.ForeColor = Color.White;
        table.Font = new DXFont("Segoe UI", 9.5f, DXFontStyle.Bold);
        band.Controls.Add(table);
    }

    private static void AddFooter(Band band, OrderDto o)
    {
        band.Controls.Add(new XRLabel
        {
            Text = $"TOPLAM: {o.Total:N2} TL   •   {(o.Paid ? "Ödendi" : "Ödenmedi")}",
            LocationF = new PointF(0, 16),
            SizeF = new SizeF(ContentWidth, 30),
            Font = new DXFont("Segoe UI", 13, DXFontStyle.Bold),
            TextAlignment = TextAlignment.MiddleRight
        });
        band.Controls.Add(new XRLabel
        {
            Text = "Bu belge servis özetidir; fatura değildir. • OtoNabız – Selim Yağbasan (250541111)",
            LocationF = new PointF(0, 60),
            SizeF = new SizeF(ContentWidth, 22),
            Font = new DXFont("Segoe UI", 8),
            ForeColor = Color.Gray
        });
    }

    /// <summary>Başlık (sabit metin) veya detay (veriye bağlı ifade) için tek satırlık tablo oluşturur.</summary>
    private static XRTable CreateRow(string[] values, bool bound)
    {
        var table = new XRTable { SizeF = new SizeF(ContentWidth, RowHeight), Borders = BorderSide.Bottom, BorderColor = Color.Gainsboro };
        var row = new XRTableRow();
        for (var i = 0; i < values.Length; i++)
        {
            var cell = new XRTableCell { WidthF = ColumnWidths[i], Padding = new PaddingInfo(4, 4, 2, 2) };
            if (bound) cell.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", values[i]));
            else cell.Text = values[i];
            if (i >= 2)
            {
                cell.TextAlignment = TextAlignment.MiddleRight;
                if (bound) cell.TextFormatString = i == 2 ? "{0:#,0.###}" : "{0:n2}";
            }
            row.Cells.Add(cell);
        }
        table.Rows.Add(row);
        return table;
    }

    /// <summary>Rapora bağlanan satır modeli.</summary>
    public sealed record ReportLine(string Kind, string Description, decimal Quantity, decimal UnitPrice, decimal Total);
}
