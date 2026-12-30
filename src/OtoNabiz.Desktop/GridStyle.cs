using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace OtoNabiz.Desktop;

/// <summary>
/// Tüm listelerde ortak DevExpress GridControl görünümü: Türkçe sütun başlıkları, para/miktar
/// biçimleri, gruplama alanı, alt toplam satırı ve koşullu renklendirme.
/// </summary>
public static class GridStyle
{
    private const int RowHeight = 32;
    private static readonly Color WarningBack = Color.FromArgb(255, 235, 230);
    private static readonly Color AttentionBack = Color.FromArgb(255, 246, 214);
    private static readonly Color PassiveText = Color.Gray;

    private static readonly HashSet<string> HiddenFields = ["Version", "Lines", "CustomerId", "VehicleId", "PartId"];
    private static readonly HashSet<string> MoneyFields = ["Total", "UnitPrice", "SalePrice"];
    /// <summary>Kayıt sayısının gösterileceği geniş metin sütunları (öncelik sırasıyla).</summary>
    private static readonly string[] CountFields = ["Name", "Plate", "Code", "Title", "UserName", "Description", "Part", "Customer"];
    private static readonly HashSet<string> QuantityFields = ["Stock", "MinStock", "Quantity"];

    private static readonly Dictionary<string, string> Captions = new()
    {
        ["Id"] = "No", ["Name"] = "Ad", ["Phone"] = "Telefon", ["Notes"] = "Notlar", ["Active"] = "Aktif",
        ["Customer"] = "Müşteri", ["Plate"] = "Plaka", ["Brand"] = "Marka", ["Model"] = "Model", ["Year"] = "Yıl",
        ["Mileage"] = "Kilometre", ["Code"] = "Kod", ["Unit"] = "Birim", ["Stock"] = "Stok", ["MinStock"] = "Kritik seviye",
        ["SalePrice"] = "Satış fiyatı", ["Date"] = "Tarih", ["Complaint"] = "Şikâyet", ["Findings"] = "Yapılan işlemler",
        ["Status"] = "Durum", ["Paid"] = "Ödendi", ["PaidAt"] = "Ödeme tarihi", ["Total"] = "Tutar (TL)",
        ["Description"] = "Açıklama", ["Quantity"] = "Miktar", ["UnitPrice"] = "Birim fiyat", ["Kind"] = "Tür",
        ["Title"] = "Bakım", ["DueDate"] = "Bakım tarihi", ["DueMileage"] = "Bakım km", ["Done"] = "Yapıldı",
        ["Due"] = "Zamanı geldi", ["Part"] = "Parça", ["Note"] = "Not", ["CreatedBy"] = "Personel",
        ["CreatedAt"] = "İşlem tarihi", ["WorkOrderId"] = "Servis no", ["UserName"] = "Kullanıcı adı", ["Role"] = "Yetki"
    };

    private static readonly Dictionary<string, string> DisplayTexts = new()
    {
        ["Open"] = "Açık", ["Completed"] = "Tamamlandı", ["Cancelled"] = "İptal",
        ["Part"] = "Parça", ["Labor"] = "İşçilik", ["Admin"] = "Yönetici", ["Staff"] = "Personel"
    };

