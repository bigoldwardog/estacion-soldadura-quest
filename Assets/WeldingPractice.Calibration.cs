using UnityEngine;

public sealed partial class WeldingPractice
{
    private TextMesh prompt;
    private GameObject promptCard, marker;
    private readonly GameObject[] marks = new GameObject[2];
    private readonly Transform[] outline = new Transform[4];
    private Material hintInk, hintFont;
    private float hidePrompt, hideOutline, retryAt, retryUntil, captureTimeout;
    private int step;
    private readonly System.Collections.Generic.List<Renderer> hidden = new();
    private Vector3 corner, end;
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
        hintFont = new Material(prompt.font.material) { renderQueue=4020 };
        prompt.GetComponent<MeshRenderer>().sharedMaterial = hintFont;
        marker = Cube("Punta de medición",new Vector3(0,-.065f,.075f),Vector3.one*.027f,Mint,right.Object.transform);
        marker.SetActive(false);
        for (int i=0;i<2;i++)
        {
            marks[i] = Cube("Esquina",Vector3.zero,Vector3.one*.035f,Amber);
            marks[i].transform.SetParent(null,true);
            marks[i].SetActive(false);
        }
        for (int i=0;i<4;i++)
        {
            outline[i] = Cube("Límite de mesa",Vector3.zero,Vector3.one,Mint).transform;
            outline[i].gameObject.SetActive(false);
        }
        Hint("X   Buscar mesa     /     Mantén X para escanear",5);
    }

    private void Hint(string message, float seconds=4)
    {
        if (!prompt) return;
        promptCard.SetActive(true);
        prompt.gameObject.SetActive(true);
        prompt.text = message;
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
        foreach (var m in marks) m.SetActive(false);
        hideOutline = 0;
    }

    private void StartMeasurement(int count)
    {
        EndMeasurement();
        generation++;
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
        Hint($"Sin mesa entre {count} planos. Usa el punto verde\n1/3   A en esquina cercana izquierda   ·   X cancela",120);
    }

    public static bool Rectangle(Vector3 p,Vector3 q,Vector3 r,out Pose pose,out Vector2 size)
    {
        var span = Vector3.ProjectOnPlane(q-p,Vector3.up);
        var axis = Vector3.Cross(span.normalized,Vector3.up);
        float length = Vector3.Dot(r-p,axis);
        size = new Vector2(span.magnitude,length);
        pose = Pose.identity;
        if (size.x < .56f || size.y < .31f || size.x > 5 || size.y > 3 ||
            Mathf.Abs(p.y-q.y)>.12f || Mathf.Abs(p.y-r.y)>.12f) return false;
        var center = p+(span+axis*length)*.5f;
        center.y = (p.y+q.y+r.y)/3;
        pose = new Pose(center,Quaternion.LookRotation(axis));
        return true;
    }

    private void CreateMeasuredSurface(Vector2 size)
    {
        ClearSurface();
        measured = true;
        measuredSize = size;
        var go = new GameObject("Tablero medido con Touch");
        go.transform.SetParent(transform,false);
        go.transform.localPosition = TableCenter;
        scannedTop = AddTableCollider(go,null,default,Vector2.zero,size);
        virtualTop.enabled = false;
        PrepareTable();
        ShowOutline(size.x,size.y);
        roomInfo.text = $"Mesa manual   {size.x*100:F0} x {size.y*100:F0} cm";
        Hint(roomInfo.text + "\nColisión activa. Suelta una placa encima.");
    }

    private void MarkPoint()
    {
        if (!marker.activeInHierarchy) { Hint("Pon el mando derecho a la vista y pulsa A",120); return; }
        var p = marker.transform.position;
        notice.PlayOneShot(bell);
        if (step == 1)
        {
            corner = p;
            marks[0].transform.position = p;
            marks[0].SetActive(true);
            step++;
            Hint("2/3   Misma altura, borde cercano\nA en la esquina derecha   ·   X cancela",120);
        }
        else if (step == 2)
        {
            if (Vector3.ProjectOnPlane(p-corner,Vector3.up).magnitude < .56f || Mathf.Abs(p.y-corner.y)>.12f)
            { Hint("2/3   Marca al menos 56 cm a la derecha\nMantén la altura   ·   X cancela",120); return; }
            end = p;
            marks[1].transform.position = p;
            marks[1].SetActive(true);
            Edge(0,transform.InverseTransformPoint(corner),transform.InverseTransformPoint(end));
            hideOutline = float.PositiveInfinity;
            step++;
            Hint("3/3   A en el borde del fondo\nMisma altura   ·   X cancela",120);
        }
        else if (Rectangle(corner,end,p,out var pose,out var size))
        {
            EndMeasurement();
            Align(pose.position,pose.rotation);
            CreateMeasuredSurface(size);
            if (anchors.subsystem != null && anchors.subsystem.running) Save(generation);
        }
        else Hint("3/3   Marca el fondo a más de 31 cm\nMisma altura   ·   X cancela",120);
    }

    private void TickGuide()
    {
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
            Hint("Quest no abrió el escaneo\nPulsa X para buscar o marcar la mesa",8);
        }
    }
}
