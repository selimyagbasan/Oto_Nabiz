using System.Drawing.Drawing2D;
using System.Text.Json;
namespace OtoNabiz.Desktop;

/// <summary>Personel girişi ekranı. Tasarım: kart + tamirhane arka planı (Assets/login_bg.jpg).</summary>
public sealed class LoginForm : Form
{
    const int ContentWidth = 384;
    readonly ApiClient api;
    readonly Backdrop backdrop = new() { Dock = DockStyle.Fill };
    readonly Surface card = new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        BackColor = Color.White,
        Padding = new Padding(32)
    };
    readonly FlowLayoutPanel flow = new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        BackColor = Color.White
    };
    readonly FieldBox user = new("\uE77B", "ör. ahmet.yilmaz", false);
    readonly FieldBox password = new("\uE72E", "••••••••", true);
    readonly CheckBox remember = new()
    {
        Text = "Kullanıcı adımı hatırla",
        AutoSize = true,
        ForeColor = LoginTheme.Text,
        Font = new Font("Segoe UI", 9.5f),
        Location = new Point(0, 3),
        Cursor = Cursors.Hand
    };
    readonly LinkLabel forgot = new()
    {
        Text = "Şifremi unuttum",
        AutoSize = true,
        LinkColor = LoginTheme.Primary,
        ActiveLinkColor = LoginTheme.PrimaryHover,
        LinkBehavior = LinkBehavior.HoverUnderline,
        Font = new Font("Segoe UI Semibold", 9f),
        Anchor = AnchorStyles.Top | AnchorStyles.Right
    };
    readonly Label feedback = new()
    {
        Visible = false,
        AutoSize = false,
        Width = ContentWidth,
        Padding = new Padding(12, 8, 12, 8),
        Font = new Font("Segoe UI", 9f),
        AccessibleRole = AccessibleRole.Alert
    };
    readonly PrimaryButton submit = new() { Text = "Giriş yap" };
    bool busy;

    public LoginForm(ApiClient api)
    {
        this.api = api;
        Text = "OtoNabız | Personel girişi";
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(960, 760);
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10f);
        KeyPreview = true;
        BackColor = Color.Black;

        BuildCard();
        card.Controls.Add(flow);
        backdrop.Controls.Add(card);
        Controls.Add(backdrop);
        backdrop.Resize += (_, _) => PlaceCard();
        card.SizeChanged += (_, _) => { PlaceCard(); RoundCard(); };
        Load += (_, _) => { PlaceCard(); RoundCard(); };

        if (ClientSettings.RememberedUser() is { Length: > 0 } saved)
        {
            user.Input.Text = saved;
            remember.Checked = true;
        }
        submit.Click += async (_, _) => await Submit();
        forgot.LinkClicked += (_, _) => Notify(false, "Parola sıfırlama yönetici tarafından yapılır. Sistem yöneticinizle iletişime geçin.");
        KeyDown += OnKeyDown;
        Shown += (_, _) => (user.Input.Text.Length == 0 ? user.Input : password.Input).Focus();
    }

    /// <summary>Kartın içeriğini yukarıdan aşağıya dizer: logo, başlık, alanlar, seçenekler, düğme ve alt bilgi.</summary>
    void BuildCard()
    {
        var logo = LoginAssets.Load("logo");
        if (logo != null)
            Add(new PictureBox { Image = logo, SizeMode = PictureBoxSizeMode.Zoom, Height = 56, Width = Math.Min(ContentWidth, logo.Width * 56 / Math.Max(1, logo.Height)) }, 4);
        else
            Add(Paragraph("OtoNabız", new Font("Segoe UI", 22f, FontStyle.Bold), LoginTheme.Primary), 0);
        Add(Paragraph("Tamirhane Takip Sistemi", new Font("Segoe UI", 8.5f), LoginTheme.TextMuted), 24);
        Add(Paragraph("Personel girişi", new Font("Segoe UI Semibold", 20f), LoginTheme.Text), 4);
        Add(Paragraph("Şube ve atölye işlemlerini yönetmek için kullanıcı bilgilerinizle oturum açın.", new Font("Segoe UI", 10f), LoginTheme.TextMuted), 24);

        Add(Caption("Kullanıcı adı"), 4);
        Add(user, 16);
        Add(Caption("Şifre"), 4);
        Add(password, 16);

        var options = new Panel { Width = ContentWidth, Height = 28, BackColor = Color.White };
        options.Controls.Add(remember);
        options.Controls.Add(forgot);
        forgot.Location = new Point(ContentWidth - forgot.PreferredSize.Width, 4);
        Add(options, 16);

        Add(feedback, 16);
        submit.Width = ContentWidth;
        Add(submit, 24);
        Add(new Panel { Width = ContentWidth, Height = 1, BackColor = LoginTheme.OutlineVariant }, 16);
        Add(Paragraph("Yeni personel hesabı veya şube yetkisi için sistem yöneticinizle iletişime geçin.", new Font("Segoe UI", 8.5f), LoginTheme.TextMuted), 8);
        Add(Paragraph("© 2026 Selim Yağbasan • 250541111 • NTP Dönem Projesi", new Font("Segoe UI", 8f), LoginTheme.Outline), 0);
    }

    void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            e.Handled = e.SuppressKeyPress = true;
            DialogResult = DialogResult.Cancel;
            Close();
        }
        else if (e.KeyCode == Keys.Enter && ActiveControl is not LinkLabel)
        {
            e.Handled = e.SuppressKeyPress = true;
            _ = Submit();
        }
    }

    static Label Paragraph(string text, Font font, Color color) =>
        new() { Text = text, AutoSize = true, MaximumSize = new Size(ContentWidth, 0), Font = font, ForeColor = color };

    void Add(Control control, int bottom)
    {
        control.Margin = new Padding(0, 0, 0, bottom);
        flow.Controls.Add(control);
    }

    static Label Caption(string text) =>
        new() { Text = text, AutoSize = true, Font = new Font("Segoe UI Semibold", 9f), ForeColor = LoginTheme.Text };

    void PlaceCard()
    {
        var x = backdrop.Width >= 1100 ? Math.Max(32, (backdrop.Width - 1152) / 2) : (backdrop.Width - card.Width) / 2;
        card.Location = new Point(Math.Max(0, x), Math.Max(16, (backdrop.Height - card.Height) / 2));
    }
    void RoundCard()
    {
        using var path = Shapes.Round(new RectangleF(0, 0, card.Width, card.Height), 16);
        card.Region = new Region(path);
    }

    void Notify(bool error, string message)
    {
        feedback.BackColor = error ? LoginTheme.ErrorBack : LoginTheme.InfoBack;
        feedback.ForeColor = error ? LoginTheme.ErrorText : LoginTheme.InfoText;
        feedback.Text = message;
        feedback.Height = TextRenderer.MeasureText(message, feedback.Font, new Size(ContentWidth - 24, 0), TextFormatFlags.WordBreak).Height + 18;
        feedback.Visible = true;
    }

    async Task Submit()
    {
        if (busy) return;
        var name = user.Input.Text.Trim();
        var pass = password.Input.Text;
        if (name.Length == 0 || pass.Length == 0)
        {
            Notify(true, "Lütfen kullanıcı adı ve şifre alanlarını doldurun.");
            return;
        }
        busy = true;
        submit.Enabled = false;
        submit.Text = "Giriş yapılıyor…";
        Notify(false, "Giriş bilgileri doğrulanıyor…");
        try
        {
            api.Connect(ClientSettings.Server());
            await api.Login(name, pass);
            ClientSettings.RememberUser(remember.Checked ? name : null);
            DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex)
        {
            Notify(true, ex.Message);
            password.Input.Clear();
            password.Input.Focus();
        }
        finally
        {
            busy = false;
            if (!IsDisposed)
            {
                submit.Enabled = true;
                submit.Text = "Giriş yap";
            }
        }
    }
}

