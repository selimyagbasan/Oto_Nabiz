using DevExpress.Utils.Drawing;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>
/// Ana pencere: solda DevExpress AccordionControl menüsü, sağda seçilen ekran.
/// Menü öğeleri bir listede tanımlanır; her öğe <see cref="IPage"/> üreten bir fabrikadır.
/// </summary>
public sealed class MainForm : XtraForm
{
    private const int MenuButtonHeight = 44;
    private const int MenuButtonGap = 2;
    private readonly IApiClient api;
    /// <summary>Sayfaların yerleştiği alan; kenar boşluklarında tamirhane arka planı görünür.</summary>
    private readonly BackdropPanel content = new() { Dock = DockStyle.Fill, Padding = new Padding(12) };
    private readonly AccordionControl menu = new() { Dock = DockStyle.Fill };

    /// <summary>Menüyü arka plan üzerinde "yüzen" bir cam şerit gibi gösteren kapsayıcı.</summary>
    private readonly BackdropPanel menuHost = new() { Dock = DockStyle.Left, Width = 262, Padding = new Padding(12, 12, 0, 12) };
    private readonly List<NavItem> items;
    private readonly Dictionary<AccordionControlElement, MenuFades> menuFades = [];
    private readonly Dictionary<AccordionControlElement, Rectangle> menuBounds = [];

    private sealed record MenuFades(Fade Hover, Fade Selected);

    /// <summary>Menü öğesi: anahtar, başlık, simge ve ekranı oluşturan fabrika metodu.</summary>
    private sealed record NavItem(string Key, string Caption, string Icon, Func<IPage>? Page, Func<Task>? Command = null);

    public MainForm(IApiClient api, bool loadOnShow = true)
    {
        this.api = api;
        Text = "OtoNabız | Servis çalışma alanı";
        Width = 1400;
        Height = 880;
        MinimumSize = new Size(1150, 720);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        items = CreateItems();
        BuildMenu();
        menuHost.Controls.Add(menu);
        Controls.Add(content);
        Controls.Add(menuHost);
        Controls.Add(CreateStatusBar());
        if (loadOnShow) Shown += async (_, _) => await Ui.Run(() => Navigate("Dashboard"));
    }

    /// <summary>Menüde ekran olarak açılabilen sayfaların anahtarları (ekran görüntüsü testinde de kullanılır).</summary>
    public IReadOnlyList<string> PageKeys => items.Where(x => x.Page != null).Select(x => x.Key).ToList();

    private List<NavItem> CreateItems()
    {
        var list = new List<NavItem>
        {
            new("Dashboard", "Genel bakış", Icons.Dashboard, () => new DashboardPage(api, Navigate)),
            new("Customers", "Müşteriler", Icons.Customers, () => new CustomersPage(api)),
            new("Vehicles", "Araç sağlık kartları", Icons.Car, () => new VehiclesPage(api)),
            new("Orders", "Servis kayıtları", Icons.Order, () => new OrdersPage(api)),
            new("Parts", "Parça ve stok", Icons.Part, () => new PartsPage(api)),
            new("Maintenance", "Bakım planları", Icons.Calendar, () => new MaintenancePage(api)),
            new("Reports", "Raporlar", Icons.Report, () => new ReportsPage(api)),
            new("Assistant", "Araç asistanı (AI)", Icons.Assistant, () => new AssistantPage(api))
        };
        if (api.Admin) list.Add(new("Users", "Personel hesapları", Icons.Employees, () => new UsersPage(api)));
        list.Add(new("Logout", "Oturumu kapat", Icons.Logout, null, () => { Close(); return Task.CompletedTask; }));
        return list;
    }

    private void BuildMenu()
    {
        menu.AllowItemSelection = true;
        menu.ScrollBarMode = ScrollBarMode.Touch;
        menu.Appearance.AccordionControl.BackColor = Glass.CardColor;
        menu.Appearance.AccordionControl.Options.UseBackColor = true;
        menu.ShowFilterControl = ShowFilterControl.Always;
        var group = new AccordionControlElement(ElementStyle.Group) { Text = "OtoNabız", Expanded = true };
        foreach (var item in items)
        {
            var element = new AccordionControlElement(ElementStyle.Item) { Text = item.Caption, Tag = item, Height = MenuButtonHeight };
            element.ImageOptions.SvgImage = Icons.Get(item.Icon);
            element.ImageOptions.SvgImageSize = new Size(22, 22);
            group.Elements.Add(element);
        }
        menu.Elements.Add(group);
        menu.CustomDrawElement += DrawMenuButton;
        menu.ElementClick += async (_, e) =>
        {
            if (e.Element.Tag is NavItem item) await Ui.Run(() => Activate(item));
        };
    }

