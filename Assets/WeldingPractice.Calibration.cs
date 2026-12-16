using UnityEngine;

public sealed partial class WeldingPractice
{
    private TextMesh prompt;
    private GameObject promptCard, marker;
    private readonly Transform[] outline = new Transform[4];
    private Material hintInk, hintFont;
    private float hidePrompt, hideOutline, retryAt, retryUntil, captureTimeout;
    private int step;
    private readonly System.Collections.Generic.List<Renderer> hidden = new();
    private Vector3 previewForward;
    private Vector2 previewSize;
    private bool measured;
    private Vector2 measuredSize;

    private void BuildCalibration()
    {
        promptCard = Cube("Guía de mesa", new Vector3(0,.143f,.68f),
            new Vector3(.59f,.103f,.002f),Color.black,view.transform);
        hintInk = new Material(Resources.Load<Shader>("TallerVisor")) { color = new Color(.018f,.042f,.07f,.97f), renderQueue=4010 };
        promptCard.GetComponent<Renderer>().sharedMaterial = hintInk;
        prompt = new GameObject("Acción de mesa").AddComponent<TextMesh>();
        prompt.transform.SetParent(view.transform,false);
        prompt.transform.localPosition = new Vector3(0,.143f,.676f);
        prompt.anchor = TextAnchor.MiddleCenter;
        prompt.alignment = TextAlignment.Center;
        prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        prompt.fontSize = 72;
        prompt.characterSize = .0025f;
        prompt.color = Color.white;
        hintFont = new Material(Resources.Load<Shader>("MenuText")) { mainTexture=prompt.font.material.mainTexture, renderQueue=4030 };
        prompt.GetComponent<MeshRenderer>().sharedMaterial = hintFont;
        marker = Cube("Punta de medición",new Vector3(0,-.065f,.075f),Vector3.one*.027f,Mint,right.Object.transform);
        marker.SetActive(false);
        for (int i=0;i<4;i++)
        {
            outline[i] = Cube("Límite de mesa",Vector3.zero,Vector3.one,Mint).transform;
            outline[i].gameObject.SetActive(false);
        }
        Hint("X   Escanear sala     /     A   Medir mesa",5);
    }

    private void Hint(string message, float seconds=4)
    {
        if (!prompt) return;
        promptCard.SetActive(true);
        prompt.gameObject.SetActive(true);
        prompt.text = message;
        prompt.transform.localScale = Vector3.one;
        var bounds = prompt.GetComponent<Renderer>().localBounds;
        float scale = Mathf.Min(.55f/Mathf.Max(.001f,bounds.size.x),.08f/Mathf.Max(.001f,bounds.size.y),1.4f);
        prompt.transform.localScale = Vector3.one*scale;
        hidePrompt = Time.unscaledTime + seconds;
        Debug.Log("[Mesa] " + message.Replace("\n"," / "));
    }

    private void Edge(int i, Vector3 p, Vector3 q)
    {
        var edge = outline[i];
        edge.gameObject.SetActive(true);
        edge.localPosition = (p+q)*.5f + Vector3.up*.006f;
        edge.localRotation = Quaternion.LookRotation(q-p);
        edge.localScale = new Vector3(.009f,.005f,Vector3.Distance(p,q));
    }

    private void ShowOutline(float width,float depthMeters)
    {
        Vector3 x = Vector3.right*width*.5f, z = Vector3.forward*depthMeters*.5f;
        Edge(0, TableCenter-x-z,TableCenter+x-z);
        Edge(1, TableCenter+x-z,TableCenter+x+z);
        Edge(2, TableCenter+x+z,TableCenter-x+z);
        Edge(3, TableCenter-x+z,TableCenter-x-z);
        hideOutline = Time.unscaledTime + 8;
    }

    private void EndMeasurement()
    {
        foreach (var item in hidden) if (item) item.enabled = true;
        hidden.Clear();
        step = 0;
        marker.SetActive(false);
        hideOutline = 0;
    }

