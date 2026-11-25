using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.Rendering;

public sealed class WeldingPractice : MonoBehaviour
{
    private const int SegmentCount = 32;
    private const float SeamLength = 0.46f;
    private const float PlateHeight = 1.006f;
    private const float SeamZ = 0.68f;
    private static readonly Vector3 MaskRest = new(-0.36f, 1.105f, 0.68f);
    private static readonly Vector3 TorchRest = new(0.36f, 1.04f, 0.64f);
    private static readonly Color Mint = new(0.42f, 0.94f, 0.72f);
    private static readonly Color Amber = new(1f, 0.69f, 0.30f);

    private sealed class Hand
    {
        public GameObject Object;
        public InputAction Position, Rotation, Tracked, Grip, Trigger, Reset;
        public bool GripWasDown, ResetWasDown;

        public bool UpdatePose()
        {
            bool tracked = Tracked.ReadValue<float>() > 0.5f;
            Object.SetActive(tracked);
            if (tracked)
                Object.transform.SetLocalPositionAndRotation(Position.ReadValue<Vector3>(), Rotation.ReadValue<Quaternion>());
            return tracked;
        }
    }

    private readonly List<InputAction> actions = new();
    private readonly Dictionary<Color, Material> materials = new();
    private readonly Renderer[] seam = new Renderer[SegmentCount];
    private readonly bool[] welded = new bool[SegmentCount];
    private readonly GameObject[] sparks = new GameObject[8];
    private Shader colorShader;
    private Transform rig, mask, torch, tip;
    private Camera view;
    private GameObject arc, arcHalo, afterimage;
    private Material arcHaloMaterial, afterimageMaterial;
    private Renderer arcRenderer;
    private readonly Renderer[] sparkRenderers = new Renderer[8];
    private Material veil;
    private TextMesh status, progress;
    private Hand left, right, maskHand, torchHand;
    private InputAction headPosition, headRotation, headTracked;
    private bool xr, maskOn, requireRelease, deskTorch, preferFloor = true;
    private float arcStarted;
    private float flareStarted = float.NegativeInfinity;
    private bool flareUsedThisPress;
    private Vector3 flareOrigin;
    private int count, previousSegment = -1;
    private int lastDisplayedCount = -1;
    private bool lastDisplayedMask;

