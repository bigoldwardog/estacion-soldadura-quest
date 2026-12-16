using UnityEngine;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

public sealed partial class WeldingPractice
{
    private Transform menuRoot;
    private bool scanMode, pendingCapture;
    private float nextSurvey;
    private TextMesh controls;
    private readonly List<Renderer> backstage = new();
    private readonly Dictionary<Transform,GameObject> roomTags = new();

    private void ShowWorkshop(bool show)
    {
        if (show)
        {
            foreach (var item in backstage) if (item) item.enabled = true;
            backstage.Clear();
        }
        else if (backstage.Count == 0)
        {
            foreach (var item in GetComponentsInChildren<Renderer>())
                if (item.enabled) { backstage.Add(item); item.enabled = false; }
        }
    }

    private TextMesh Caption(Transform parent,string title,float y,float size,Color ink)
    {
        var t = new GameObject(title).AddComponent<TextMesh>();
        t.transform.SetParent(parent,false);
        t.transform.localPosition = new Vector3(0,y,-.01f);
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.font = prompt.font;
        t.fontSize = 80;
        t.characterSize = size*.125f;
        t.color = ink;
        var renderer = t.GetComponent<Renderer>();
        renderer.sharedMaterial = worldTextInk ? worldTextInk : t.font.material;
        if (parent == menuRoot)
        {
            t.font.RequestCharactersInTexture(title,80);
            renderer.sharedMaterial = titleInk;
            var bounds = renderer.localBounds;
            if (bounds.size.x > .001f && bounds.size.y > .001f)
            {
                float factor = Mathf.Min(.86f/bounds.size.x,size*1.18f/bounds.size.y);
                t.transform.localScale = Vector3.one*factor;
                t.transform.localPosition -= bounds.center*factor;
            }
        }
        return t;
    }

    private Material titleInk;
    private void MenuPanel(float y,float w,float h,Color tint,int order)
    {
        var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(panel.GetComponent<Collider>());
        panel.transform.SetParent(menuRoot,false);
        panel.transform.localPosition = new Vector3(0,y,0);
        panel.transform.localScale = new Vector3(w,h,1);
        panel.GetComponent<Renderer>().sharedMaterial = new Material(hintInk) { color=tint,renderQueue=order };
    }

    private void OpenMenu()
    {
        if (!xr) return;
        passthrough.enabled = false;
        view.backgroundColor = new Color(.012f,.026f,.048f,1);
        ShowWorkshop(false);
        veil.color = Color.clear;
        promptCard.SetActive(false);
        prompt.gameObject.SetActive(false);
        menuRoot = new GameObject("Inicio").transform;
        menuRoot.SetParent(view.transform,false);
        menuRoot.localPosition = new Vector3(0,0,1.15f);
        titleInk = new Material(Resources.Load<Shader>("MenuText")) { renderQueue=4030 };
        MenuPanel(0,1.06f,.62f,new Color(.024f,.053f,.087f,1),4010);
        Caption(menuRoot,"TALLER   /   SOLDADURA",.218f,.046f,Color.white);
        Caption(menuRoot,"Elige un modo con los mandos",.14f,.029f,Mint);
        for (int i=0;i<2;i++)
        {
            float y = .016f-.17f*i;
            MenuPanel(y,.93f,.143f,new Color(.052f,.137f,.18f,1),4020);
            Caption(menuRoot,i==0?"A     MODO CLÁSICO":"X     MODO LIBRE",y+.025f,.038f,i==0?Mint:Amber);
            Caption(menuRoot,i==0?"Mesa virtual con pistola y placas":"Escanear la habitación y usar una mesa real",y-.027f,.027f,Color.white);
        }
        titleInk.mainTexture = prompt.font.material.mainTexture;
        Debug.Log("[Mesa] Menú listo. A Clásico / X Modo libre");
    }

    private bool ChoosingMode()
    {
        if (!menuRoot) return false;
        if (titleInk.mainTexture != prompt.font.material.mainTexture) titleInk.mainTexture = prompt.font.material.mainTexture;
        if (!headReady) return true;
        bool normal = Pressed(place,UnityEngine.XR.XRNode.RightHand,UnityEngine.XR.CommonUsages.primaryButton,ref lastA);
        bool scanNow = Pressed(scan,UnityEngine.XR.XRNode.LeftHand,UnityEngine.XR.CommonUsages.primaryButton,ref lastX);
        if (!normal && !scanNow) return true;
        Destroy(menuRoot.gameObject);
        menuRoot = null;
        scanMode = scanNow;
        triedRestore = false;
        notice.PlayOneShot(bell);
        ShowWorkshop(true);
        SetMixed(scanMode);
        Debug.Log("[Mesa] Modo "+(scanMode?"Libre":"Clásico"));
        if (!scanMode)
        {
            controls.text = "A   Centrar     B + Y   Repetir";
            Hint("Clásico   ·   A para centrar la mesa virtual");
            return true;
        }
        ShowWorkshop(false);
        UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand)
            .SendHapticImpulse(0,.75f,.18f);
        controls.text = "Clic izq.   Cambiar placa     Clic der.   Traer pistola";
        pendingCapture = true;
        startup = Time.unscaledTime;
        Hint("Buscando sala guardada   ·   X escanea / A mide una mesa",8);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(RoomPermission))
            UnityEngine.Android.Permission.RequestUserPermission(RoomPermission);
