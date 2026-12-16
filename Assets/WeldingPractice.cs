using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.Rendering;

public sealed partial class WeldingPractice : MonoBehaviour
{
    private static readonly Vector3 MaskRest = new(-0.36f, 1.105f, 0.68f);
    private static readonly Vector3 TorchRest = new(0.36f, 1.04f, 0.64f);
    private static readonly Color Mint = new(0.42f, 0.94f, 0.72f);
    private static readonly Color Amber = new(1f, 0.69f, 0.30f);

    private sealed class Hand
    {
        public GameObject Object;
        public InputAction Position, Rotation, Tracked, Grip, Trigger, Reset;
        public bool GripWasDown;
        public Plate HeldPlate;
        public Vector3 GripOffset, LastPosition, ThrowVelocity;
        public Quaternion GripRotation;
        public bool HadTracking;

        public XRNode Node;
        public bool Gripping, Firing, ResetDown;
        public string Source = "sin datos";
        public bool UpdatePose()
        {
            var device = InputDevices.GetDeviceAtXRNode(Node);
            bool pos = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out var point);
            bool rot = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out var rotation);
            bool native = pos && rot && Quaternion.Dot(rotation, rotation) > .5f;
            if (!native)
            {
                point = Position.ReadValue<Vector3>();
                rotation = Rotation.ReadValue<Quaternion>();
            }
            bool signal = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool isTracked);
            bool tracked = (native || point.sqrMagnitude > .000001f) && Quaternion.Dot(rotation, rotation) > .5f &&
                (!signal || isTracked || Tracked.ReadValue<float>() > .5f);
            Source = !device.isValid && !tracked ? "ausente" : !tracked ? "sin pose" : native ? "XR" : "acción";
            Object.SetActive(tracked);
            Gripping = tracked && (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float grip) ?
                grip > .55f : Grip.ReadValue<float>() > .55f);
            Firing = tracked && (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float trigger) ?
                trigger > .6f : Trigger.ReadValue<float>() > .6f);
            ResetDown = tracked && (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool reset) ?
                reset : Reset.ReadValue<float>() > .5f);
            if (tracked) Object.transform.SetLocalPositionAndRotation(point, rotation);
            return tracked;
        }

        public string State(Camera camera)
        {
            if (!Object.activeSelf) return Source;
            var p = camera.WorldToViewportPoint(Object.transform.position);
            bool visible = p.z > 0 && p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1;
            return $"{Source} enCampo={visible} grip={Gripping} gatillo={Firing}";
        }
    }

    private readonly List<InputAction> actions = new();
    private readonly Dictionary<Color, Material> materials = new();
    private readonly GameObject[] sparks = new GameObject[8];
    private Shader colorShader;
    private Material worldTextInk;
    private Transform rig, mask, torch, tip;
    private Camera view;
    private GameObject arc, arcHalo, afterimage;
    private Material arcHaloMaterial, afterimageMaterial;
    private Renderer arcRenderer;
    private readonly Renderer[] sparkRenderers = new Renderer[8];
    private Material veil;
    private TextMesh status, progress;
    private Hand left, right, maskHand, torchHand;
    private bool headReady;
    private float nextPoseLog;
    private bool xr, maskOn, requireRelease, deskTorch, preferFloor = true;
    private float arcStarted;
    private float flareStarted = float.NegativeInfinity;
    private bool flareUsedThisPress;
    private Vector3 flareOrigin;
    private int previousSegment = -1;
    private Plate displayedPlate, previousPlate, lastDisplayedPlate;
    private int lastDisplayedCount = -1;
    private bool lastDisplayedMask;

    private void Start()
    {
        colorShader = Resources.Load<Shader>("TallerColor");
        var manager = XRGeneralSettings.Instance?.Manager;
        xr = !System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-soldaduraDesktop") &&
            manager != null && manager.activeLoader != null;
        if (Application.platform == RuntimePlatform.Android && !xr)
            Debug.LogError("No se inició OpenXR en Android.");

        rig = new GameObject("Origen de seguimiento").transform;
        view = new GameObject("Vista").AddComponent<Camera>();
        view.transform.SetParent(rig, false);
        view.transform.localPosition = new Vector3(0, 1.57f, 0);
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.07f, 0.10f, 0.13f);
        view.nearClipPlane = 0.045f;
        view.farClipPlane = 24;
        view.allowHDR = false;
        view.allowMSAA = true;
        if (xr)
        {
            var subsystem = manager.activeLoader.GetLoadedSubsystem<XRInputSubsystem>();
            if (subsystem != null)
                preferFloor = subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor) ||
                    subsystem.GetTrackingOriginMode() == TrackingOriginModeFlags.Floor;
            if (!preferFloor)
                rig.position = Vector3.up * 1.57f;
            left = CreateHand("LeftHand");
            right = CreateHand("RightHand");
            Application.onBeforeRender += UpdateHead;
        }
        else
        {
            view.transform.SetPositionAndRotation(new Vector3(0, 1.55f, -0.22f), Quaternion.Euler(32, 0, 0));
            view.fieldOfView = 57;
        }

        BuildWorkshop();
        BuildVisor();
        BuildMonitor();
        BuildSignals();
        SetupRoom();
        BuildScenario();
        RefreshFeedback();
        BatchWorkshop();
        OpenMenu();
    }

    private InputAction Action(string name, string binding)
    {
        var action = new InputAction(name, InputActionType.PassThrough, binding);
        actions.Add(action);
        action.Enable();
        return action;
    }

    private Hand CreateHand(string usage)
    {
        var visual = new GameObject(usage);
        visual.transform.SetParent(rig, false);
        Cube("Mando", Vector3.zero, new Vector3(.043f, .043f, .10f), usage == "LeftHand" ? new Color(.15f,.76f,1) : Amber, visual.transform);
        Cube("Indicador", new Vector3(0, .023f, .028f), new Vector3(.03f, .009f, .038f), Color.white, visual.transform);
        string path = "<XRController>{" + usage + "}/";
        return new Hand
        {
            Object = visual,
            Node = usage == "LeftHand" ? XRNode.LeftHand : XRNode.RightHand,
            Position = Action(usage + " position", path + "devicePosition"),
            Rotation = Action(usage + " rotation", path + "deviceRotation"),
            Tracked = Action(usage + " tracked", path + "isTracked"),
            Grip = Action(usage + " grip", path + "grip"),
            Trigger = Action(usage + " trigger", path + "trigger"),
            Reset = Action(usage + " reset", path + "secondaryButton")
        };
    }

    private void UpdateHead()
    {
        // OpenXR publishes the center-eye pose independently of the input action isTracked.
        var hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!hmd.isValid) hmd = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        bool tracked = false;
        bool signal = hmd.isValid && hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out tracked);
        if (!hmd.isValid || (signal && !tracked))
        {
            headReady = false;
            requireRelease = true;
            return;
        }
        if (!hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition, out var point) &&
            !hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out point))
            point = InputTracking.GetLocalPosition(XRNode.CenterEye);
        if (!hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation, out var rotation) &&
            !hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out rotation))
            rotation = InputTracking.GetLocalRotation(XRNode.CenterEye);
        if (Quaternion.Dot(rotation,rotation) < .5f) return;
        if (!headReady && !signal && point == Vector3.zero && rotation == Quaternion.identity) return;
        headReady = true;
        view.transform.SetLocalPositionAndRotation(point,rotation);
    }

    private void BuildWorkshop()
    {
        Color navy = new(.12f, .18f, .22f);
        Color frame = new(.20f, .26f, .28f);
        Color steel = new(.51f, .59f, .62f);
        Color charcoal = new(.11f, .13f, .14f);
        Cube("Piso", new Vector3(0, -.065f, .75f), new Vector3(11, .12f, 11), navy, solid: true);
        Cube("Pared", new Vector3(0, 1.6f, 2.45f), new Vector3(8, 3.2f, .12f), new Color(.16f, .24f, .28f), solid: true);
        Cube("Zócalo", new Vector3(0, .18f, 2.37f), new Vector3(8, .36f, .06f), frame);
        virtualTop = Cube("Mesa", new Vector3(0, .93f, .76f), new Vector3(1.48f, .10f, .78f), frame, solid: true).GetComponent<BoxCollider>();
        foreach (float x in new[] { -.64f, .64f })
        {
            foreach (float z in new[] { .44f, 1.08f })
                Cube("Pata", new Vector3(x, .44f, z), new Vector3(.09f, .88f, .09f), charcoal);
            Cube("Refuerzo", new Vector3(x, .29f, .76f), new Vector3(.055f, .07f, .64f), frame);
        }
        for (int i = 0; i < 12; i++)
            Cube("Borde de seguridad", new Vector3(-.66f + i * .12f, .943f, .366f),
                new Vector3(.077f, .033f, .007f), i % 2 == 0 ? Amber : charcoal);

        BuildPlates(steel, charcoal, frame);

        mask = new GameObject("Máscara").transform;
        Cube("Carcasa", Vector3.zero, new Vector3(.158f, .174f, .085f), Amber, mask);
        Cube("Ventana", new Vector3(0, .035f, -.047f), new Vector3(.12f, .046f, .012f), charcoal, mask);
        Cube("Mentonera", new Vector3(0, -.075f, -.02f), new Vector3(.132f, .049f, .09f), frame, mask);
        mask.SetParent(transform,false);
        maskBody = MakeTool(mask,new Vector3(.16f,.18f,.10f),Vector3.zero);
        mask.position = MaskRest;
        mask.rotation = Quaternion.Euler(16, -12, 0);

        torch = new GameObject("Antorcha").transform;
        torch.SetParent(transform,false);
        Cube("Empuñadura", new Vector3(0, 0, .025f), new Vector3(.043f, .039f, .135f), Amber, torch);
        Cube("Cuello", new Vector3(0, -.018f, .105f), new Vector3(.025f, .026f, .044f), charcoal, torch);
        tip = Cube("Boquilla", new Vector3(0, -.050f, .128f), new Vector3(.019f, .057f, .020f), steel, torch).transform;
        torchBody = MakeTool(torch,new Vector3(.044f,.10f,.19f),new Vector3(0,-.03f,.05f));
        PlaceTorchOnTable();

        arc = Cube("Arco", Vector3.zero, Vector3.one * .023f, new Color(1, .81f, .49f));
        arcRenderer = arc.GetComponent<Renderer>();
        arcHalo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        arcHalo.name = "Halo del arco";
        arcHalo.transform.SetParent(transform, false);
        Destroy(arcHalo.GetComponent<Collider>());
        arcHaloMaterial = new Material(Resources.Load<Shader>("TallerHalo"));
        var haloRenderer = arcHalo.GetComponent<Renderer>();
        haloRenderer.sharedMaterial = arcHaloMaterial;
        haloRenderer.shadowCastingMode = ShadowCastingMode.Off;
        haloRenderer.receiveShadows = false;
        arcHalo.SetActive(false);
        afterimage = Instantiate(arcHalo, transform);
        afterimage.name = "Posimagen del arco";
        Destroy(afterimage.GetComponent<Collider>());
        afterimageMaterial = new Material(arcHaloMaterial);
        afterimage.GetComponent<Renderer>().sharedMaterial = afterimageMaterial;
        arc.SetActive(false);
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = Cube("Chispa", Vector3.zero, new Vector3(.004f, .004f, .016f), Amber);
            sparkRenderers[i] = sparks[i].GetComponent<Renderer>();
            sparks[i].SetActive(false);
        }

        Cube("Panel", new Vector3(0,1.48f,1.19f), new Vector3(1.24f,.62f,.035f),new Color(.035f,.073f,.103f));
        Cube("Cabecera",new Vector3(0,1.731f,1.168f),new Vector3(1.23f,.105f,.005f),new Color(.056f,.17f,.20f));
        Cube("Separador",new Vector3(0,1.675f,1.164f),new Vector3(1.23f,.005f,.004f),Mint);
        Label("SOLDADURA",new Vector3(0,1.73f,1.153f),.042f,Mint);
        status = Label("",new Vector3(0,1.607f,1.153f),.052f,Color.white);
        progress = Label("",new Vector3(0,1.515f,1.153f),.038f,Mint);
        controls = Label(xr ? "X   Mesa     B + Y   Repetir     A + X   Liberar" : "M   Máscara     T   Antorcha     R   Reiniciar",
            new Vector3(0,1.218f,1.153f),.031f,new Color(.78f,.88f,.96f));
    }

    private void BuildVisor()
    {
        var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(screen.GetComponent<Collider>());
        screen.name = "Filtro de máscara y deslumbramiento";
        screen.transform.SetParent(view.transform, false);
        screen.transform.localPosition = Vector3.forward * .135f;
        screen.transform.localScale = new Vector3(1.3f, 1.3f, 1);
        var renderer = screen.GetComponent<Renderer>();
        veil = new Material(Resources.Load<Shader>("TallerVisor"));
        renderer.sharedMaterial = veil;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void Update()
    {
        SamplePerformance();
        if (xr)
        {
            UpdateHead();
            if (ChoosingMode()) return;
            RoomControls();
            if (scanMode && step==0 && !PhysicalTable) { ShowWorkshop(false); left.UpdatePose(); right.UpdatePose(); return; }
            if (step > 0) { left.UpdatePose(); right.UpdatePose(); return; }
            ReadHand(left);
            ReadHand(right);
            CheckPracticeReset();
        }
        else
        {
            var keyboard = Keyboard.current;
            if (keyboard?.mKey.wasPressedThisFrame == true)
                EquipMask(!maskOn);
            if (keyboard?.tKey.wasPressedThisFrame == true)
            {
                deskTorch = !deskTorch;
                if (!deskTorch)
                    PlaceTorchOnTable();
            }
            if (keyboard?.rKey.wasPressedThisFrame == true)
                ResetPractice();
            SelectDesktopPlate(keyboard);
        }

        ScenarioControls();
        RecoverLostPlates();
        RecoverTools();
        bool trigger = xr ? torchHand != null && torchHand.Firing :
            deskTorch && Mouse.current?.leftButton.isPressed == true;
        if (!trigger)
        {
            requireRelease = false;
            flareUsedThisPress = false;
        }

        Vector3 contact = ContactPoint();
        Plate target = FindContact(contact, out int segment, out Vector3 origin);
        if (target != null)
            displayedPlate = target;
        bool ready = target != null && target.Count < target.Seam.Length;
        bool placementTracked = !currentAnchor ||
            currentAnchor.trackingState == UnityEngine.XR.ARSubsystems.TrackingState.Tracking;
        bool arcActive = trigger && ready && !requireRelease && (!xr || headReady) && placementTracked;
        bool denied = arcActive && heightMode && !clipped;
        if (denied && !blocked)
        {
            unprotected++;
            notice.PlayOneShot(warning);
        }
        blocked = denied;
        arcActive &= !denied;
        bool welding = arcActive && maskOn;
        Evaluate(target, segment, contact, arcActive, welding);
        if (welding)
            MarkWeld(target, segment);
        else
        {
            previousPlate = null;
            previousSegment = -1;
        }
        float now = Time.unscaledTime;
        if (maskOn)
            flareStarted = float.NegativeInfinity;
        else if (arcActive && !flareUsedThisPress && now - flareStarted >= 1.75f)
        {
            flareStarted = now;
            flareOrigin = origin;
            flareUsedThisPress = true;
        }

        Signals(arcActive, welding && target.Count == target.Seam.Length);
        AnimateArc(arcActive, origin, now);
        UpdateAfterimage(now);
        if (maskOn)
            veil.color = new Color(.006f, .022f, .016f, .75f);
        else
        {
            float elapsed = now - flareStarted;
            const float riseTime = .20f;
            const float recoveryTime = .65f;
            float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / riseTime));
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - riseTime) / recoveryTime));
            veil.color = new Color(.95f, .98f, 1f, .35f * rise * fade);
        }

        if (heightMode && !clipped)
            status.text = !xr ? "E: confirmar arnés y después conexión" :
                harness ? "Grip en bloque derecho: conectar arnés" : "Grip en bloque izquierdo: equipar arnés";
        else if (arcActive && !maskOn)
            status.text = "Arco sin protección. Ponte la máscara.";
        else if (requireRelease)
            status.text = "Suelta el gatillo para volver a empezar.";
        else if (target != null && !ready)
            status.text = "Cordón completo. Práctica terminada.";
        else if (!maskOn)
            status.text = xr ? (maskHand == null ? "1   Toma la máscara con grip" : "Llévala a tu cara") : "Pulsa M para ponerte la máscara.";
        else if (torchHand == null && !deskTorch)
            status.text = xr ? "2   Agarra la antorcha con grip" : "Pulsa T para tomar la antorcha.";
        else if (welding)
            status.text = "Recorre la ranura";
        else
            status.text = ready ? "4   Aprieta el gatillo y avanza" : "3   Acerca la punta a la ranura";
        if (xr && Time.unscaledTime < confirmUntil) status.text = "Posición ajustada";
        status.color = (arcActive && !maskOn) || requireRelease ? Amber : Color.white;
        RefreshFeedback();
        Report(welding);
    }

    private void ReadHand(Hand hand)
    {
        if (!hand.UpdatePose())
        {
            if (maskHand == hand)
                ReturnMask();
            if (torchHand == hand)
                PlaceTorchOnTable();
            hand.ResetDown = false;
            ReleasePlate(hand, Vector3.zero);
            hand.HadTracking = false;
            hand.GripWasDown = false;
            return;
        }

        bool grip = hand.Gripping;
        Transform controller = hand.Object.transform;
        UpdateThrowVelocity(hand, controller.position);
        if (grip && !hand.GripWasDown && hand.HeldPlate == null)
        {
            if (!maskOn && maskHand == null && torchHand != hand &&
                Vector3.Distance(controller.position, mask.position) < .19f)
            { ToolPhysics(maskBody,false); maskHand = hand; Pulse(hand); }
            else if (torchHand == null && maskHand != hand &&
                Vector3.Distance(controller.position, torch.position) < .19f)
            { ToolPhysics(torchBody,false); torchHand = hand; Pulse(hand); }
            else if (maskOn && torchHand != hand &&
                Vector3.Distance(controller.position, view.transform.position + view.transform.forward * .15f) < .20f)
                EquipMask(false);
            else
                TryGrabPlate(hand, controller);
        }

        if (maskHand == hand)
        {
            if (!grip && PhysicalTable) { maskHand = null; ToolPhysics(maskBody,true); }
            else if (!grip) ReturnMask();
            else if (Vector3.Distance(controller.position, view.transform.position + view.transform.forward * .13f) < .18f)
                EquipMask(true);
            else
                mask.SetPositionAndRotation(controller.position, controller.rotation);
        }
        if (torchHand == hand)
        {
            if (grip)
                torch.SetPositionAndRotation(controller.position, controller.rotation);
            else if (PhysicalTable) { torchHand = null; ToolPhysics(torchBody,true); }
            else PlaceTorchOnTable();
        }
        UpdateHeldPlate(hand, controller, grip);
        hand.GripWasDown = grip;
    }

    private void EquipMask(bool equipped)
    {
        if (equipped) Pulse(maskHand, .45f, .12f);
        maskOn = equipped;
        if (equipped)
        {
            maskHand = null;
            mask.gameObject.SetActive(false);
        }
        else
            ReturnMask();
    }

    private void ReturnMask()
    {
        ToolPhysics(maskBody,false);
        maskHand = null;
        mask.gameObject.SetActive(true);
        mask.SetLocalPositionAndRotation(MaskRest, Quaternion.Euler(16, -12, 0));
    }

    private void PlaceTorchOnTable()
    {
        ToolPhysics(torchBody,false);
        torchHand = null;
        torch.SetLocalPositionAndRotation(TorchRest, Quaternion.Euler(-10, 30, 0));
    }

    private Vector3 ContactPoint()
    {
        if (xr && torchHand != null)
            return tip.TransformPoint(Vector3.down * .027f);

        if (!xr && deskTorch && Mouse.current != null)
        {
            Ray ray = view.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, Vector3.up * (TableHeight + PlateThickness));
            if (plane.Raycast(ray, out float distance))
            {
                Vector3 point = ray.GetPoint(distance);
                torch.rotation = Quaternion.Euler(30, -25, 0);
                torch.position += point - tip.TransformPoint(Vector3.down * .027f);
                return point;
            }
        }
        return Vector3.positiveInfinity;
    }

    private void AnimateArc(bool active, Vector3 origin, float now)
    {
        if (arc.activeSelf != active)
        {
            if (active)
                arcStarted = now;
            arc.SetActive(active);
            foreach (var spark in sparks)
                spark.SetActive(active);
        }
        arcHalo.SetActive(active && !maskOn);
        if (!active)
            return;
        arc.transform.SetPositionAndRotation(origin, Quaternion.Euler(18, now * 72, 38));
        arc.transform.localScale = Vector3.one * (maskOn ? .012f : .038f);
        if (!maskOn)
            PositionGlow(arcHalo.transform, origin, .24f);
        arcRenderer.sharedMaterial = maskOn ? Paint(new Color(.32f, .46f, .41f)) : Paint(new Color(.96f, .99f, 1f));
        var sparkMaterial = maskOn ? Paint(new Color(.43f, .27f, .15f)) : Paint(new Color(1f, .79f, .39f));
        var sparkScale = maskOn ? new Vector3(.0025f, .0025f, .011f) : new Vector3(.005f, .005f, .024f);
        for (int i = 0; i < sparks.Length; i++)
        {
            float t = Mathf.Repeat((now - arcStarted) * 3.3f + i * .127f, 1);
            float angle = i * 2.39996f;
            Vector3 direction = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            sparks[i].transform.position = origin + direction * (.135f * t) + Vector3.up * (.24f * t * (1 - t));
            sparks[i].transform.rotation = Quaternion.LookRotation(direction + Vector3.up * (1 - 2 * t));
            sparkRenderers[i].sharedMaterial = sparkMaterial;
            sparks[i].transform.localScale = sparkScale * (1 - .8f * t);
        }
    }

    private void UpdateAfterimage(float now)
    {
        float elapsed = now - flareStarted;
        bool visible = !maskOn && elapsed >= .20f && elapsed < 1.05f;
        afterimage.SetActive(visible);
        if (!visible)
            return;

        float phase = (elapsed - .20f) / .85f;
        float opacity = .28f * Mathf.SmoothStep(0, 1, Mathf.Clamp01(phase * 5)) * (1 - phase);
        afterimageMaterial.SetColor("_Tint", new Color(.44f, .65f, .87f, opacity));
        PositionGlow(afterimage.transform, flareOrigin, .14f);
    }

    private void PositionGlow(Transform glow, Vector3 origin, float size)
    {
        Vector3 towardViewer = view.transform.position - origin;
        if (towardViewer.sqrMagnitude <= .001f)
            return;

        Vector3 normal = towardViewer.normalized;
        glow.SetPositionAndRotation(origin + normal * .023f, Quaternion.LookRotation(normal));
        glow.localScale = Vector3.one * size;
    }

    private void RefreshFeedback()
    {
        Plate plate = displayedPlate;
        int count = plate.Count;
        if (lastDisplayedPlate == plate && lastDisplayedCount == count && lastDisplayedMask == maskOn)
            return;
        lastDisplayedPlate = plate;
        lastDisplayedCount = count;
        lastDisplayedMask = maskOn;
        int percent = Mathf.RoundToInt(count * 100f / plate.Seam.Length);
        progress.text = plate.Name + "  ·  " + percent + "%  /  " + (maskOn ? "Máscara puesta" : "Máscara fuera");
    }
    private GameObject Cube(string name, Vector3 position, Vector3 scale, Color color, Transform parent = null, bool solid = false)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent == null ? transform : parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        if (!solid)
            Destroy(cube.GetComponent<Collider>());
        var renderer = cube.GetComponent<Renderer>();
        renderer.sharedMaterial = Paint(color);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return cube;
    }

    private Material Paint(Color color)
    {
        if (!materials.TryGetValue(color, out var material))
        {
            material = new Material(colorShader) { color = color };
            materials.Add(color, material);
        }
        return material;
    }

    private TextMesh Label(string text, Vector3 position, float size, Color color)
    {
        var label = new GameObject(text).AddComponent<TextMesh>();
        label.transform.SetParent(transform, false);
        label.transform.position = position;
        label.text = text;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (!worldTextInk)
            worldTextInk = new Material(Resources.Load<Shader>("WorldText")) { mainTexture = label.font.material.mainTexture };
        label.GetComponent<MeshRenderer>().sharedMaterial = worldTextInk;
        label.fontSize = 80;
        label.characterSize = size * .125f;
        label.color = color;
        float width = Mathf.Abs(position.x) > .9f ? .56f :
            Mathf.Abs(position.x) > .3f ? .32f : position.y > 1.69f && position.y < 1.8f ? .48f : 1.13f;
        rows.Add(new PanelRow { text = label, renderer = label.GetComponent<Renderer>(),
            origin = position, width = width, height = size });
        return label;
    }

    private sealed class PanelRow
    {
        public TextMesh text;
        public Renderer renderer;
        public Vector3 origin;
        public float width, height;
        public string last;
    }
    private readonly List<PanelRow> rows = new();

    private void LateUpdate()
    {
        if (worldTextInk && status && worldTextInk.mainTexture != status.font.material.mainTexture)
            worldTextInk.mainTexture = status.font.material.mainTexture;
        if (xr && Time.unscaledTime >= nextPoseLog)
        {
            nextPoseLog = Time.unscaledTime + 1;
            var panel = view.transform.InverseTransformPoint(status.transform.position);
            Debug.Log($"[Mandos] I={left.State(view)} D={right.State(view)}");
            Debug.Log($"[Vista] lista={headReady} inclinacion={Mathf.RoundToInt(view.transform.forward.y*100)} panelY={panel.y:F2} mesaY={transform.position.y:F2}");
        }
        foreach (var row in rows)
        {
            string value = row.text.text;
            if (value == row.last || string.IsNullOrEmpty(value)) continue;
            Bounds bounds = row.renderer.localBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0) continue;
            float scale = Mathf.Min(row.width / bounds.size.x, row.height / bounds.size.y);
            row.text.transform.localScale = Vector3.one * scale;
            row.text.transform.localPosition = row.origin - bounds.center * scale;
            row.last = value;
        }
    }

    private void OnDestroy()
    {
        Application.onBeforeRender -= UpdateHead;
        Destroy(worldTextInk);
        Destroy(worktopInk);
        Destroy(titleInk);
        Destroy(hintFont);
        Destroy(hintInk);
        ClearSurface();
        CloseMeasurements();
        ClearRoomOccluders();
        if (mruk) { mruk.SceneLoadedEvent.RemoveListener(RoomLoaded); Destroy(mruk.gameObject); }
        if (session) Destroy(session.gameObject);
        if (rig) Destroy(rig.gameObject);
        Destroy(shadowInk);
        Destroy(depth);
        Destroy(sparkSound);
        Destroy(bell);
        Destroy(warning);
        foreach (var action in actions)
            action.Dispose();
        foreach (var material in materials.Values)
            Destroy(material);
        if (veil != null)
            Destroy(veil);
        if (arcHaloMaterial != null)
            Destroy(arcHaloMaterial);
        if (afterimageMaterial != null)
            Destroy(afterimageMaterial);
    }
}