    /// <summary>Menü öğesini oval çizer; üzerine gelme ve seçilme renkleri kısa geçişle değişir.</summary>
    private void DrawMenuButton(object sender, CustomDrawElementEventArgs e)
    {
        if (e.Element.Style != ElementStyle.Item) return;
        var bounds = Rectangle.Inflate(e.ObjectInfo.HeaderBounds, -MenuButtonGap, -MenuButtonGap);
        if (!menuFades.TryGetValue(e.Element, out var fades))
            menuFades[e.Element] = fades = new MenuFades(new Fade(() => RepaintMenuButton(e.Element)), new Fade(() => RepaintMenuButton(e.Element)));
        menuBounds[e.Element] = bounds;
        var state = e.ObjectInfo.State;
        fades.Hover.To(state.HasFlag(ObjectState.Hot));
        // Seçilen öğe hemen boyanır (tıklama anında karşılık alır); bırakılan öğe yumuşakça söner.
        var selected = e.Element == menu.SelectedElement;
        fades.Selected.To(selected, instant: selected);

        var fill = DashTheme.Mix(DashTheme.Mix(DashTheme.Card, DashTheme.Brand, 0.08f * fades.Hover.Value), DashTheme.Brand, 0.22f * fades.Selected.Value);
        if (!selected && state.HasFlag(ObjectState.Pressed)) fill = DashTheme.Mix(DashTheme.Card, DashTheme.Brand, 0.28f);
        var edge = DashTheme.Mix(DashTheme.Outline, DashTheme.Brand, Math.Max(fades.Hover.Value * 0.6f, fades.Selected.Value));
        var g = e.Graphics;
        var saved = g.Save();
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var path = DashTheme.Rounded(bounds, bounds.Height / 2f))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(edge))
        {
            g.FillPath(brush, path);
            g.DrawPath(pen, path);
        }
        g.Restore(saved);
        e.DrawImage();
        e.DrawText();
        e.Handled = true;
    }

    /// <summary>Menünün tamamını değil, yalnız değişen öğenin alanını yeniler.</summary>
    private void RepaintMenuButton(AccordionControlElement element) =>
        menu.Invalidate(Rectangle.Inflate(menuBounds[element], MenuButtonGap, MenuButtonGap));

    private Control CreateStatusBar()
    {
        var role = api.Admin ? "Yönetici" : "Personel";
        var bar = new GlassFillPanel { Dock = DockStyle.Bottom, Height = 30 };
        bar.Controls.Add(new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Padding = new Padding(14, 4, 12, 6),
            Text = $"Oturum: {api.User?.UserName} ({role})   •   OtoNabız v1.1   •   Selim Yağbasan – 250541111",
            Appearance = { ForeColor = DashTheme.Text, Font = DashTheme.Small }
        });
        return bar;
    }

    /// <summary>Anahtarı verilen ekranı açar ve verisini yükler.</summary>
    public Task Navigate(string key)
    {
        var item = items.FirstOrDefault(x => x.Key == key) ?? throw new ArgumentException($"Bilinmeyen ekran: {key}", nameof(key));
        return Activate(item);
    }

    private async Task Activate(NavItem item)
    {
        if (item.Command != null)
        {
            await item.Command();
            return;
        }
        menu.SelectedElement = menu.GetElements().FirstOrDefault(x => ReferenceEquals(x.Tag, item));
        var page = item.Page!();
        ShowPage((Control)page);
        Text = $"OtoNabız | {page.Caption}";
        await page.LoadAsync();
    }

    private void ShowPage(Control control)
    {
        // Eski sayfayı kaldırıp yenisini eklerken ara yerleşim ve boyamaları tek seferde yap.
        content.SuspendLayout();
        foreach (var old in content.Controls.Cast<Control>().ToArray()) old.Dispose();
        content.Controls.Clear();
        content.Controls.Add(control);
        content.ResumeLayout(true);
    }
}
