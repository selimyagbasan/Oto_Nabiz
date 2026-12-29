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
    private const int MenuContentLeft = 18;
    private const int MaxWaitForDataMs = 350;
    private static readonly Size MenuIconSize = new(22, 22);
    private readonly IApiClient api;
    /// <summary>Sayfaların yerleştiği alan; kenar boşluklarında tamirhane arka planı görünür.</summary>
    private readonly BackdropPanel content = new() { Dock = DockStyle.Fill, Padding = new Padding(12) };
    private readonly AccordionControl menu = new() { Dock = DockStyle.Fill };

    /// <summary>Menüyü arka plan üzerinde "yüzen" bir cam şerit gibi gösteren kapsayıcı.</summary>
    private readonly BackdropPanel menuHost = new() { Dock = DockStyle.Left, Width = 262, Padding = new Padding(12, 12, 0, 12) };
    private readonly List<NavItem> items;
    private readonly Dictionary<AccordionControlElement, Fade> menuFades = [];
    private readonly Dictionary<AccordionControlElement, Rectangle> menuBounds = [];
    private PageTransition? transition;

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
            element.ImageOptions.SvgImageSize = MenuIconSize;
            group.Elements.Add(element);
        }
        menu.Elements.Add(group);
        menu.CustomDrawElement += DrawMenuButton;
        menu.ElementClick += async (_, e) =>
        {
            if (e.Element.Tag is NavItem item) await Ui.Run(() => Activate(item));
        };
    }

    /// <summary>Menü öğesini düğmelerle aynı etkiyle çizer; açık ekranın öğesi renkli zeminle ayrılır.</summary>
    private void DrawMenuButton(object sender, CustomDrawElementEventArgs e)
    {
        if (e.Element.Tag is not NavItem item) return;
        var bounds = Rectangle.Inflate(e.ObjectInfo.HeaderBounds, -MenuButtonGap, -MenuButtonGap);
        menuBounds[e.Element] = bounds;
        if (!menuFades.TryGetValue(e.Element, out var hover))
            menuFades[e.Element] = hover = new Fade(() => RepaintMenuButton(e.Element));
        hover.To(e.ObjectInfo.State.HasFlag(ObjectState.Hot));

        var selected = e.Element == menu.SelectedElement;
        var colors = new HoverColors(
            selected ? DashTheme.Mix(DashTheme.Card, DashTheme.Brand, 0.22f) : DashTheme.Card,
            selected ? DashTheme.Brand : DashTheme.Outline, DashTheme.Text, DashTheme.Brand);
        HoverArt.Draw(e.Graphics, bounds, item.Caption, DevExpress.Utils.AppearanceObject.DefaultFont,
            Icons.Get(item.Icon) is { } svg ? HoverArt.Icon(svg, MenuIconSize) : null, colors, hover.Value, MenuContentLeft);
        e.Handled = true;
    }

    /// <summary>Menünün tamamını değil, yalnız değişen öğenin alanını yeniler.</summary>
    private void RepaintMenuButton(AccordionControlElement element)
    {
        if (menu.IsDisposed) return;
        menu.Invalidate(Rectangle.Inflate(menuBounds[element], MenuButtonGap, MenuButtonGap));
        menu.Update();
    }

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
        menu.Update(); // Seçim, sayfa hazırlanmadan önce görünür.
        transition?.Dispose();
        var current = content.Controls.Cast<Control>().FirstOrDefault();
        using var cover = Motion.Enabled && Visible && current != null ? PageTransition.Cover(content, current) : null;
        transition = cover;

        var page = item.Page!();
        ShowPage((Control)page);
        Text = $"OtoNabız | {page.Caption}";
        var load = page.LoadAsync();
        if (cover != null)
        {
            // Veri çabuk gelirse sayfa dolu olarak kayar; gelmezse geçiş bekletilmez.
            await Task.WhenAny(load, Task.Delay(MaxWaitForDataMs));
            await cover.Reveal((Control)page);
        }
        await load;
    }

    private void ShowPage(Control control)
    {
        // Eski sayfayı kaldırıp yenisini eklerken ara yerleşim ve boyamaları tek seferde yap.
        content.SuspendLayout();
        foreach (var old in content.Controls.Cast<Control>().Where(x => x is not PageTransition).ToArray()) old.Dispose();
        content.Controls.Add(control);
        content.ResumeLayout(true);
    }
}
