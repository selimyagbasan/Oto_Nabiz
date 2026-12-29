using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OtoNabiz.Api;
using OtoNabiz.Contracts;
using OtoNabiz.Desktop;
using OtoNabiz.Tests;

/// <summary>
/// Arayüz duman testi: geçici veritabanı + bellek içi sunucu ile gerçek masaüstü formlarını açar,
/// her ekranın verisini yükler ve ekran görüntüsünü (docs/images) kaydeder.
/// Kullanım: dotnet run --project tests/OtoNabiz.UiSmoke -- docs/images
/// (hız ölçümü için: -- --perf, kayıt formları ve PDF çıktıları için: -- --forms artifacts/formlar)
/// </summary>
internal static class Program
{
    private const string Server = "https://localhost";
    private const int DashboardFullHeight = 1080;

    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        AppAppearance.Configure();
        Motion.Enabled = false; // Görüntüler geçişin ortasında alınmasın; hız ölçümü animasyonu kendisi açar.
        var perf = args.Contains("--perf");
        var forms = args.Contains("--forms");
        var output = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? "docs/images");
        if (!perf) Directory.CreateDirectory(output);

        var fixture = new AppFixture();
        try
        {
            fixture.InitializeAsync().GetAwaiter().GetResult();
            fixture.Db(async db => { await DemoSeed.Run(db); return true; }).GetAwaiter().GetResult();
            // Test sahtesi yerine gerçek çevrimdışı asistan kullanılır; görüntüdeki yanıt uygulamanın kendi yanıtıdır.
            using var factory = fixture.Factory.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<IAracAsistani, KayitOzetAsistani>()));
            using var api = new ApiClient(factory.CreateClient(new() { BaseAddress = new Uri(Server) }));

            if (!perf && !forms) RenderLogin(api, output);
            CheckLogin(api, fixture.Password);
            if (perf)
            {
                using var form = new MainForm(api, loadOnShow: false);
                return Perf.Run(form, api);
            }
            if (forms)
            {
                using var form = new MainForm(api, loadOnShow: false);
                PrepareOffscreen(form);
                return FormShots.Run(form, api, output, Save);
            }
            return RenderPages(api, output);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            fixture.DisposeAsync().GetAwaiter().GetResult();
        }
    }

    /// <summary>Yanlış parola reddedilmeli, doğru parola kabul edilmeli ve demo verisi görünmeli.</summary>
    private static void CheckLogin(ApiClient api, string password)
    {
        api.Connect(Server);
        var rejected = false;
        try
        {
            api.Login("admin", "wrong-password").GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            rejected = true;
        }
        if (!rejected) throw new InvalidOperationException("Yanlış parola kabul edildi.");

        api.Connect(Server);
        api.Login("admin", password).GetAwaiter().GetResult();
        if (api.Get<List<VehicleDto>>("vehicles").GetAwaiter().GetResult().Count != 1)
            throw new InvalidOperationException("Demo verisi kaydedilmedi.");
    }

    private static void RenderLogin(ApiClient api, string output)
    {
        using var login = new LoginForm(api);
        PrepareOffscreen(login);
        login.Shown += (_, _) =>
        {
            Save(login, Path.Combine(output, "Login.png"));
            login.Close();
        };
        Application.Run(login);
    }

    private static int RenderPages(ApiClient api, string output)
    {
        using var form = new MainForm(api, loadOnShow: false);
        PrepareOffscreen(form);
        var failed = 0;
        form.Shown += async (_, _) =>
        {
            try
            {
                foreach (var page in form.PageKeys)
                {
                    await form.Navigate(page);
                    Save(form, Path.Combine(output, page + ".png"));
                }

                // Genel bakış paneli kaydırılabilir; raporda tamamı görünsün diye uzun pencereyle bir kez daha çizilir.
                form.Height = DashboardFullHeight;
                await form.Navigate("Dashboard");
                Save(form, Path.Combine(output, "Dashboard-full.png"));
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

    private static void PrepareOffscreen(Form form)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-20000, -20000);
        form.ShowInTaskbar = false;
    }

    private static void Save(Form form, string path)
    {
        form.PerformLayout();
        Application.DoEvents();
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
        bitmap.Save(path);
        Console.WriteLine("Rendered " + Path.GetFileName(path));
    }
}
