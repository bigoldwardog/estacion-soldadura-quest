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
        t.GetComponent<Renderer>().sharedMaterial = t.font.material;
        return t;
    }

    private void OpenMenu()
    {
        if (!xr) return;
        ShowWorkshop(false);
        veil.color = Color.clear;
        promptCard.SetActive(false);
        prompt.gameObject.SetActive(false);
        menuRoot = new GameObject("Inicio").transform;
        menuRoot.SetParent(view.transform,false);
        menuRoot.localPosition = new Vector3(0,0,1.15f);
        Cube("Inicio",Vector3.zero,new Vector3(1.06f,.62f,.003f),new Color(.024f,.053f,.087f),menuRoot);
        Caption(menuRoot,"TALLER   /   SOLDADURA",.218f,.046f,Color.white);
        Caption(menuRoot,"Elige un modo con los mandos",.14f,.029f,Mint);
        for (int i=0;i<2;i++)
        {
            float y = .016f-.17f*i;
            Cube("Modo",new Vector3(0,y,-.005f),new Vector3(.93f,.143f,.004f),new Color(.052f,.137f,.18f),menuRoot);
            Cube("Acento",new Vector3(-.46f,y,-.008f),new Vector3(.009f,.143f,.002f),i==0?Mint:Amber,menuRoot);
            Caption(menuRoot,i==0?"A     NORMAL":"X     ESCANEO",y+.025f,.038f,i==0?Mint:Amber);
            Caption(menuRoot,i==0?"Mesa virtual   /   Practicar con placas":"Usar mesas reales y localizar puertas y ventanas",y-.027f,.027f,Color.white);
        }
    }

    private bool ChoosingMode()
    {
        if (!menuRoot) return false;
        if (!headReady) return true;
        bool normal = Pressed(place,UnityEngine.XR.XRNode.RightHand,UnityEngine.XR.CommonUsages.primaryButton,ref lastA);
        bool scanNow = Pressed(scan,UnityEngine.XR.XRNode.LeftHand,UnityEngine.XR.CommonUsages.primaryButton,ref lastX);
        if (!normal && !scanNow) return true;
        Destroy(menuRoot.gameObject);
        menuRoot = null;
        scanMode = scanNow;
        triedRestore = scanMode;
        notice.PlayOneShot(bell);
        ShowWorkshop(true);
        SetMixed(scanMode);
        Debug.Log("[Mesa] Modo "+(scanMode?"Escaneo":"Normal"));
        if (!scanMode)
        {
            controls.text = "A   Centrar     B + Y   Repetir";
            Hint("Normal   ·   A para centrar la mesa virtual");
            return true;
        }
        ShowWorkshop(false);
        pendingCapture = true;
        startup = Time.unscaledTime;
        Hint("Escaneo   ·   Permite el acceso espacial",8);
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
            StartMeasurement(0);
            return;
        }
        if (pendingCapture && seenPermission && session.subsystem != null && session.subsystem.running)
        {
            pendingCapture = false;
            RequestCapture();
        }
        if (!seenPermission || capturing || Time.unscaledTime < nextSurvey) return;
        nextSurvey = Time.unscaledTime + .6f;
        foreach (var entry in roomTags) if (entry.Value) entry.Value.SetActive(false);
        foreach (var p in planes.trackables)
        {
            if (p.trackingState == TrackingState.None || p.subsumedBy) continue;
            var flags = p.classifications;
            if ((flags & PlaneClassifications.DoorFrame)!=0) Tag(p.transform,p.center,"Puerta");
            else if ((flags & PlaneClassifications.WindowFrame)!=0) Tag(p.transform,p.center,"Ventana");
            else if ((flags & PlaneClassifications.Table)!=0 && p.normal.y>.98f && p!=selected)
                Tag(p.transform,p.center,"Mesa",p.size,p.transform.rotation);
        }
        foreach (var box in boxes.trackables)
        {
            if (box.trackingState == TrackingState.None || (box.classifications & BoundingBoxClassifications.Table)==0) continue;
            var top = box.transform.position + Vector3.up*box.size.y*.5f;
            Tag(box.transform,top,"Mesa",new Vector2(box.size.x,box.size.z),box.transform.rotation);
        }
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
