using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace OtoNabiz.Desktop;

/// <summary>Simge + büyük değer + açıklamadan oluşan özet kartı (genel bakış ve sağlık kartında kullanılır).</summary>
public sealed class StatCard : PanelControl
{
    private static readonly Color Accent = Color.FromArgb(25, 93, 118);
    private readonly LabelControl value = new()
    {
        Dock = DockStyle.Fill,
        AutoSizeMode = LabelAutoSizeMode.None,
        Appearance = { Font = new Font("Segoe UI Semibold", 19), ForeColor = Accent }
    };

    public StatCard(string caption, string icon)
    {
        Dock = DockStyle.Fill;
        Margin = new Padding(6);
        Padding = new Padding(12);
        var picture = new PictureEdit { Dock = DockStyle.Left, Width = 56, SvgImage = Icons.Get(icon), BorderStyle = BorderStyles.NoBorder };
        picture.Properties.SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom;
        picture.Properties.ShowMenu = false;
        picture.Properties.ReadOnly = true;
        picture.BackColor = Color.Transparent;
        var title = new LabelControl { Text = caption, Dock = DockStyle.Top, Height = 26, AutoSizeMode = LabelAutoSizeMode.None };
        var text = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 0, 0, 0) };
        text.Controls.Add(value);
        text.Controls.Add(title);
        Controls.Add(text);
        Controls.Add(picture);
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Value
    {
        get => value.Text;
        set => this.value.Text = value;
    }

    /// <summary>Kartları eşit genişlikte yan yana dizen satır oluşturur.</summary>
    public static TableLayoutPanel Row(params StatCard[] cards)
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Top, Height = 116, ColumnCount = cards.Length };
        for (var i = 0; i < cards.Length; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / cards.Length));
            row.Controls.Add(cards[i], i, 0);
        }
        return row;
    }
}
