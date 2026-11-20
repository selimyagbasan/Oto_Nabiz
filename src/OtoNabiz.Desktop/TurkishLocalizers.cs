using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace OtoNabiz.Desktop;

// DevExpress bileşenlerinin varsayılan İngilizce metinleri, yerelleştirici sınıflarından
// kalıtım alınıp GetLocalizedString metodu ezilerek (override) Türkçeleştirilir.

public sealed class TurkishEditorsLocalizer : Localizer
{
    private static readonly Dictionary<StringId, string> Texts = new()
    {
        [StringId.XtraMessageBoxOkButtonText] = "Tamam",
        [StringId.XtraMessageBoxCancelButtonText] = "Vazgeç",
        [StringId.XtraMessageBoxYesButtonText] = "Evet",
        [StringId.XtraMessageBoxNoButtonText] = "Hayır",
        [StringId.DateEditToday] = "Bugün",
        [StringId.DateEditClear] = "Temizle",
        [StringId.TextEditMenuUndo] = "Geri al",
        [StringId.TextEditMenuCut] = "Kes",
        [StringId.TextEditMenuCopy] = "Kopyala",
        [StringId.TextEditMenuPaste] = "Yapıştır",
        [StringId.TextEditMenuDelete] = "Sil",
        [StringId.TextEditMenuSelectAll] = "Tümünü seç"
    };

    public override string GetLocalizedString(StringId id) =>
        Texts.TryGetValue(id, out var text) ? text : base.GetLocalizedString(id);
}

public sealed class TurkishGridLocalizer : GridLocalizer
{
    private static readonly Dictionary<GridStringId, string> Texts = new()
    {
        [GridStringId.GridGroupPanelText] = "Gruplamak için bir sütun başlığını buraya sürükleyin",
        [GridStringId.FindControlFindButton] = "Bul",
        [GridStringId.FindControlClearButton] = "Temizle",
        [GridStringId.MenuColumnSortAscending] = "Artan sırala",
        [GridStringId.MenuColumnSortDescending] = "Azalan sırala",
        [GridStringId.MenuColumnClearSorting] = "Sıralamayı kaldır",
        [GridStringId.MenuColumnClearAllSorting] = "Tüm sıralamaları kaldır",
        [GridStringId.MenuColumnGroup] = "Bu sütuna göre grupla",
        [GridStringId.MenuColumnUnGroup] = "Gruplamayı kaldır",
        [GridStringId.MenuColumnGroupBox] = "Gruplama alanını göster/gizle",
        [GridStringId.MenuColumnColumnCustomization] = "Sütun seçici",
        [GridStringId.MenuColumnRemoveColumn] = "Bu sütunu gizle",
        [GridStringId.MenuColumnBestFit] = "En uygun genişlik",
        [GridStringId.MenuColumnBestFitAllColumns] = "Tüm sütunlar için en uygun genişlik",
        [GridStringId.MenuColumnFilterEditor] = "Filtre düzenleyici",
        [GridStringId.MenuColumnClearFilter] = "Filtreyi temizle",
        [GridStringId.MenuColumnFindFilterShow] = "Arama panelini göster",
        [GridStringId.MenuColumnFindFilterHide] = "Arama panelini gizle",
        [GridStringId.MenuColumnAutoFilterRowShow] = "Otomatik filtre satırını göster",
        [GridStringId.MenuColumnAutoFilterRowHide] = "Otomatik filtre satırını gizle",
        [GridStringId.MenuColumnConditionalFormatting] = "Koşullu biçimlendirme",
        [GridStringId.MenuGroupPanelFullExpand] = "Tümünü genişlet",
        [GridStringId.MenuGroupPanelFullCollapse] = "Tümünü daralt",
        [GridStringId.MenuGroupPanelClearGrouping] = "Gruplamayı temizle",
        [GridStringId.MenuFooterSum] = "Toplam",
        [GridStringId.MenuFooterMin] = "En küçük",
        [GridStringId.MenuFooterMax] = "En büyük",
        [GridStringId.MenuFooterCount] = "Sayı",
        [GridStringId.MenuFooterAverage] = "Ortalama",
        [GridStringId.MenuFooterNone] = "Yok",
        [GridStringId.PopupFilterAll] = "(Tümü)",
        [GridStringId.PopupFilterBlanks] = "(Boş olanlar)",
        [GridStringId.PopupFilterNonBlanks] = "(Dolu olanlar)"
    };

    public override string GetLocalizedString(GridStringId id) =>
        Texts.TryGetValue(id, out var text) ? text : base.GetLocalizedString(id);
}

/// <summary>Menü (AccordionControl) ve şerit bileşenlerinin Türkçe metinleri.</summary>
public sealed class TurkishBarLocalizer : DevExpress.XtraBars.Localization.BarLocalizer
{
    private static readonly Dictionary<DevExpress.XtraBars.Localization.BarString, string> Texts = new()
    {
        [DevExpress.XtraBars.Localization.BarString.AccordionControlSearchBoxPromptText] = "Menüde ara...",
        [DevExpress.XtraBars.Localization.BarString.RibbonSearchItemNullText] = "Ara...",
        [DevExpress.XtraBars.Localization.BarString.RibbonSearchItemNoMatchesFound] = "Sonuç bulunamadı"
    };

    public override string GetLocalizedString(DevExpress.XtraBars.Localization.BarString id) =>
        Texts.TryGetValue(id, out var text) ? text : base.GetLocalizedString(id);
}