    private void Start()
    {
        colorShader = Resources.Load<Shader>("TallerColor");
        var manager = XRGeneralSettings.Instance?.Manager;
        xr = manager != null && manager.activeLoader != null;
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
            headPosition = Action("Head position", "<XRHMD>/centerEyePosition");
            headRotation = Action("Head rotation", "<XRHMD>/centerEyeRotation");
            headTracked = Action("Head tracked", "<XRHMD>/isTracked");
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
        RefreshFeedback();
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
        Cube("Mando", Vector3.zero, new Vector3(.043f, .043f, .10f), new Color(.23f, .37f, .42f), visual.transform);
        Cube("Indicador", new Vector3(0, .023f, .028f), new Vector3(.024f, .005f, .027f), Mint, visual.transform);
        string path = "<XRController>{" + usage + "}/";
        return new Hand
        {
            Object = visual,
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
        if (headTracked.ReadValue<float>() > 0.5f)
            view.transform.SetLocalPositionAndRotation(headPosition.ReadValue<Vector3>(), headRotation.ReadValue<Quaternion>());
    }

    private void BuildWorkshop()
    {
        Color navy = new(.12f, .18f, .22f);
        Color frame = new(.20f, .26f, .28f);
        Color steel = new(.51f, .59f, .62f);
        Color charcoal = new(.11f, .13f, .14f);
        Cube("Piso", new Vector3(0, -.065f, .75f), new Vector3(11, .12f, 11), navy);
        Cube("Pared", new Vector3(0, 1.6f, 2.45f), new Vector3(8, 3.2f, .12f), new Color(.16f, .24f, .28f));
        Cube("Zócalo", new Vector3(0, .18f, 2.37f), new Vector3(8, .36f, .06f), frame);
        Cube("Mesa", new Vector3(0, .93f, .76f), new Vector3(1.48f, .10f, .78f), frame);
        foreach (float x in new[] { -.64f, .64f })
        {
            foreach (float z in new[] { .44f, 1.08f })
                Cube("Pata", new Vector3(x, .44f, z), new Vector3(.09f, .88f, .09f), charcoal);
            Cube("Refuerzo", new Vector3(x, .29f, .76f), new Vector3(.055f, .07f, .64f), frame);
        }
        for (int i = 0; i < 12; i++)
            Cube("Borde de seguridad", new Vector3(-.66f + i * .12f, .943f, .366f),
                new Vector3(.077f, .033f, .007f), i % 2 == 0 ? Amber : charcoal);

        Cube("Placa de acero", new Vector3(0, .994f, SeamZ), new Vector3(.56f, .024f, .29f), steel);
        Cube("Ranura de práctica", new Vector3(0, PlateHeight + .001f, SeamZ),
            new Vector3(SeamLength, .002f, .008f), charcoal);
        for (int i = 0; i < SegmentCount; i++)
        {
            float x = ((i + .5f) / SegmentCount - .5f) * SeamLength;
            seam[i] = Cube("Cordón", new Vector3(x, PlateHeight + .003f, SeamZ),
                new Vector3(.013f, .005f, .005f), new Color(.32f, .68f, .65f)).GetComponent<Renderer>();
        }

        mask = new GameObject("Máscara").transform;
        Cube("Carcasa", Vector3.zero, new Vector3(.158f, .174f, .085f), Amber, mask);
        Cube("Ventana", new Vector3(0, .035f, -.047f), new Vector3(.12f, .046f, .012f), charcoal, mask);
        Cube("Mentonera", new Vector3(0, -.075f, -.02f), new Vector3(.132f, .049f, .09f), frame, mask);
        mask.position = MaskRest;
        mask.rotation = Quaternion.Euler(16, -12, 0);

        torch = new GameObject("Antorcha").transform;
        Cube("Empuñadura", new Vector3(0, 0, .025f), new Vector3(.043f, .039f, .135f), Amber, torch);
        Cube("Cuello", new Vector3(0, -.018f, .105f), new Vector3(.025f, .026f, .044f), charcoal, torch);
        tip = Cube("Boquilla", new Vector3(0, -.050f, .128f), new Vector3(.019f, .057f, .020f), steel, torch).transform;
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

        Cube("Panel", new Vector3(0, 1.38f, 1.19f), new Vector3(1.32f, .40f, .035f), charcoal);
        Cube("Borde del panel", new Vector3(0, 1.565f, 1.168f), new Vector3(1.25f, .008f, .008f), Mint);
        Label("PRÁCTICA DE SOLDADURA", new Vector3(0, 1.52f, 1.166f), .040f, Mint);
        status = Label("", new Vector3(0, 1.435f, 1.166f), .032f, Color.white);
        progress = Label("", new Vector3(0, 1.352f, 1.166f), .025f, Mint);
        Label(xr ? "Grip para tomar  ·  Gatillo para soldar  ·  B/Y reinicia" :
            "M máscara  ·  T antorcha  ·  Clic sobre la ranura  ·  R reinicia",
            new Vector3(0, 1.25f, 1.166f), .026f, new Color(.76f, .85f, .86f));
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
        if (xr)
        {
            UpdateHead();
            ReadHand(left);
            ReadHand(right);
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
        }

        bool trigger = xr ? torchHand != null && torchHand.Trigger.ReadValue<float>() > .6f :
            deskTorch && Mouse.current?.leftButton.isPressed == true;
        if (!trigger)
        {
            requireRelease = false;
            flareUsedThisPress = false;
        }

        Vector3 contact = ContactPoint();
        int segment = SegmentAt(contact);
        bool ready = segment >= 0 && count < SegmentCount;
        bool arcActive = trigger && ready && !requireRelease;
        bool welding = arcActive && maskOn;
        if (welding)
            MarkWeld(segment);
        else
            previousSegment = -1;

        float now = Time.unscaledTime;
        if (maskOn)
            flareStarted = float.NegativeInfinity;
        else if (arcActive && !flareUsedThisPress && now - flareStarted >= 1.75f)
        {
            flareStarted = now;
            flareOrigin = ArcOrigin(contact);
            flareUsedThisPress = true;
        }

        AnimateArc(arcActive, contact, now);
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

        if (arcActive && !maskOn)
            status.text = "Arco sin protección. Ponte la máscara.";
        else if (requireRelease)
            status.text = "Suelta el gatillo para volver a empezar.";
        else if (count == SegmentCount)
            status.text = "Cordón completo. Práctica terminada.";
        else if (!maskOn)
            status.text = xr ? "Toma la máscara y acércala a tu cara." : "Pulsa M para ponerte la máscara.";
        else if (torchHand == null && !deskTorch)
            status.text = xr ? "Toma la antorcha con el grip." : "Pulsa T para tomar la antorcha.";
        else if (welding)
            status.text = "Soldando. Recorre toda la ranura.";
        else
            status.text = ready ? "Mantén el gatillo y recorre la ranura." : "Acerca la boquilla a la ranura.";
        status.color = (arcActive && !maskOn) || requireRelease ? Amber : Color.white;
        RefreshFeedback();
    }

    private void ReadHand(Hand hand)
    {
        if (!hand.UpdatePose())
        {
            if (maskHand == hand)
                ReturnMask();
            if (torchHand == hand)
                PlaceTorchOnTable();
            hand.GripWasDown = false;
            return;
        }

        bool reset = hand.Reset.ReadValue<float>() > .5f;
        if (reset && !hand.ResetWasDown)
            ResetPractice();
        hand.ResetWasDown = reset;
        bool grip = hand.Grip.ReadValue<float>() > .55f;
        Transform controller = hand.Object.transform;
        if (grip && !hand.GripWasDown)
        {
            if (!maskOn && maskHand == null && torchHand != hand &&
                Vector3.Distance(controller.position, mask.position) < .19f)
                maskHand = hand;
            else if (torchHand == null && maskHand != hand &&
                Vector3.Distance(controller.position, torch.position) < .19f)
                torchHand = hand;
            else if (maskOn && torchHand != hand &&
                Vector3.Distance(controller.position, view.transform.position + view.transform.forward * .15f) < .20f)
                EquipMask(false);
        }

        if (maskHand == hand)
        {
            if (!grip)
                ReturnMask();
            else if (Vector3.Distance(controller.position, view.transform.position + view.transform.forward * .13f) < .18f)
                EquipMask(true);
            else
                mask.SetPositionAndRotation(controller.position, controller.rotation);
        }
        if (torchHand == hand)
        {
            if (grip)
                torch.SetPositionAndRotation(controller.position, controller.rotation);
            else
                PlaceTorchOnTable();
        }
        hand.GripWasDown = grip;
    }

    private void EquipMask(bool equipped)
    {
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
        maskHand = null;
        mask.gameObject.SetActive(true);
        mask.SetPositionAndRotation(MaskRest, Quaternion.Euler(16, -12, 0));
    }

    private void PlaceTorchOnTable()
    {
        torchHand = null;
        torch.SetPositionAndRotation(TorchRest, Quaternion.Euler(-10, 30, 0));
    }

    private Vector3 ContactPoint()
    {
        if (xr && torchHand != null)
            return tip.TransformPoint(Vector3.down * .027f);

        if (!xr && deskTorch && Mouse.current != null)
        {
            Ray ray = view.ScreenPointToRay(Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, Vector3.up * PlateHeight);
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

    private static int SegmentAt(Vector3 point)
    {
        if (Mathf.Abs(point.x) > SeamLength * .5f + .012f ||
            Mathf.Abs(point.z - SeamZ) > .029f || Mathf.Abs(point.y - PlateHeight) > .047f)
            return -1;
        return Mathf.Clamp(Mathf.FloorToInt((point.x / SeamLength + .5f) * SegmentCount), 0, SegmentCount - 1);
    }

    private void MarkWeld(int segment)
    {
        int start = previousSegment >= 0 && Mathf.Abs(previousSegment - segment) <= 3
            ? Mathf.Min(previousSegment, segment) : segment;
        int end = Mathf.Max(start, segment);
        if (previousSegment > segment && previousSegment - segment <= 3)
            end = previousSegment;
        for (int i = start; i <= end; i++)
        {
            if (welded[i])
                continue;
            welded[i] = true;
            seam[i].sharedMaterial = Paint(new Color(.94f, .60f, .28f));
            seam[i].transform.localScale = new Vector3(.014f, .008f, .010f);
            count++;
        }
        previousSegment = segment;
    }

    private void AnimateArc(bool active, Vector3 contact, float now)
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
        Vector3 origin = ArcOrigin(contact);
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

    private static Vector3 ArcOrigin(Vector3 contact)
    {
        return new Vector3(contact.x, PlateHeight + .011f, SeamZ);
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
        if (lastDisplayedCount == count && lastDisplayedMask == maskOn)
            return;
        lastDisplayedCount = count;
        lastDisplayedMask = maskOn;
        progress.text = (maskOn ? "Máscara puesta" : "Máscara fuera") + "   /   Cordón " + Mathf.RoundToInt(count * 100f / SegmentCount) + "%";
    }

    private void ResetPractice()
    {
        count = 0;
        previousSegment = -1;
        requireRelease = true;
        for (int i = 0; i < SegmentCount; i++)
        {
            welded[i] = false;
            seam[i].sharedMaterial = Paint(new Color(.32f, .68f, .65f));
            seam[i].transform.localScale = new Vector3(.013f, .005f, .005f);
        }
    }

    private GameObject Cube(string name, Vector3 position, Vector3 scale, Color color, Transform parent = null)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent == null ? transform : parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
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
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.fontSize = 64;
        label.characterSize = size * .15f;
        label.color = color;
        return label;
    }

    private void OnDestroy()
    {
        Application.onBeforeRender -= UpdateHead;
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
