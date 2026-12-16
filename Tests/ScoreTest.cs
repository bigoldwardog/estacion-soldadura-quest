using System;
class ScoreTest
{
    static int checks;
    static void Check(bool ok, string reason)
    {
        checks++;
        if (!ok) throw new Exception(reason);
    }
    static void Main()
    {
        var s = new PracticeScore();
        Check(!s.Pass(true), "Sin muestras no aprueba");
        for (int i = 0; i < 100; i++) s.Record(.01f, 15, 5, 2, 80);
        Check(s.Pass(true) && s.Quality == 100, "Pasada correcta");
        Check(!s.Pass(false), "Cobertura incompleta");
        s.UnsafeStarts++;
        Check(!s.Pass(true), "La máscara posterior no borra una infracción");
        foreach (var bad in new[] { "angle", "gap", "offset", "speed" })
        {
            s = new PracticeScore();
            s.Record(2, bad == "angle" ? 36 : 15, bad == "gap" ? 21 : 5,
                bad == "offset" ? 13 : 2, bad == "speed" ? 161 : 80);
            Check(!s.Pass(true), "Rechazo individual " + bad);
        }
        s = new PracticeScore();
        s.Record(1, 15, 5, 3, 0);
        s.Record(3, 15, 5, 3, 50);
        Check(s.Percent(s.PaceTime) == 75 && s.Pass(true), "Ponderación por tiempo");
        s.Interruptions = 12;
        Check(s.Flow == 0, "Flujo limitado a cero");
        foreach (float gap in new[] { -2f, 20f })
        {
            s = new PracticeScore();
            s.Record(1, 35, gap, 12, 10);
            Check(s.Pass(true), "Límites incluidos");
        }
        s = new PracticeScore();
        s.Record(float.NaN, 0, 0, 0, 10);
        s.Record(float.PositiveInfinity, 0, 0, 0, 10);
        s.Record(-1, 0, 0, 0, 10);
        Check(s.Seconds == 0 && !s.Pass(true), "Intervalos inválidos");
        s.Record(1, float.NaN, float.NaN, float.NaN, float.NaN);
        Check(!s.Pass(true), "Datos inválidos no aprueban");

        var w = new PerformanceWindow();
        for (int i = 0; i < 80; i++) w.Record(1.0 / 80);
        Check(Math.Abs(w.Fps - 80) < .001, "80 FPS medidos");
        Check(Math.Abs(w.P95FrameMs - 12.5) < .001, "Percentil 95");
        Check(!w.Record(0) && !w.Record(double.NaN), "Intervalos inválidos de FPS");
        w.Record(.5);
        Check(w.WorstFrameMs == 500 && w.Fps < 72, "Las pausas no se ocultan");
        w.Clear();
        Check(w.Count == 0 && w.Fps == 0, "Reinicio de ventana");
        Console.WriteLine("OK - " + checks + " comprobaciones");
    }
}