static class LoginTheme
{
    public static readonly Color Primary = ColorTranslator.FromHtml("#022448");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#1E3A5F");
    public static readonly Color PrimaryDown = ColorTranslator.FromHtml("#011830");
    public static readonly Color Text = ColorTranslator.FromHtml("#1A1C1E");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#43474E");
    public static readonly Color Outline = ColorTranslator.FromHtml("#74777F");
    public static readonly Color OutlineVariant = ColorTranslator.FromHtml("#C4C6CF");
    public static readonly Color ErrorBack = ColorTranslator.FromHtml("#FFDAD6");
    public static readonly Color ErrorText = ColorTranslator.FromHtml("#93000A");
    public static readonly Color InfoBack = ColorTranslator.FromHtml("#FFEDE3");
    public static readonly Color InfoText = ColorTranslator.FromHtml("#4D2600");
}

static class Shapes
{
    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

static class LoginAssets
{
    /// <summary>Assets klasöründen name.jpg/.jpeg/.png dosyasını okur; yoksa null döner (kod yedek görünüme geçer).</summary>
    public static Image? Load(string name)
    {
        foreach (var ext in new[] { ".jpg", ".jpeg", ".png" })
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", name + ext);
            try
            {
                if (File.Exists(path)) return Image.FromStream(new MemoryStream(File.ReadAllBytes(path)));
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
            {
                // Bozuk/okunamayan görsel: yedek görünüm kullanılır.
            }
        }
        return null;
    }
}

/// <summary>İstemci ayarları: sunucu adresi ve hatırlanan kullanıcı adı. Parola/token asla saklanmaz.</summary>
static class ClientSettings
{
    public const string DefaultServer = "https://localhost:7243";
    static readonly string settingsFile = Path.Combine(AppContext.BaseDirectory, "client.settings.json");
    static readonly string stateDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OtoNabiz");
    static string StateFile => Path.Combine(stateDir, "login.json");

