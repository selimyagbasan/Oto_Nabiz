using System.Diagnostics;
using System.Text;

namespace OtoNabiz.Launcher;

/// <summary>
/// İlk açılış: veritabanı henüz yoksa yönetici parolasını sorar ve sunucunun <c>--initialize</c> komutuyla kurar.
/// Parola yalnız sunucu işlemine ortam değişkeniyle verilir; dosyaya veya komut satırına yazılmaz.
/// </summary>
internal static class FirstRun
{
    // OtoNabiz.Api içindeki SetupExitCodes ile aynı değerler.
    private const int Ready = 0;
    private const int SetupRequired = 10;

    public static bool Ensure(string serverExe)
    {
        var (code, output) = RunServer(serverExe, null, "--needs-setup");
        if (code == Ready) return true;
        if (code != SetupRequired) throw new InvalidOperationException("Veritabanına ulaşılamadı.\n\n" + output);

        using var form = new FirstRunForm((password, samples) =>
        {
            string[] args = samples ? ["--initialize", "--demo-records"] : ["--initialize"];
            var result = RunServer(serverExe, password, args);
            return result.Code == Ready ? null : result.Output;
        });
        return form.ShowDialog() == DialogResult.OK;
    }

    private static (int Code, string Output) RunServer(string serverExe, string? password, params string[] args)
    {
        var psi = new ProcessStartInfo(serverExe)
        {
            WorkingDirectory = Path.GetDirectoryName(serverExe)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        if (password != null)
        {
            psi.Environment["Bootstrap__UserName"] = FirstRunForm.AdminName;
            psi.Environment["Bootstrap__Password"] = password;
        }
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Sunucu işlemi başlatılamadı.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, error.Length > 0 ? error.Trim() : output.Result.Trim());
    }
}

/// <summary>Yönetici parolasını iki kez soran ilk kurulum penceresi.</summary>
internal sealed class FirstRunForm : Form
{
    public const string AdminName = "yonetici";
    private const int ContentWidth = 380;

    private readonly Func<string, bool, string?> install;
    private readonly TextBox password = new() { Name = "password", UseSystemPasswordChar = true, Width = ContentWidth };
    private readonly TextBox repeat = new() { Name = "repeat", UseSystemPasswordChar = true, Width = ContentWidth };
    private readonly CheckBox samples = new() { Name = "samples", Text = "Örnek kayıtları da ekle (deneme için)", AutoSize = true, Checked = true };
    private readonly Label message = new() { AutoSize = true, MaximumSize = new Size(ContentWidth, 0), ForeColor = Color.Firebrick };
    private readonly Button submit = new() { Name = "submit", Text = "Kur ve başlat", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };

    /// <param name="install">Kurulumu yapar; başarılıysa null, değilse hata iletisini döndürür.</param>
    public FirstRunForm(Func<string, bool, string?> install)
    {
        this.install = install;
        Text = "OtoNabız | İlk kurulum";
        Font = new Font("Segoe UI", 10f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        AcceptButton = submit;

        var flow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(20) };
        flow.Controls.AddRange([
            Line($"Bu bilgisayarda OtoNabız veritabanı yok. Şimdi oluşturulacak.\n\nGiriş için kullanıcı adınız: {AdminName}"),
            Line("Yönetici parolası (en az 10 karakter; büyük ve küçük harf, rakam, simge)"),
            password,
            Line("Parola (tekrar)"),
            repeat,
            samples,
            message,
            submit
        ]);
        Controls.Add(flow);
        submit.Click += async (_, _) => await Submit();
    }

    private static Label Line(string text) =>
        new() { Text = text, AutoSize = true, MaximumSize = new Size(ContentWidth, 0), Margin = new Padding(3, 8, 3, 4) };

    private async Task Submit()
    {
        if (password.Text != repeat.Text)
        {
            Show("Parolalar aynı değil.", Color.Firebrick);
            return;
        }
        var (text, addSamples) = (password.Text, samples.Checked);
        submit.Enabled = false;
        Show("Veritabanı kuruluyor, lütfen bekleyin…", SystemColors.ControlText);
        try
        {
            var error = await Task.Run(() => install(text, addSamples));
            if (error == null) DialogResult = DialogResult.OK;
            else Show(error, Color.Firebrick);
        }
        catch (Exception ex) { Show(ex.Message, Color.Firebrick); }
        finally { submit.Enabled = true; }
    }

    private void Show(string text, Color color)
    {
        message.ForeColor = color;
        message.Text = text;
    }
}