    /// <summary>Görünümü yalnızca bir kez (ilk yüklemede) yapılandırır.</summary>
    public static void Configure(GridView view)
    {
        ConfigureBehavior(view);
        foreach (GridColumn column in view.Columns) ConfigureColumn(column);
        AddSummaries(view);
        AddFormatRules(view);
        view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is string s && DisplayTexts.TryGetValue(s, out var text)) e.DisplayText = text;
        };
        FitColumns(view);
    }

    /// <summary>
    /// Sütunları içeriğe göre genişletir. Sığmıyorsa yatay kaydırma açılır,
    /// böylece metinler "..." ile kesilmez.
    /// </summary>
    public static void FitColumns(GridView view)
    {
        view.OptionsView.ColumnAutoWidth = false;
        view.BestFitColumns(true);
        var total = view.VisibleColumns.Sum(c => c.Width);
        if (total < view.ViewRect.Width) view.OptionsView.ColumnAutoWidth = true;
    }

    private static void ConfigureBehavior(GridView view)
    {
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = true;
        view.OptionsView.ShowFooter = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ShowIndicator = false;
        view.OptionsFind.AlwaysVisible = true;
        view.OptionsFind.FindNullPrompt = "Listede ara...";
        view.OptionsFind.ShowFindButton = false;
        view.OptionsFind.ShowClearButton = false;
        view.OptionsDetail.EnableMasterViewMode = false;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.RowHeight = RowHeight;
        ApplyGlassColors(view);
    }

    /// <summary>Tablonun zeminini kart yüzeyinin rengine uydurur; çift satırlar hafif koyu.</summary>
    public static void ApplyGlassColors(GridView view)
    {
        var even = Color.FromArgb(Math.Max(0, Glass.CardColor.R - 8), Math.Max(0, Glass.CardColor.G - 8), Math.Max(0, Glass.CardColor.B - 6));
        foreach (var (appearance, color) in new[]
        {
            (view.Appearance.Row, Glass.CardColor), (view.Appearance.Empty, Glass.CardColor),
            (view.Appearance.HeaderPanel, Glass.CardColor), (view.Appearance.GroupPanel, Glass.CardColor),
            (view.Appearance.FooterPanel, Glass.CardColor), (view.Appearance.EvenRow, even)
        })
        {
            appearance.BackColor = color;
            appearance.Options.UseBackColor = true;
        }
    }

    private static void ConfigureColumn(GridColumn column)
    {
        column.Visible = !HiddenFields.Contains(column.FieldName);
        if (Captions.TryGetValue(column.FieldName, out var caption)) column.Caption = caption;
        if (MoneyFields.Contains(column.FieldName)) SetFormat(column, "n2");
        if (QuantityFields.Contains(column.FieldName)) SetFormat(column, "#,0.###");
        if (column.FieldName is "Mileage" or "DueMileage") SetFormat(column, "n0");
        if (column.FieldName is "Date" or "DueDate") SetDateFormat(column, "dd.MM.yyyy");
        if (column.FieldName is "PaidAt" or "CreatedAt") SetDateFormat(column, "dd.MM.yyyy HH:mm");
    }

    private static void SetFormat(GridColumn column, string format)
    {
        column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        column.DisplayFormat.FormatString = format;
    }

    private static void SetDateFormat(GridColumn column, string format)
    {
        column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        column.DisplayFormat.FormatString = format;
    }

    /// <summary>Alt satırda kayıt sayısı ve (varsa) tutar toplamı gösterilir.</summary>
    private static void AddSummaries(GridView view)
    {
        var countColumn = CountFields.Select(view.Columns.ColumnByFieldName).FirstOrDefault(c => c is { Visible: true })
            ?? view.VisibleColumns.FirstOrDefault();
        countColumn?.Summary.Add(SummaryItemType.Count, countColumn.FieldName, "{0} kayıt");
        view.Columns.ColumnByFieldName("Total")?.Summary.Add(SummaryItemType.Sum, "Total", "Toplam: {0:n2} TL");
    }

    /// <summary>Kritik stok, zamanı gelen bakım, açık servis ve pasif kayıtlar renkle vurgulanır.</summary>
    private static void AddFormatRules(GridView view)
    {
        AddRule(view, "Stock", "[Active] And [Stock] <= [MinStock]", back: WarningBack);
        AddRule(view, "Due", "[Due]", back: WarningBack);
        AddRule(view, "Status", "[Status] = 'Open'", back: AttentionBack);
        AddRule(view, "Paid", "[Status] = 'Completed' And Not [Paid]", fore: Color.Firebrick);
        AddRule(view, "Active", "Not [Active]", fore: PassiveText);
    }

    private static void AddRule(GridView view, string field, string expression, Color? back = null, Color? fore = null)
    {
        var column = view.Columns.ColumnByFieldName(field);
        if (column == null) return;
        if (expression.Contains("[Status]") && view.Columns.ColumnByFieldName("Status") == null) return;
        if (expression.Contains("[MinStock]") && view.Columns.ColumnByFieldName("MinStock") == null) return;

        var condition = new FormatConditionRuleExpression { Expression = expression };
        if (back is { } b)
        {
            condition.Appearance.BackColor = b;
            condition.Appearance.Options.UseBackColor = true;
        }
        if (fore is { } f)
        {
            condition.Appearance.ForeColor = f;
            condition.Appearance.Options.UseForeColor = true;
        }
        view.FormatRules.Add(new GridFormatRule { Column = column, ApplyToRow = true, Rule = condition });
    }
}
