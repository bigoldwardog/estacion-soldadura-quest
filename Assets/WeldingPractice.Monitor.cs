using UnityEngine;

public sealed partial class WeldingPractice
{
    private TextMesh measures, verdict, guidance;
    private Plate unsafePlate, activePlate;
    private Vector3 sampleStart;
    private float sampleWindow, pace, nextReport;

    private void BuildMonitor()
    {
        measures = Label("", new Vector3(0,1.473f,1.166f), .025f, Color.white);
        verdict = Label("", new Vector3(0,1.398f,1.166f), .029f, Mint);
        guidance = Label("", new Vector3(0,1.325f,1.166f), .023f, Color.white);
    }

    private void Evaluate(Plate plate, int segment, Vector3 point, bool arcOn, bool welding)
    {
        if (!arcOn || maskOn) unsafePlate = null;
        else if (unsafePlate != plate)
        {
            unsafePlate = plate;
            plate.Score.UnsafeStarts++;
        }

        if (!welding) { activePlate = null; return; }
        var surface = plate.Body.transform;
        Vector3 local = surface.InverseTransformPoint(point);
        float gap = (local.y - PlateSurface) * 1000;
        local.y = PlateSurface;
        var seam = plate.Seam[segment];
        Vector3 projection = seam.ClosestPoint(local);
        float offset = Vector3.Distance(projection, local) * 1000;
        var score = plate.Score;
        float dt = Time.unscaledDeltaTime;
        if (activePlate != plate)
        {
            if (score.Seconds > 0) score.Interruptions++;
            activePlate = plate;
            sampleWindow = pace = 0;
            sampleStart = projection;
        }
        else
        {
            sampleWindow += dt;
            if (sampleWindow >= .1f)
            {
                pace = Vector3.Distance(sampleStart, projection) * 1000 / sampleWindow;
                sampleStart = projection;
                sampleWindow = 0;
            }
        }
        score.Record(dt, Vector3.Angle(tip.up, surface.up), gap, offset, pace);
    }

    private void Report(bool welding)
    {
        if (Time.unscaledTime < nextReport) return;
        nextReport = Time.unscaledTime + .12f;
        var plate = displayedPlate;
        var s = plate.Score;
        bool done = plate.Count == plate.Seam.Length;
        bool pass = s.Pass(done);
        measures.text = done ?
            $"Ángulo {s.Percent(s.AngleTime)}%    Dist. {s.Percent(s.GapTime)}%    Ritmo {s.Percent(s.PaceTime)}%    Eje {s.Percent(s.PathTime)}%    Flujo {s.Flow}%" :
            welding ? $"Inclinación {s.Angle:F0}°    Altura {s.Gap:F0} mm    Avance {s.Speed:F0} mm/s    Desvío {s.Offset:F0} mm" :
            "Centra la punta y avanza sin interrumpir el arco";
        verdict.color = s.UnsafeStarts > 0 || (done && !pass) ? Amber : Mint;
        verdict.text = done ? (pass ? "APROBADO" : "RECHAZADO") + $"   /   Técnica {s.Quality}/100" :
            s.UnsafeStarts > 0 ? "Intento sin máscara · reinicia para aprobar" :
            welding ? s.Hint : "Objetivo   /   75 puntos y cero infracciones";
        guidance.text = $"Arco {s.Seconds:F1} s    ·    Cortes {s.Interruptions}    ·    Sin máscara {s.UnsafeStarts}";
    }
}
