using System;
using System.Collections.Generic;

// Frame timing is independent of Unity so its aggregation can be verified without a headset.
public sealed class PerformanceWindow
{
    private readonly List<double> intervals = new();
    public double Seconds { get; private set; }
    public int Count => intervals.Count;
    public double Fps => Seconds > 0 ? Count / Seconds : 0;
    public double WorstFrameMs { get; private set; }
    public double P95FrameMs
    {
        get
        {
            if (Count == 0) return 0;
            var sorted = intervals.ToArray();
            Array.Sort(sorted);
            return sorted[Math.Max(0, (int)Math.Ceiling(sorted.Length * .95) - 1)] * 1000;
        }
    }
    public bool Record(double seconds)
    {
        if (seconds <= 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return false;
        intervals.Add(seconds);
        Seconds += seconds;
        WorstFrameMs = Math.Max(WorstFrameMs, seconds * 1000);
        return true;
    }
    public void Clear()
    {
        intervals.Clear();
        Seconds = WorstFrameMs = 0;
    }
}
