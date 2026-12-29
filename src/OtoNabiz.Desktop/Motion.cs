using System.Diagnostics;
using System.Runtime.InteropServices;

namespace OtoNabiz.Desktop;

/// <summary>
/// Animasyon saati. WinForms zamanlayıcısı düzensiz aralıklarla çalıştığı için kareler ekranın yenilenmesine
/// (DwmFlush) bağlanır. Animasyon yokken arka plandaki iş parçacığı uyur. Kareler arayüz iş parçacığında çalışır.
/// </summary>
public static class Motion
{
    private const int FallbackFrameMs = 15;
    private static readonly HashSet<Action> Active = [];
    private static readonly ManualResetEventSlim Awake = new();
    private static SynchronizationContext? ui;
    private static int pending;
    private static Thread? clock;

    /// <summary>Windows'ta animasyonlar kapatılmışsa uygulama da animasyon göstermez.</summary>
    public static bool Enabled { get; set; } = SystemInformation.UIEffectsEnabled;

    /// <summary>Kaldırılana kadar her ekran karesinde <paramref name="frame"/> çağrılır.</summary>
    public static void Add(Action frame)
    {
        if (!ReferenceEquals(ui, SynchronizationContext.Current))
        {
            ui = SynchronizationContext.Current;
            Interlocked.Exchange(ref pending, 0);
        }
        Active.Add(frame);
        if (clock == null)
        {
            clock = new Thread(Loop) { IsBackground = true, Name = "Animasyon saati" };
            clock.Start();
        }
        Awake.Set();
    }

    public static void Remove(Action frame)
    {
        Active.Remove(frame);
        if (Active.Count == 0) Awake.Reset();
    }

    /// <summary>Hızlı başlayıp yumuşak duran geçiş eğrisi.</summary>
    public static float EaseOut(float progress) => 1 - MathF.Pow(1 - Math.Clamp(progress, 0, 1), 3);

    public static float Progress(long startedAt, int durationMs) =>
        Math.Min(1f, (float)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds / durationMs);

    private static void Loop()
    {
        while (true)
        {
            Awake.Wait();
            if (DwmFlush() != 0) Thread.Sleep(FallbackFrameMs);
            // Önceki kare çizilmeden yenisi istenmez; yavaş bilgisayarda kareler birikmez, atlanır.
            if (Interlocked.Exchange(ref pending, 1) != 0) continue;
            try
            {
                ui?.Post(_ => Tick(), null);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
            {
                Awake.Reset(); // Pencere kapanırken arayüz iş parçacığı artık mesaj almıyor.
            }
        }
    }

    private static void Tick()
    {
        try
        {
            foreach (var frame in Active.ToArray()) frame();
        }
        finally
        {
            Interlocked.Exchange(ref pending, 0);
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();
}