    public static string Server()
    {
        var env = Environment.GetEnvironmentVariable("OTONABIZ_SERVER");
        if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
        try
        {
            if (File.Exists(settingsFile))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(settingsFile));
                if (doc.RootElement.TryGetProperty("server", out var s) && !string.IsNullOrWhiteSpace(s.GetString())) return s.GetString()!.Trim();
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Ayar dosyası okunamazsa varsayılan sunucu kullanılır.
        }
        return DefaultServer;
    }
    public static string? RememberedUser()
    {
        try
        {
            if (!File.Exists(StateFile)) return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(StateFile));
            return doc.RootElement.TryGetProperty("userName", out var s) ? s.GetString() : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }
    public static void RememberUser(string? name)
    {
        try
        {
            if (string.IsNullOrEmpty(name))
            {
                if (File.Exists(StateFile)) File.Delete(StateFile);
                return;
            }
            Directory.CreateDirectory(stateDir);
            File.WriteAllText(StateFile, JsonSerializer.Serialize(new { userName = name }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Kullanıcı adını hatırlamak isteğe bağlıdır; yazılamazsa giriş yine devam eder.
        }
    }
}

sealed class Surface : Panel { public Surface() { DoubleBuffered = true; ResizeRedraw = true; } }

/// <summary>
/// Tam ekran arka plan: görsel (cover) + soldan sağa koyu perde; görsel yoksa lacivert degrade.
/// Sonuç pencere boyutu için bir kez üretilip önbelleğe alınır; her boyamada yalnız kopyalanır.
/// </summary>
sealed class Backdrop : Panel
{
    readonly Image? image = LoginAssets.Load("login_bg");
    Bitmap? cache;
    public Backdrop() { DoubleBuffered = true; ResizeRedraw = true; }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        var r = ClientRectangle;
        if (r.Width <= 0 || r.Height <= 0) return;
        if (cache == null || cache.Size != r.Size)
        {
            cache?.Dispose();
            cache = Render(r.Size);
        }
        var g = e.Graphics;
        var area = Rectangle.Intersect(e.ClipRectangle, r);
        g.CompositingMode = CompositingMode.SourceCopy;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(cache, area, area.X, area.Y, area.Width, area.Height, GraphicsUnit.Pixel);
        g.CompositingMode = CompositingMode.SourceOver;
        g.PixelOffsetMode = PixelOffsetMode.Default;
    }
    Bitmap Render(Size size)
    {
        var bitmap = new Bitmap(size.Width, size.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bitmap);
        var r = new Rectangle(Point.Empty, size);
        if (image != null)
        {
            var scale = Math.Max((float)r.Width / image.Width, (float)r.Height / image.Height);
            var w = image.Width * scale;
            var h = image.Height * scale;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(image, (r.Width - w) / 2, (r.Height - h) / 2, w, h);
        }
        else
        {
            using var back = new LinearGradientBrush(r, ColorTranslator.FromHtml("#0B1E36"), ColorTranslator.FromHtml("#1E3A5F"), 45f);
            g.FillRectangle(back, r);
        }
        using var scrim = new LinearGradientBrush(r, Color.Black, Color.Black, LinearGradientMode.Horizontal)
        { InterpolationColors = new ColorBlend { Colors = [Color.FromArgb(204, 0, 0, 0), Color.FromArgb(140, 0, 0, 0), Color.FromArgb(77, 0, 0, 0)], Positions = [0f, 0.5f, 1f] } };
        g.FillRectangle(scrim, r);
        return bitmap;
    }
    protected override void Dispose(bool disposing) { if (disposing) { image?.Dispose(); cache?.Dispose(); } base.Dispose(disposing); }
}

/// <summary>İkonlu, yuvarlak kenarlı giriş kutusu; odakta kenarlık birincil renge döner. Şifre kutusunda göster/gizle düğmesi vardır.</summary>
sealed class FieldBox : Panel
{
    const string ShowGlyph = "";
    const string HideGlyph = "";

