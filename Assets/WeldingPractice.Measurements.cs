using System;
using System.Globalization;
using System.IO;
using UnityEngine;

public sealed partial class WeldingPractice
{
    private readonly PerformanceWindow performance = new();
    private string buildRevision;
    private string BuildRevision
    {
        get
        {
            if (buildRevision == null)
            {
                var asset = Resources.Load<TextAsset>("BuildRevision");
                buildRevision = asset ? asset.text.Trim() : "sin-revision";
            }
            return buildRevision;
        }
    }
    private StreamWriter measurements;
    private bool attemptedMeasurements, arcDuringWindow;
    private double secondsSinceStart;
    private float lowestMeasuredFps = float.PositiveInfinity;

    private void SamplePerformance()
    {
        if (!performance.Record(Time.unscaledDeltaTime)) return;
        secondsSinceStart += Time.unscaledDeltaTime;
        if (performance.Seconds < 1) return;
        float fps = (float)performance.Fps;
        bool warmup = secondsSinceStart - performance.Seconds < 5;
        string moment = warmup || menuRoot ? "inicio" : arcDuringWindow ? "arco" : "objetos";
        if (!warmup) lowestMeasuredFps = Mathf.Min(lowestMeasuredFps, fps);
        if (stats)
        {
            stats.text = $"{fps:F0} FPS";
            stats.color = fps > 72 ? Mint : Amber;
        }
        Debug.Log($"[Taller] fps={fps:F1} fase={moment} peor={lowestMeasuredFps:F1} arco={arcDuringWindow}");
        try
        {
            if (!attemptedMeasurements)
            {
                attemptedMeasurements = true;
                string folder = Path.Combine(Application.persistentDataPath, "Evidencia");
                Directory.CreateDirectory(folder);
                string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
                measurements = new StreamWriter(Path.Combine(folder, "FPS-" + stamp + ".csv"));
                measurements.WriteLine("utc,version,revision,dispositivo,fase,calentamiento,frames,segundos,fps,p95_ms,peor_frame_ms,frecuencia_hz");
                Debug.Log("[Evidencia] " + folder);
            }
            if (measurements != null)
            {
                string device = (Application.isEditor ? "EDITOR-" : "") + SystemInfo.deviceModel.Replace(',', ' ');
                double refresh = 0;
                var display = UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager?.activeLoader
                    ?.GetLoadedSubsystem<UnityEngine.XR.XRDisplaySubsystem>();
                if (display != null && display.TryGetDisplayRefreshRate(out float hz)) refresh = hz;
                measurements.WriteLine(FormattableString.Invariant(
                    $"{DateTime.UtcNow:O},{Application.version},{BuildRevision},{device},{moment},{warmup},{performance.Count},{performance.Seconds:F4},{fps:F3},{performance.P95FrameMs:F3},{performance.WorstFrameMs:F3},{refresh:F1}"));
                measurements.Flush();
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Evidencia] No se pudo escribir CSV: " + e.Message);
            CloseMeasurements();
        }
        performance.Clear();
        arcDuringWindow = false;
    }

    [Serializable]
    private sealed class PracticeResult
    {
        public string utc, version, revision, device, plate, scenario;
        public int coverage, angle, gap, path, pace, flow, quality, unsafeStarts, unsafeHeight;
        public float arcSeconds;
        public bool passed;
    }

    private void ExportResult(Plate plate)
    {
        var s = plate.Score;
        var result = new PracticeResult
        {
            utc = DateTime.UtcNow.ToString("O"),
            version = Application.version,
            revision = BuildRevision,
            device = SystemInfo.deviceModel,
            plate = plate.Name,
            scenario = heightMode ? "altura" : "suelo",
            coverage = Mathf.RoundToInt(100f * plate.Count / plate.Seam.Length),
            angle = s.Percent(s.AngleTime), gap = s.Percent(s.GapTime),
            path = s.Percent(s.PathTime), pace = s.Percent(s.PaceTime),
            flow = s.Flow, quality = s.Quality, unsafeStarts = s.UnsafeStarts,
            unsafeHeight = unprotected, arcSeconds = s.Seconds,
            passed = s.Pass(plate.Count == plate.Seam.Length) && unprotected == 0
        };
        try
        {
            string folder = Path.Combine(Application.persistentDataPath, "Evidencia");
            Directory.CreateDirectory(folder);
            string name = "Resultado-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + plate.Name + ".json";
            File.WriteAllText(Path.Combine(folder, name), JsonUtility.ToJson(result, true));
        }
        catch (Exception e) { Debug.LogWarning("[Evidencia] Resultado: " + e.Message); }
    }

    private void CloseMeasurements()
    {
        measurements?.Dispose();
        measurements = null;
    }
}
