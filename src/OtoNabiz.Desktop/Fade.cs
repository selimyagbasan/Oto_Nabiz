using System.Diagnostics;

namespace OtoNabiz.Desktop;

/// <summary>
/// 0 ile 1 arasında kısa renk geçişi. Bütün geçişler tek zamanlayıcıyı paylaşır; geçiş yokken zamanlayıcı durur.
/// Yalnız görünümü etkiler: tıklama işlemleri geçişin bitmesini beklemez. Yalnız arayüz iş parçacığında kullanılır.
/// </summary>
public sealed class Fade(Action repaint)
{
    public const int DurationMs = 120;
    private const int FrameMs = 15;
    private static readonly HashSet<Fade> Running = [];
    private static readonly System.Windows.Forms.Timer Clock = CreateClock();

    private float from;
    private float target;
    private long startedAt;

    public float Value { get; private set; }

    /// <summary>Hedefe yumuşak geçer. Windows'ta animasyonlar kapalıysa veya <paramref name="instant"/> ise hemen uygular.</summary>
    public void To(bool on, bool instant = false)
    {
        var next = on ? 1f : 0f;
        instant |= !SystemInformation.UIEffectsEnabled;
        if (next == target && !(instant && Value != next)) return;
        target = next;
        if (instant)
        {
            Running.Remove(this);
            Value = next;
            repaint();
            return;
        }
        from = Value;
        startedAt = Stopwatch.GetTimestamp();
        Running.Add(this);
        Clock.Start();
    }

    private static System.Windows.Forms.Timer CreateClock()
    {
        var clock = new System.Windows.Forms.Timer { Interval = FrameMs };
        clock.Tick += (_, _) =>
        {
            foreach (var fade in Running.ToArray()) fade.Step();
            if (Running.Count == 0) clock.Stop();
        };
        return clock;
    }

    private void Step()
    {
        var progress = Math.Min(1f, (float)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds / DurationMs);
        Value = from + (target - from) * progress;
        if (progress >= 1f) Running.Remove(this);
        repaint();
    }
}
