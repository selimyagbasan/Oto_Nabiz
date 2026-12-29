using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace OtoNabiz.Launcher;

/// <summary>
/// OtoNabız başlatıcı: sunucu çalışmıyorsa arka planda başlatır, hazır olunca masaüstü uygulamasını açar.
/// Sunucuyu kendisi başlattıysa masaüstü kapanınca sunucuyu da kapatır (--keep-server ile açık bırakılır).
/// Sunucu adresi isteğe bağlı OTONABIZ_SERVER ortam değişkeninden okunur. Bağlantı dizesi kodda tutulmaz;
/// ConnectionStrings__OtoNabiz ortam değişkeninden veya sunucunun yanındaki appsettings.local.json dosyasından gelir.
/// Geliştirici: Selim Yağbasan (250541111).
/// </summary>
internal static class Program
{
    const string DefaultServer = "https://localhost:7243";
    const int HealthAttempts = 60;
    const int HealthDelayMs = 500;

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            ApplicationConfiguration.Initialize();
            return PrepareDatabase() ? Run(args).GetAwaiter().GetResult() : 0;
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
            return 1;
        }
    }

    static string ServerAddress =>
        (Environment.GetEnvironmentVariable("OTONABIZ_SERVER") ?? DefaultServer).Trim().TrimEnd('/');

    /// <summary>Sunucu çalışmıyorsa veritabanını denetler, gerekirse ilk kurulum penceresini açar. Vazgeçilirse false.</summary>
    static bool PrepareDatabase()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        if (Healthy(http, ServerAddress).GetAwaiter().GetResult()) return true;
        var serverExe = Find("server", "OtoNabiz.Api.exe");
        return serverExe == null || FirstRun.Ensure(serverExe); // Eksik paketi Run bildirir.
    }

    static async Task<int> Run(string[] args)
    {
        var keepServer = args.Contains("--keep-server");
        var server = ServerAddress;
        var serverExe = Find("server", "OtoNabiz.Api.exe");
        var desktopExe = Find("desktop", "OtoNabiz.Desktop.exe");
        if (serverExe == null || desktopExe == null)
            throw new InvalidOperationException(
                "Uygulama paketleri bulunamadı. Önce scripts/Publish.ps1 çalıştırın (artifacts/server ve artifacts/desktop oluşmalı).");

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        using var host = await Healthy(http, server) ? null : await ServerHost.Start(serverExe, server, http);

        var desktop = new ProcessStartInfo(desktopExe) { WorkingDirectory = Path.GetDirectoryName(desktopExe)!, UseShellExecute = false };
        desktop.Environment["OTONABIZ_SERVER"] = server;
        using var app = Process.Start(desktop) ?? throw new InvalidOperationException("Masaüstü uygulaması başlatılamadı.");
        if (host != null && !keepServer)
        {
            await app.WaitForExitAsync();
            host.Stop();
        }
        return 0;
    }

    /// <summary>Başlatıcının yanında veya üst klasörlerde "klasör\exe" ya da "artifacts\klasör\exe" arar.</summary>
    static string? Find(string folder, string exe)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            string[] candidates = [Path.Combine(dir.FullName, folder, exe), Path.Combine(dir.FullName, "artifacts", folder, exe)];
            var found = candidates.FirstOrDefault(File.Exists);
            if (found != null) return found;
        }
        return null;
    }

    internal static async Task<bool> Healthy(HttpClient http, string server)
    {
        try
        {
            using var doc = JsonDocument.Parse(await http.GetStringAsync(server + "/health"));
            return doc.RootElement.TryGetProperty("application", out var app) && app.GetString() == "OtoNabız";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return false;
        }
    }

    static void Fail(string message) => MessageBox.Show(message, "OtoNabız", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    /// <summary>Başlatıcının açtığı sunucu işlemi; çıktısını günlük dosyasına yazar.</summary>
    sealed class ServerHost : IDisposable
    {
        readonly Process process;
        readonly StreamWriter log;
        bool disposed;

        ServerHost(Process process, StreamWriter log)
        {
            this.process = process;
            this.log = log;
        }

        public static async Task<ServerHost> Start(string serverExe, string server, HttpClient http)
        {
            var logs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OtoNabiz", "logs");
            Directory.CreateDirectory(logs);
            var logPath = Path.Combine(logs, "server.log");
            var log = new StreamWriter(File.Open(logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };

            var psi = new ProcessStartInfo(serverExe)
            {
                WorkingDirectory = Path.GetDirectoryName(serverExe)!,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            psi.Environment["ASPNETCORE_URLS"] = server;

            var process = Process.Start(psi) ?? throw new InvalidOperationException("Sunucu işlemi başlatılamadı.");
            var host = new ServerHost(process, log);
            process.OutputDataReceived += (_, e) => host.Write(e.Data);
            process.ErrorDataReceived += (_, e) => host.Write(e.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            if (await host.WaitUntilHealthy(http, server)) return host;
            host.Stop();
            host.Dispose();
            throw new InvalidOperationException(
                $"Sunucu açılamadı. Ayrıntı için şu dosyaya bakın:\n{logPath}\n\n" +
                "Sık nedenler: veritabanı bağlantı dizesi tanımlı değil (README), SQL Server LocalDB çalışmıyor, port dolu veya geliştirme sertifikası güvenilir değil (dotnet dev-certs https --trust).");
        }

        async Task<bool> WaitUntilHealthy(HttpClient http, string server)
        {
            for (var i = 0; i < HealthAttempts && !process.HasExited; i++)
            {
                if (await Healthy(http, server)) return true;
                await Task.Delay(HealthDelayMs);
            }
            return false;
        }

        void Write(string? line)
        {
            if (line == null) return;
            lock (log)
            {
                if (!disposed) log.WriteLine(line);
            }
        }

        public void Stop()
        {
            try
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // İşlem zaten kapanmış olabilir.
            }
        }

        public void Dispose()
        {
            lock (log)
            {
                disposed = true;
                log.Dispose();
            }
            process.Dispose();
        }
    }
}
