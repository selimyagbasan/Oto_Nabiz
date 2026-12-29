using System.Diagnostics;

namespace OtoNabiz.Desktop;

/// <summary>
/// 0 ile 1 arasında yumuşak geçiş. Yarıda yön değişirse bulunduğu yerden döner.
/// Yalnız görünümü etkiler: tıklama işlemleri geçişin bitmesini beklemez.
/// </summary>
public sealed class Fade(Action repaint)
{
    public const int DurationMs = 300;
    private float from;
    private float target;
    private long startedAt;

    public float Value { get; private set; }

    /// <summary>Hedefi değiştirir. <paramref name="instant"/> ise geçişsiz uygular; yeniden çizimi çağıran ister.</summary>
    public void To(bool on, bool instant = false)
    {
        var next = on ? 1f : 0f;
        if (instant || !Motion.Enabled)
        {
            Motion.Remove(Step);
            Value = target = next;
            return;
        }
        if (next == target) return;
        target = next;
        from = Value;
        startedAt = Stopwatch.GetTimestamp();
        Motion.Add(Step);
    }

    private void Step()
    {
        var progress = Motion.Progress(startedAt, DurationMs);
        Value = from + (target - from) * Motion.EaseOut(progress);
        if (progress >= 1f)
        {
            Value = target;
            Motion.Remove(Step);
        }
        repaint();
    }
}