    readonly Label icon;
    readonly Label toggle;
    readonly bool hasToggle;
    bool focused;

    public TextBox Input { get; } = new()
    {
        BorderStyle = BorderStyle.None,
        Font = new Font("Segoe UI", 10.5f),
        ForeColor = LoginTheme.Text,
        BackColor = Color.White
    };

    public FieldBox(string glyph, string placeholder, bool password)
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
        hasToggle = password;

        Input.PlaceholderText = placeholder;
        Input.UseSystemPasswordChar = password;
        Input.Enter += (_, _) => SetFocused(true);
        Input.Leave += (_, _) => SetFocused(false);

        icon = GlyphLabel(glyph, LoginTheme.Outline);
        toggle = GlyphLabel(ShowGlyph, LoginTheme.TextMuted);
        toggle.Cursor = Cursors.Hand;
        toggle.Visible = password;
        toggle.AccessibleName = "Şifreyi göster";
        toggle.Click += (_, _) => TogglePassword();
        toggle.MouseEnter += (_, _) => toggle.ForeColor = LoginTheme.Text;
        toggle.MouseLeave += (_, _) => toggle.ForeColor = LoginTheme.TextMuted;

        Controls.Add(icon);
        Controls.Add(toggle);
        Controls.Add(Input);
        Size = new Size(384, 44);
        Click += (_, _) => Input.Focus();
    }

    static Label GlyphLabel(string glyph, Color color) => new()
    {
        Text = glyph,
        Font = new Font("Segoe MDL2 Assets", 12f),
        ForeColor = color,
        BackColor = Color.Transparent,
        TextAlign = ContentAlignment.MiddleCenter
    };

    void SetFocused(bool value)
    {
        focused = value;
        Invalidate();
    }

    void TogglePassword()
    {
        var hidden = !Input.UseSystemPasswordChar;
        Input.UseSystemPasswordChar = hidden;
        toggle.Text = hidden ? ShowGlyph : HideGlyph;
        toggle.AccessibleName = hidden ? "Şifreyi göster" : "Şifreyi gizle";
        Input.Focus();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        icon.SetBounds(2, 2, 38, Height - 4);
        toggle.SetBounds(Width - 42, 2, 40, Height - 4);
        Input.SetBounds(42, (Height - Input.Height) / 2, Width - 42 - (hasToggle ? 44 : 14), Input.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Shapes.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8);
        using var pen = new Pen(focused ? LoginTheme.Primary : LoginTheme.OutlineVariant, focused ? 1.6f : 1f);
        g.DrawPath(pen, path);
    }
}

/// <summary>Yuvarlak kenarlı birincil düğme (üzerine gelme / basılı / devre dışı durumlarıyla).</summary>
sealed class PrimaryButton : Control
{
    const TextFormatFlags CenteredText = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
        | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

    bool hover;
    bool down;

    public PrimaryButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true);
        Height = 44;
        TabStop = true;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI Semibold", 10f);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override bool IsInputKey(Keys keyData) => keyData == Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space && Enabled) OnClick(EventArgs.Empty);
        base.OnKeyUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent?.BackColor ?? Color.White);

        var back = !Enabled ? LoginTheme.OutlineVariant : down ? LoginTheme.PrimaryDown : hover ? LoginTheme.PrimaryHover : LoginTheme.Primary;
        using var path = Shapes.Round(new RectangleF(0, 0, Width - 1, Height - 1), 8);
        using var fill = new SolidBrush(back);
        g.FillPath(fill, path);

        if (Focused && Enabled)
        {
            using var ring = new Pen(Color.FromArgb(150, Color.White), 1.5f) { DashStyle = DashStyle.Dot };
            using var inner = Shapes.Round(new RectangleF(3, 3, Width - 7, Height - 7), 6);
            g.DrawPath(ring, inner);
        }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Color.White : LoginTheme.Outline, CenteredText);
    }
}
