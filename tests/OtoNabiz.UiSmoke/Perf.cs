using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using OtoNabiz.Desktop;

/// <summary>
/// Arayüz hız ölçümü (<c>--perf</c>): ana pencereyi ekranda açar; sunucu çağrısı, sayfa geçişi,
/// tam yeniden çizim, kaydırma ve pencere boyutlandırma sürelerini milisaniye olarak yazar.
/// Takılmaların nerede olduğunu tahmin yerine ölçerek bulmak içindir.
/// </summary>
internal static class Perf
{
    private const int Repeats = 5;
    private const int ScrollSteps = 10;
    private const int ScrollDelta = 40;
    private const int FrameRepeats = 200;
    private const int ResizeSteps = 10;
    private const int ResizeDelta = 20;
    private static readonly string[] ApiPaths = ["customers", "vehicles", "orders", "parts"];

    public static int Run(MainForm form, IApiClient api)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(0, 0);
        var failed = 0;
        form.Shown += async (_, _) =>
        {
            try
            {
                foreach (var path in ApiPaths)
                {
                    var call = Stopwatch.StartNew();
                    await api.Get<JsonElement>(path);
                    Console.WriteLine($"API {path,-10}: {call.ElapsedMilliseconds,5} ms");
                }
                foreach (var page in form.PageKeys)
                {
                    var watch = Stopwatch.StartNew();
                    await form.Navigate(page);
                    form.Update();
                    var open = watch.ElapsedMilliseconds;
                    Console.WriteLine($"{page,-12} aç: {open,5} ms   yeniden çiz: {Repaint(form),6:0.0} ms   kaydır: {Scroll(form),6:0.0} ms/adım");
                }
                await form.Navigate("Dashboard");
                Motion.Enabled = true;
                var button = Buttons(form).First(b => b.Visible);
                await Smoothness("Düğme animasyonu", () =>
                {
                    typeof(Control).GetMethod("OnMouseEnter", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);
                    return Task.Delay(Fade.DurationMs);
                });
                foreach (var page in new[] { "Customers", "Orders", "Reports", "Dashboard" })
                    await Smoothness("Sayfa geçişi " + page, () => form.Navigate(page), PageTransition.DurationMs);
                Motion.Enabled = false;
                Console.WriteLine($"Menü karesi: {MenuFrame(form):0.00} ms");
                Console.WriteLine($"Düğme karesi: {ButtonFrame(form):0.00} ms");
                Console.WriteLine($"Boyutlandırma (Genel bakış): {Resize(form):0.0} ms/adım");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                failed = 1;
            }
            finally
            {
                form.Close();
            }
        };
        Application.Run(form);
        return failed;
    }

    private static double Repaint(Form form)
    {
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < Repeats; i++) form.Refresh();
        return watch.Elapsed.TotalMilliseconds / Repeats;
    }

    /// <summary>Kaydırılabilir ilk paneli bulur ve fare tekerleği gibi adım adım kaydırır.</summary>
    private static double Scroll(Form form)
    {
        var panel = Find(form);
        if (panel == null) return 0;
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < ScrollSteps; i++)
        {
            panel.AutoScrollPosition = new Point(0, (i + 1) * ScrollDelta);
            panel.Invalidate(true);
            form.Update();
        }
        panel.AutoScrollPosition = Point.Empty;
        return watch.Elapsed.TotalMilliseconds / ScrollSteps;
    }

    /// <summary>
    /// Animasyon sürerken kareler arasındaki süreleri ölçer. <paramref name="lastMs"/> verilirse yalnız son o kadar
    /// milisaniyeye bakılır; sayfanın hazırlandığı (hareketsiz) bölüm ayrı yazılır.
    /// </summary>
    private static async Task Smoothness(string name, Func<Task> play, int? lastMs = null)
    {
        var frames = new List<double>();
        var watch = Stopwatch.StartNew();
        void Record() => frames.Add(watch.Elapsed.TotalMilliseconds);
        Motion.Add(Record);
        await play();
        var total = watch.Elapsed.TotalMilliseconds;
        Motion.Remove(Record);
        var seen = frames.Where(x => lastMs == null || x >= total - lastMs).ToList();
        var gaps = seen.Zip(seen.Skip(1), (a, b) => b - a).ToList();
        Console.WriteLine($"{name}: {seen.Count} kare, ortalama {gaps.Average():0.0} ms, en uzun {gaps.Max():0.0} ms, toplam {total:0} ms");
    }

    private static double MenuFrame(Form form)
    {
        var menu = form.Controls.Cast<Control>().SelectMany(c => c.Controls.OfType<DevExpress.XtraBars.Navigation.AccordionControl>()).First();
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < FrameRepeats; i++)
        {
            menu.Invalidate(new Rectangle(20, 160, 210, 54));
            menu.Update();
        }
        return watch.Elapsed.TotalMilliseconds / FrameRepeats;
    }

    /// <summary>Geçiş animasyonunun tek karesi: görünür düğmelerden birinin yeniden çizimi.</summary>
    private static double ButtonFrame(Form form)
    {
        var button = Buttons(form).First(b => b.Visible);
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < FrameRepeats; i++) button.Refresh();
        return watch.Elapsed.TotalMilliseconds / FrameRepeats;
    }

    private static IEnumerable<DevExpress.XtraEditors.SimpleButton> Buttons(Control root) =>
        root.Controls.Cast<Control>().SelectMany(c => c is DevExpress.XtraEditors.SimpleButton b ? [b] : Buttons(c));

    private static double Resize(Form form)
    {
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < ResizeSteps; i++)
        {
            form.Width += i % 2 == 0 ? ResizeDelta : -ResizeDelta;
            form.Update();
        }
        return watch.Elapsed.TotalMilliseconds / ResizeSteps;
    }

    private static ScrollableControl? Find(Control root)
    {
        foreach (Control child in root.Controls)
        {
            if (child is ScrollableControl { AutoScroll: true, VerticalScroll.Visible: true } s) return s;
            if (Find(child) is { } found) return found;
        }
        return null;
    }
}
