// Umbrales de entrenamiento para los mandos. No son parámetros industriales.
public sealed class PracticeScore
{
    public float Seconds, AngleTime, GapTime, PathTime, PaceTime;
    public int Interruptions, UnsafeStarts;
    public float Angle, Gap, Offset, Speed;
    public bool GoodAngle => Angle >= 0 && Angle <= 35;
    public bool GoodGap => Gap >= -2 && Gap <= 20;
    public bool GoodPath => Offset >= 0 && Offset <= 12;
    public bool GoodSpeed => Speed >= 10 && Speed <= 160;
    public int Percent(float value) => Seconds <= 0 ? 0 : (int)System.Math.Clamp(100 * value / Seconds + .5f, 0, 100);
    public int Flow => System.Math.Max(0, 100 - 15 * Interruptions);
    public int Quality => Seconds <= 0 ? 0 :
        (Percent(AngleTime) + Percent(GapTime) + Percent(PathTime) + Percent(PaceTime) + Flow) / 5;
    public bool Pass(bool complete) => complete && UnsafeStarts == 0 && Quality >= 75 &&
        Percent(PaceTime) >= 50 && Percent(GapTime) >= 50 && Percent(AngleTime) >= 50 &&
        Percent(PathTime) >= 50;
    public string Hint => !GoodGap ? "Ajusta la separación" : !GoodAngle ? "Reduce la inclinación" :
        !GoodPath ? "Centra la boquilla" : !GoodSpeed ? (Speed < 10 ? "Avanza" : "Avanza más lento") : "Mantén el recorrido";

    public void Record(float dt, float angle, float gap, float offset, float speed)
    {
        if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) return;
        Angle = angle;
        Gap = gap;
        Offset = offset;
        Speed = speed;
        Seconds += dt;
        if (GoodAngle) AngleTime += dt;
        if (GoodGap) GapTime += dt;
        if (GoodPath) PathTime += dt;
        if (GoodSpeed) PaceTime += dt;
    }
}
