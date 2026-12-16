using UnityEngine;

public sealed partial class WeldingPractice
{
    private bool heightMode, harness, clipped, blocked;
    private GameObject rail;
    private Renderer beltPad, clipPad;
    private TextMesh modeLabel;
    private UnityEngine.InputSystem.InputAction scenario;
    private int unprotected;

    private void BuildScenario()
    {
        if (xr) scenario = Action("Escenario", "<XRController>{LeftHand}/thumbstickClicked");
        modeLabel = Label("", new Vector3(.43f,1.731f,1.153f),.029f,Amber);
        rail = new GameObject("Plataforma simulada");
        rail.transform.SetParent(transform,false);
        for (int side=-1; side<=1; side+=2)
        {
            Cube("Poste",new Vector3(.83f*side,.58f,.7f), new Vector3(.045f,1.16f,.045f),Amber,rail.transform);
            Cube("Baranda",new Vector3(.83f*side,1.16f,.7f),new Vector3(.05f,.05f,.85f),Amber,rail.transform);
        }
        beltPad = Cube("Arnés",new Vector3(-.56f,1.025f,.47f),new Vector3(.14f,.09f,.12f),Amber,rail.transform).GetComponent<Renderer>();
        clipPad = Cube("Conexión",new Vector3(.56f,1.025f,.47f),new Vector3(.14f,.09f,.12f),Amber,rail.transform).GetComponent<Renderer>();
        UpdateScenario();
    }

    private void UpdateScenario()
    {
        rail.SetActive(heightMode);
        modeLabel.text = heightMode ? "ALTURA" : "PLACAS";
        beltPad.sharedMaterial = Paint(harness ? Mint : Amber);
        clipPad.sharedMaterial = Paint(clipped ? Mint : Amber);
    }

    private bool lastScenario;
    private void ScenarioControls()
    {
        var keys = UnityEngine.InputSystem.Keyboard.current;
        if (xr ? Pressed(scenario, UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.CommonUsages.primary2DAxisClick, ref lastScenario) : keys?.hKey.wasPressedThisFrame == true)
        {
            if (mixed) { CycleWorkPlate(); return; }
            heightMode = !heightMode;
            ResetPractice();
        }
        if (!heightMode || clipped) return;
        var pad = harness ? clipPad : beltPad;
        bool Touch(Hand hand) => hand.HadTracking && hand.HeldPlate == null && hand != torchHand &&
            hand != maskHand && hand.Gripping &&
            Vector3.Distance(hand.Object.transform.position,pad.transform.position) < .13f;
        if (xr ? Touch(left) || Touch(right) : keys?.eKey.wasPressedThisFrame == true)
        {
            if (xr) Pulse(Touch(left) ? left : right, .5f, .12f);
            if (harness) clipped = true;
            else harness = true;
            notice.PlayOneShot(bell);
            UpdateScenario();
        }
    }

    private TextMesh measures, verdict, guidance;
    private Plate unsafePlate, activePlate;
    private float sampleStart;
    private float sampleWindow, pace, nextReport;

    private void BuildMonitor()
    {
        measures = Label("", new Vector3(0,1.43f,1.153f), .035f, Color.white);
        verdict = Label("", new Vector3(0,1.35f,1.153f), .040f, Mint);
        guidance = Label("", new Vector3(0,1.283f,1.153f), .029f, Color.white);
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
            sampleStart = seam.DistanceAlongPath + Vector3.Distance(seam.Start, projection);
        }
        else
        {
            sampleWindow += dt;
            if (sampleWindow >= .1f)
            {
                float along = seam.DistanceAlongPath + Vector3.Distance(seam.Start, projection);
                pace = Mathf.Abs(along - sampleStart) * 1000 / sampleWindow;
                sampleStart = seam.DistanceAlongPath + Vector3.Distance(seam.Start, projection);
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
        bool pass = s.Pass(done) && unprotected == 0;
        if (done && !plate.Exported) { ExportResult(plate); plate.Exported = true; }
        if (!done && !welding && s.Seconds == 0 && s.UnsafeStarts + unprotected == 0)
        {
            measures.text = heightMode && !clipped ? "Confirma los dos bloques en orden" :
                !maskOn ? "Máscara a la izquierda" : "Placa en el centro";
            verdict.text = !maskOn ? "Mantén el botón lateral" : "Sigue la línea de color";
            verdict.color = Mint;
            guidance.text = xr ? (heightMode ? "Palanca derecha: altura" : mixed ? "A   Centrar     ·     Clic izq.   Cambiar placa" : "A   Centrar     ·     Clic izq.   Escenario") : "H cambia de escenario";
            return;
        }
        measures.text = done ?
            $"Ángulo {s.Percent(s.AngleTime)}%    Dist. {s.Percent(s.GapTime)}%    Ritmo {s.Percent(s.PaceTime)}%    Eje {s.Percent(s.PathTime)}%    Flujo {s.Flow}%" :
            welding ? $"{s.Angle:F0}°   ·   Altura {s.Gap:F0} mm   ·   {s.Speed:F0} mm/s   ·   Eje {s.Offset:F0} mm" :
            "Centra la punta y avanza sin interrumpir el arco";
        verdict.color = s.UnsafeStarts > 0 || (done && !pass) ? Amber : Mint;
        verdict.text = done ? (pass ? "APROBADO" : "RECHAZADO") + $"   /   Técnica {s.Quality}/100" :
            s.UnsafeStarts + unprotected > 0 ? "Infracción de seguridad · reinicia para aprobar" :
            welding ? s.Hint : "Objetivo   /   75 puntos y cero infracciones";
        guidance.text = $"Arco {s.Seconds:F1} s    ·    Cortes {s.Interruptions}    ·    Sin máscara {s.UnsafeStarts}    ·    Altura {unprotected}";
    }
}