#endif
        return true;
    }

    private void Survey()
    {
        if (pendingCapture && Time.unscaledTime-startup>10 && (!seenPermission || session.subsystem==null || !session.subsystem.running))
        {
            pendingCapture = false;
            Hint("Sin acceso a la sala   ·   A para ajuste manual",120);
            return;
        }
        if (restoringAnchor && Time.unscaledTime < restoreDeadline) return;
        if (restoringAnchor) { generation++; restoringAnchor = false; }
        if (pendingCapture && seenPermission && session.subsystem != null && session.subsystem.running)
        {
            pendingCapture = false;
            LoadMrukRoom();
            SearchSavedRoom();
        }
        if (!seenPermission || capturing || Time.unscaledTime < nextSurvey) return;
        nextSurvey = Time.unscaledTime + .6f;
        foreach (var entry in roomTags) if (entry.Value) entry.Value.SetActive(false);
        foreach (var border in borders.Values) if (border) border.enabled=false;
        int floors=0,walls=0,doors=0,windows=0;
        foreach (var p in planes.trackables)
        {
            if (p.trackingState == TrackingState.None || p.subsumedBy) continue;
            var flags = p.classifications;
            if ((flags & PlaneClassifications.Floor)!=0) { floors++; Border(p,Mint); }
            if ((flags & (PlaneClassifications.WallFace | PlaneClassifications.InnerWallFace | PlaneClassifications.InvisibleWallFace))!=0)
            { walls++; Border(p,new Color(.2f,.65f,.85f)); }
            if ((flags & PlaneClassifications.DoorFrame)!=0) { doors++; Border(p,Amber); }
            if ((flags & PlaneClassifications.WindowFrame)!=0) { windows++; Border(p,Amber); }
            if ((flags & PlaneClassifications.DoorFrame)!=0) Tag(p.transform,p.center,"Puerta");
            else if ((flags & PlaneClassifications.WindowFrame)!=0) Tag(p.transform,p.center,"Ventana");
            else if ((flags & PlaneClassifications.Table)!=0 && p.normal.y>.98f && p!=selected)
                Tag(p.transform,p.center,"Mesa",p.size,p.transform.rotation);
        }
        int summary = System.HashCode.Combine(floors,walls,doors,windows);
        if (summary!=roomSummary)
        {
            roomSummary=summary;
            Debug.Log($"[Mesa] suelos={floors} paredes={walls} puertas={doors} ventanas={windows}");
        }
        foreach (var box in boxes.trackables)
        {
            if (box.trackingState == TrackingState.None || (box.classifications & BoundingBoxClassifications.Table)==0) continue;
            var top = box.transform.position + Vector3.up*box.size.y*.5f;
            Tag(box.transform,top,"Mesa",new Vector2(box.size.x,box.size.z),box.transform.rotation);
        }
    }

    private int roomSummary;
    private readonly Dictionary<Transform,LineRenderer> borders = new();
    private void Border(UnityEngine.XR.ARFoundation.ARPlane plane,Color color)
    {
        var path = plane.boundary;
        if (!path.IsCreated || path.Length<3) return;
        if (!borders.TryGetValue(plane.transform,out var line) || !line)
        {
            line = new GameObject("Límite de sala").AddComponent<LineRenderer>();
            line.transform.SetParent(plane.transform,false);
            borders[plane.transform] = line;
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = .012f;
            line.sharedMaterial = Paint(color);
        }
        line.enabled = true;
        line.positionCount = path.Length;
        for (int i=0;i<path.Length;i++) line.SetPosition(i,new Vector3(path[i].x,.012f,path[i].y));
    }

    private void Tag(Transform owner,Vector3 point,string title,Vector2 size=default,Quaternion rotation=default)
    {
        bool desk = size.sqrMagnitude>0;
        if (desk && PhysicalTable && Vector3.Distance(point,WorldCenter)<.12f) return;
        if (!roomTags.TryGetValue(owner,out var tag) || !tag)
        {
            tag = new GameObject(title);
            tag.transform.SetParent(owner,false);
            roomTags[owner] = tag;
            var face = new GameObject("Rótulo").transform;
            face.SetParent(tag.transform,false);
            face.localPosition = Vector3.up*(desk ? .13f : 0);
            Caption(face,title,0,.05f,desk?Mint:Amber);
            Cube("Etiqueta",Vector3.zero,new Vector3(.32f,.095f,.002f),new Color(.03f,.08f,.10f),face);
            if (desk) tag.AddComponent<BoxCollider>();
            Debug.Log("[Mesa] "+title+" "+point);
        }
        tag.SetActive(true);
        tag.transform.position = point;
        Vector3 gaze = point-view.transform.position;
        if (gaze.sqrMagnitude>.001f) tag.transform.rotation = Quaternion.LookRotation(gaze);
        if (desk)
        {
            tag.transform.rotation = rotation;
            foreach (Transform item in tag.transform)
                if (gaze.sqrMagnitude>.001f) item.rotation = Quaternion.LookRotation(gaze);
            var surface = tag.GetComponent<BoxCollider>();
            surface.center = Vector3.down*.02f;
            surface.size = new Vector3(size.x,.04f,size.y);
        }
    }
}
