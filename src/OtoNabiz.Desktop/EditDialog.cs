using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;

namespace OtoNabiz.Desktop;

/// <summary>Açılır listelerde kullanılan seçenek (kimlik + görünen ad).</summary>
public record Choice(int Id, string Name);

/// <summary>
/// Akıcı (fluent) arayüzle alan eklenen genel kayıt formu. Yerleşim DevExpress LayoutControl ile,
/// zorunlu alan kontrolü DXValidationProvider ile yapılır; hatalı alanın yanında uyarı simgesi çıkar.
/// </summary>
public sealed class EditDialog : XtraForm
{
    private const int DialogWidth = 600;
    private const int FieldHeight = 40;
    private const int MemoHeight = 110;
    private const int ChromeHeight = 150;

    private readonly Dictionary<string, BaseEdit> fields = [];
    private readonly LayoutControl layout = new() { Dock = DockStyle.Fill };
    private readonly DXValidationProvider validator = new() { ValidationMode = ValidationMode.Manual };
    private readonly SimpleButton save = OvalButton.Apply(new() { Text = "Kaydet", Width = 125, Height = 36 }, primary: true);
    private int contentHeight;

    public EditDialog(string title)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        layout.Root.GroupBordersVisible = false;
        layout.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(16);
        Controls.Add(layout);
        Controls.Add(CreateFooter());
        save.ImageOptions.SvgImage = Icons.Get(Icons.Complete);
        save.ImageOptions.SvgImageSize = new Size(16, 16);
        save.Click += async (_, _) => await SaveAsync();
        Load += (_, _) => ClientSize = new Size(DialogWidth, ChromeHeight + contentHeight);
    }

    /// <summary>Kaydet'e basıldığında çalışacak sunucu işlemi.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<Task>? OnSave { get; set; }

    private FlowLayoutPanel CreateFooter()
    {
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 64, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(16) };
        var cancel = OvalButton.Apply(new() { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Width = 100, Height = 36 });
        footer.Controls.Add(save);
        footer.Controls.Add(cancel);
        CancelButton = cancel;
        return footer;
    }

    private async Task SaveAsync()
    {
        if (!validator.Validate())
        {
            Ui.Error(new InvalidOperationException("Lütfen * ile işaretli zorunlu alanları doldurun."));
            return;
        }
        save.Enabled = false;
        try
        {
            if (OnSave != null) await OnSave();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { Ui.Error(ex); }
        finally { save.Enabled = true; }
    }

    private void Add(string key, string caption, BaseEdit editor, bool required, int height = FieldHeight)
    {
        fields[key] = editor;
        var item = layout.Root.AddItem(required ? caption + " *" : caption, editor);
        item.TextSize = new Size(170, 20);
        item.TextAlignMode = TextAlignModeItem.CustomSize;
        item.SizeConstraintsType = SizeConstraintsType.Custom;
        item.MinSize = new Size(200, height);
        item.MaxSize = new Size(0, height);
        contentHeight += height;
        if (required) validator.SetValidationRule(editor, new ConditionValidationRule
        {
            ConditionOperator = ConditionOperator.IsNotBlank,
            ErrorText = $"{caption} zorunludur."
        });
    }

    public EditDialog TextField(string key, string caption, string value = "", bool multiline = false, bool secret = false, bool required = false)
    {
        BaseEdit editor = multiline ? new MemoEdit() : new TextEdit();
        editor.EditValue = value;
        if (editor is TextEdit text && !multiline) text.Properties.UseSystemPasswordChar = secret;
        Add(key, caption, editor, required, multiline ? MemoHeight : FieldHeight);
        return this;
    }

    public EditDialog Number(string key, string caption, decimal value = 0, bool nullable = false, decimal min = -1_000_000, decimal max = 10_000_000)
    {
        var editor = new SpinEdit();
        editor.Properties.MinValue = min;
        editor.Properties.MaxValue = max;
        editor.Properties.Increment = 1;
        editor.Properties.AllowNullInput = nullable ? DevExpress.Utils.DefaultBoolean.True : DevExpress.Utils.DefaultBoolean.False;
        editor.EditValue = nullable && value == 0 ? null : value;
        Add(key, caption, editor, required: false);
        return this;
    }

    public EditDialog Date(string key, string caption, DateTime? value, bool required = false)
    {
        var editor = new DateEdit();
        editor.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        editor.EditValue = value;
        Add(key, caption, editor, required);
        return this;
    }

    public EditDialog Check(string key, string caption, bool value)
    {
        Add(key, caption, new CheckEdit { Checked = value, Text = "Evet" }, required: false);
        return this;
    }

    public EditDialog Select(string key, string caption, IEnumerable<Choice> options, int? selected = null, bool required = true)
    {
        var editor = new LookUpEdit();
        editor.Properties.DataSource = options.ToList();
        editor.Properties.DisplayMember = nameof(Choice.Name);
        editor.Properties.ValueMember = nameof(Choice.Id);
        editor.Properties.NullText = "Seçiniz";
        editor.Properties.ShowHeader = false;
        editor.Properties.Columns.Add(new LookUpColumnInfo(nameof(Choice.Name)));
        editor.Properties.SearchMode = SearchMode.AutoFilter;
        editor.EditValue = selected;
        Add(key, caption, editor, required);
        return this;
    }

    public void ReadOnly(string key) => fields[key].Enabled = false;

    // Alan değerlerini türüne göre okuyan kısa yardımcılar.
    public string S(string key) => Convert.ToString(fields[key].EditValue)?.Trim() ?? "";
    public decimal N(string key) => Convert.ToDecimal(fields[key].EditValue ?? 0);
    public int I(string key) => Convert.ToInt32(fields[key].EditValue ?? 0);
    public int? NI(string key) => fields[key].EditValue is null or DBNull ? null : I(key);
    public bool B(string key) => Convert.ToBoolean(fields[key].EditValue ?? false);
    public DateTime? D(string key) => fields[key].EditValue is null or DBNull ? null : Convert.ToDateTime(fields[key].EditValue);

    protected override void Dispose(bool disposing)
    {
        if (disposing) validator.Dispose();
        base.Dispose(disposing);
    }
}
