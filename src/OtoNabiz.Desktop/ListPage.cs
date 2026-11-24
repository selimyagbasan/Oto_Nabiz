using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace OtoNabiz.Desktop;

/// <summary>
/// Generic liste sayfası (soyut temel sınıf): başlık, araç çubuğu ve DevExpress GridControl içerir.
/// Satırların nereden yükleneceğini alt sınıf <see cref="LoadRows"/> metodu ile belirler.
/// </summary>
public abstract class ListPage<T> : XtraUserControl, IPage where T : class
{
    private const int ToolbarHeight = 56;
    private bool configured;

    protected ListPage(string caption)
    {
        Caption = caption;
        Dock = DockStyle.Fill;
        // AllPaintingInWmPaint: zemin ekrana tamponsuz ayrıca silinmez (yalnız çift tamponlu tek çizim).
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
        View = new GridView(Grid);
        Grid.MainView = View;
        Controls.Add(Grid);
        Controls.Add(Toolbar);
        Controls.Add(titleLabel = Ui.Title(caption));
        Action("Yenile", Icons.Refresh, Reload);
    }

    private readonly LabelControl titleLabel;

    public string Caption { get; }

    /// <summary>Sayfa bir kartın içine yerleştirildiğinde başlığı kart zaten gösterir.</summary>
    public void HideTitle() => titleLabel.Visible = false;
    public GridControl Grid { get; } = new() { Dock = DockStyle.Fill };
    public GridView View { get; }
    protected FlowLayoutPanel Toolbar { get; } = new()
    {
        Dock = DockStyle.Top,
        Height = ToolbarHeight,
        Padding = new Padding(8, 6, 8, 6),
        AutoScroll = true,
        WrapContents = false,
        BackColor = Color.Transparent
    };

    /// <summary>
    /// Ana pencerede sayfa doğrudan arka plan üzerindeyse yuvarlak cam yüzey, bir kartın içindeyse
    /// düz cam dolgu çizilir. Diyaloglarda normal tema kullanılır.
    /// </summary>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (!Glass.IsActive(this))
        {
            base.OnPaintBackground(e);
            return;
        }
        if (Parent is BackdropPanel) Glass.PaintSheet(this, e, 14);
        else Glass.PaintCard(this, e);
    }

    /// <summary>Sayfa yüzeyi olarak yerleşince içerik yuvarlak köşelerden içeride kalsın.</summary>
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        Padding = Parent is BackdropPanel ? new Padding(10, 4, 10, 10) : Padding.Empty;
    }

    /// <summary>Doluysa yalnızca bu alanlar gösterilir (ör. genel bakıştaki dar liste).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyCollection<string>? VisibleFields { get; init; }

    protected abstract Task<List<T>> LoadRows();

    public Task LoadAsync() => Reload();

    public async Task Reload()
    {
        var rows = await LoadRows();
        if (IsDisposed) return;
        // Tüm ayarlar tek seferde uygulanır; aksi halde tablo her özellik değişiminde yeniden yerleşip çizilir.
        Grid.BeginUpdate();
        try
        {
            Grid.DataSource = rows;
            if (!configured) Configure();
        }
        finally
        {
            Grid.EndUpdate();
        }
    }

    private void Configure()
    {
        View.PopulateColumns();
        GridStyle.Configure(View);
        if (VisibleFields != null)
        {
            foreach (GridColumn column in View.Columns) column.Visible = column.Visible && VisibleFields.Contains(column.FieldName);
            GridStyle.FitColumns(View);
        }
        configured = true;
    }

    /// <summary>Seçili satırı döndürür; seçim yoksa kullanıcıya anlaşılır bir mesaj verir.</summary>
    public T Selected() =>
        View.GetFocusedRow() as T ?? throw new InvalidOperationException("Önce listeden bir kayıt seçin.");

    public void Action(string text, string? icon, Func<Task> action) => Toolbar.Controls.Add(Ui.Button(text, icon, action));

    /// <summary>Excel'e aktarma ve baskı önizleme düğmelerini ekler.</summary>
    protected void AddExportActions()
    {
        Action("Excel'e aktar", Icons.Excel, () =>
        {
            using var dialog = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = $"OtoNabiz-{Caption}.xlsx" };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                Grid.ExportToXlsx(dialog.FileName);
                Ui.Notify("Liste Excel dosyasına aktarıldı.");
            }
            return Task.CompletedTask;
        });
        Action("Yazdır", Icons.Print, () =>
        {
            Grid.ShowRibbonPrintPreview();
            return Task.CompletedTask;
        });
    }

    /// <summary>Satıra çift tıklanınca verilen işlemi çalıştırır (ör. düzenle / aç).</summary>
    protected void OnRowDoubleClick(Func<Task> action) =>
        View.DoubleClick += async (_, _) =>
        {
            if (View.FocusedRowHandle >= 0) await Ui.Run(action);
        };
}

/// <summary>Yükleme işlemi dışarıdan verilen basit liste (alt pencerelerde kullanılır).</summary>
public sealed class TablePage<T>(string caption, Func<Task<List<T>>> loader) : ListPage<T>(caption) where T : class
{
    protected override Task<List<T>> LoadRows() => loader();
}