    private void StartMeasurement(int count)
    {
        ShowWorkshop(true);
        EndMeasurement();
        generation++;
        restoringAnchor = false;
        ReleaseAnchor(currentAnchor);
        currentAnchor = null;
        triedRestore = true;
        foreach (var item in GetComponentsInChildren<Renderer>())
        {
            if (!item.enabled) continue;
            hidden.Add(item);
            item.enabled = false;
        }
        foreach (var shade in shadows) shade.gameObject.SetActive(false);
        step = 1;
        marker.SetActive(true);
        veil.color = Color.clear;
        previewForward = Vector3.Cross(view.transform.right,Vector3.up);
        previewSize = new Vector2(1,.6f);
        Hint("Sin mesa registrada. Ajuste manual",float.PositiveInfinity);
    }

    public static Pose EdgePose(Vector3 edge,Vector3 direction,Vector2 size)
    {
        var axis = Vector3.ProjectOnPlane(direction,Vector3.up).normalized;
        if (axis.sqrMagnitude < .01f) axis = Vector3.forward;
        return new Pose(edge+axis*size.y*.5f,Quaternion.LookRotation(axis));
    }

    private void CreateMeasuredSurface(Vector2 size,bool detected=false)
    {
        ShowWorkshop(true);
        ClearSurface();
        measured = true;
        measuredSize = size;
        var go = new GameObject("Tablero medido con Touch");
        go.transform.SetParent(transform,false);
        go.transform.localPosition = TableCenter;
        scannedTop = AddTableCollider(go,null,default,Vector2.zero,size);
        virtualTop.enabled = false;
        if (detected) BuildMrukTableSurface();
        DrawWorktop();
        PrepareTable();
        ShowOutline(size.x,size.y);
        roomInfo.text = $"{(detected ? "Mesa 3D" : "Mesa manual")}   {size.x*100:F0} x {size.y*100:F0} cm";
        Hint(roomInfo.text + "\nColisión activa. Suelta una placa encima.");
    }

    private void Preview(bool accept)
    {
        if (!marker.activeInHierarchy) { prompt.text = "Pon el mando derecho a la vista"; return; }
        if (UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand)
            .TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis,out var stick))
        {
            float delta = Mathf.Min(.05f,Time.unscaledDeltaTime)*.55f;
            if (Mathf.Abs(stick.x)>.3f) previewSize.x = Mathf.Clamp(previewSize.x+stick.x*delta,.9f,2.4f);
            if (Mathf.Abs(stick.y)>.3f) previewSize.y = Mathf.Clamp(previewSize.y+stick.y*delta,.55f,1.4f);
        }
        var pose = EdgePose(marker.transform.position,previewForward,previewSize);
        var c = transform.InverseTransformPoint(pose.position);
        var x = transform.InverseTransformVector(pose.rotation*Vector3.right*previewSize.x*.5f);
        var z = transform.InverseTransformVector(pose.rotation*Vector3.forward*previewSize.y*.5f);
        Edge(0,c-x-z,c+x-z);
        Edge(1,c+x-z,c+x+z);
        Edge(2,c+x+z,c-x+z);
        Edge(3,c-x+z,c-x-z);
        hideOutline = float.PositiveInfinity;
        string label = $"{(seenPermission ? "Manual" : "Sin permiso")} · Palanca izq.   {previewSize.x*100:F0} × {previewSize.y*100:F0} cm\nA en centro del borde cercano · B cancela";
        if (prompt.text != label) { prompt.transform.localScale = Vector3.one; prompt.text = label; }
        if (!accept) return;
        EndMeasurement();
        centered = true;
        confirmUntil = 0;
        Align(pose.position,pose.rotation);
        CreateMeasuredSurface(previewSize);
        notice.PlayOneShot(bell);
        if (anchors.subsystem != null && anchors.subsystem.running) Save(generation);
    }

    private void TickGuide()
    {
        if (hintFont.mainTexture != prompt.font.material.mainTexture)
            hintFont.mainTexture = prompt.font.material.mainTexture;
        if (Time.unscaledTime > hidePrompt)
        {
            promptCard.SetActive(false);
            prompt.gameObject.SetActive(false);
        }
        if (Time.unscaledTime > hideOutline)
            foreach (var line in outline) line.gameObject.SetActive(false);
        if (capturing && Time.unscaledTime > captureTimeout)
        {
            capturing=false;
            SearchSavedRoom();
        }
    }
}
