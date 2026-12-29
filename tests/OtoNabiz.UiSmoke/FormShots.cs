using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraReports.UI;
using OtoNabiz.Contracts;
using OtoNabiz.Desktop;

/// <summary>
/// Açılır pencerelerin (kayıt formları, servis detayı, sağlık kartı) görüntülerini ve örnek PDF çıktılarını üretir.
/// Pencereler gerçek düğmelere basılarak açılır; modal pencereler açıkken adımlar zamanlayıcıyla sürdürülür.
/// Kullanım: dotnet run --project tests/OtoNabiz.UiSmoke -- --forms artifacts/formlar
/// </summary>
internal static class FormShots
{
    private const int StepDelayMs = 1200;
    private const int PreviewWaitSteps = 4;

    public static int Run(MainForm form, ApiClient api, string output, Action<Form, string> save)
    {
        Exception? failure = null;
        var steps = new Queue<Func<Task>>(BuildSteps(form, output, save));
        using var timer = new System.Windows.Forms.Timer { Interval = StepDelayMs };
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            try
            {
                if (steps.Count > 0) await steps.Dequeue()();
                else form.Close();
            }
            catch (Exception ex)
            {
                failure = ex;
                steps.Clear();
                CloseDialogs();
            }
            timer.Start();
        };
        form.Shown += async (_, _) =>
        {
            await ExportReports(api, output);
            timer.Start();
        };
        Application.Run(form);
        if (failure == null) return 0;
        Console.Error.WriteLine(failure);
        return 1;
    }

    private static List<Func<Task>> BuildSteps(MainForm form, string output, Action<Form, string> save)
    {
        var steps = new List<Func<Task>>();
        void Do(Action action) => steps.Add(() => { action(); return Task.CompletedTask; });
        void Open(string page) => steps.Add(() => form.Navigate(page));
        void Press(string text) => Do(() => Click(Top(form), text));
        void Shoot(string name) => Do(() => save(Top(form), Path.Combine(output, name + ".png")));
        void Close() => Do(() => Top(form).Close());
        void Dialog(string button, string name)
        {
            Press(button);
            Shoot(name);
            Close();
        }

        Open("Customers");
        Dialog("Düzenle", "Musteri-duzenle");
        Press("Yeni müşteri");
        Press("Kaydet");
        Shoot("Uyari-mesaji");
        Close(); // uyarı mesajı
        Shoot("Musteri-dogrulama");
        Close();
        Open("Vehicles");
        Dialog("Düzenle", "Arac-duzenle");
        Dialog("Sağlık kartı", "Arac-saglik-karti");
        Open("Orders");
        Dialog("Bilgileri düzenle", "Servis-bilgileri");
        Press("Servisi aç");
        Shoot("Servis-detay");
        Dialog("Parça ekle", "Servis-parca-ekle");
        Dialog("İşçilik ekle", "Servis-iscilik-ekle");
        Press("Servis özeti");
        for (var i = 0; i < PreviewWaitSteps; i++) Do(() => { }); // önizleme belgesi hazırlanırken bekle
        Shoot("Servis-ozeti-onizleme");
        Close();
        Close();
        Open("Parts");
        Dialog("Düzenle", "Parca-duzenle");
        Dialog("Stok girişi", "Stok-girisi");
        Dialog("Stok düzelt", "Stok-duzeltme");
        Dialog("Hareketler", "Stok-hareketleri");
        Open("Maintenance");
        Dialog("Düzenle", "Bakim-plani");
        Open("Users");
        Dialog("Yeni hesap", "Personel-olustur");
        Open("Assistant");
        Press("Toplam servis ücreti ne kadar?");
        Shoot("Asistan-yanit");
        Open("Reports");
        Do(() => Descendants(form).OfType<GridControl>().First().ExportToPdf(Path.Combine(output, "Parca-raporu.pdf")));
        return steps;
    }

    /// <summary>Tamamlanmış bir servisin özetini PDF ve görsel olarak kaydeder.</summary>
    private static async Task ExportReports(ApiClient api, string output)
    {
        var order = (await api.Get<List<OrderDto>>("orders")).First(o => o.Status == "Completed");
        using var report = new ServiceSummaryReport(order);
        report.ExportToPdf(Path.Combine(output, "Servis-ozeti.pdf"));
        report.ExportToImage(Path.Combine(output, "Servis-ozeti-cikti.png"));
    }

    private static Form Top(MainForm main) =>
        Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Visible && f.Modal) ?? main;

    /// <summary>Düğmeye kuyruktan basılır; böylece açılan modal pencere zamanlayıcı adımını bekletmez.</summary>
    private static void Click(Form form, string text)
    {
        var button = Descendants(form).OfType<SimpleButton>().FirstOrDefault(b => b.Text == text && b.Visible)
            ?? throw new InvalidOperationException($"\"{form.Text}\" içinde düğme yok: {text}");
        form.BeginInvoke(button.PerformClick);
    }

    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));

    private static void CloseDialogs()
    {
        foreach (var dialog in Application.OpenForms.Cast<Form>().Where(f => f.Modal).Reverse().ToList()) dialog.Close();
    }
}
