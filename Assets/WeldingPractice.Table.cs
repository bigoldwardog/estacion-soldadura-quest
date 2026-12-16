using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.OpenXR.Features.Meta;

public sealed partial class WeldingPractice
{
    private ARSession session;
    private ARPlane selected;
    private ARBoundingBoxManager boxes;
    private float resetTime, unlockTime;
    private bool resetDone;

    private void CheckPracticeReset()
    {
        if (!left.ResetDown || !right.ResetDown)
        {
            resetTime = 0;
            resetDone = false;
            return;
        }
        if (resetDone) return;
        if (resetTime == 0) Hint("B + Y   Mantén 1,5 s para repetir",1.5f);
        resetTime += Mathf.Min(.1f,Time.unscaledDeltaTime);
        if (resetTime < 1.5f) return;
        resetDone = true;
        ResetPractice();
        Hint(PhysicalTable ? "Práctica reiniciada. Mesa conservada" : "Práctica reiniciada");
    }

    private bool CheckTableLock(bool aPressed)
    {
        if (!lastA || !lastX)
        {
            unlockTime = 0;
            if (aPressed) Hint("Mesa fija. Mantén A + X 2 s para liberar");
            return aPressed;
        }
        scanHeld = false;
        retryUntil = 0;
        if (unlockTime == 0) Hint("A + X   Mantén 2 s para liberar la mesa",2);
        unlockTime += Mathf.Min(.1f,Time.unscaledDeltaTime);
        if (unlockTime >= 2)
        {
            unlockTime = 0;
            generation++;
            restoringAnchor = false;
            ReleaseAnchor(currentAnchor);
            currentAnchor = null;
            ClearSurface();
            ForgetSavedAnchor(Saved);
            roomInfo.text = "X   Buscar mesa";
            Hint("Mesa liberada. Pulsa X para buscar");
            notice.PlayOneShot(bell);
        }
        return true;
    }
    private Collider scannedTop;
    private BoxCollider virtualTop;
    private Mesh tableMesh;
    private float nextTableCheck;
    private bool scanHeld, capturing;
    private bool PhysicalTable => scanMode && (measured || selected != null) && scannedTop && scannedTop.enabled && mixed;
    private Rigidbody maskBody, torchBody;

    // A + X takes priority. A tap of X alone requests the system scan.
    private void TableButton(bool pressed)
    {
        if (pressed)
        {
            UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand)
                .SendHapticImpulse(0,.75f,.18f);
            notice.PlayOneShot(bell);
            scanHeld = true;
            Hint("X recibida   ·   Suelta para escanear");
        }
        if (!scanHeld || lastX) return;
        scanHeld = false;
        if (capturing) { Hint("Esperando respuesta de Quest…"); return; }
        if (!seenPermission) { Hint("Falta permiso espacial de Quest",8); return; }
        if (torchHand != null || maskHand != null || left.HeldPlate != null || right.HeldPlate != null)
        { Hint("Suelta los objetos y pulsa X"); return; }
        if (step>0) EndMeasurement();
        RequestCapture();
    }

    private float nextCapture;
    private void RequestCapture()
    {
        pendingCapture = false;
        retryUntil = 0;
        if (Time.unscaledTime < nextCapture)
        {
            SearchSavedRoom();
            Hint($"Buscando sala guardada…\nNuevo escaneo en {Mathf.CeilToInt(nextCapture-Time.unscaledTime)} s",5);
            return;
        }
        // Debounce the asynchronous system dialog independently of room queries.
        nextCapture = Time.unscaledTime + 30;
        captureTimeout = Time.unscaledTime + 6;
        capturing = session.subsystem is MetaOpenXRSessionSubsystem meta && meta.TryRequestSceneCapture();
        roomInfo.text = capturing ? "Marca mesas, puertas y ventanas en Quest" : "Configura la sala en Quest y pulsa X";
        Hint(roomInfo.text);
        Debug.Log($"[Mesa] Captura solicitada={capturing}");
        if (!capturing)
        {
            SearchSavedRoom();
            Hint("Quest rechazó el escaneo\nGuarda la sala en Configuración del espacio",7);
        }
    }

    private void SearchSavedRoom()
    {
        retryAt = Time.unscaledTime + .5f;
        retryUntil = retryAt + 5;
        Hint("Buscando mesas y límites de la sala…",6);
    }

    private void OnApplicationPause(bool paused)
    {
        CloseMeasurements();
        if (paused)
        {
            requireRelease = true;
            if (buzz) buzz.Stop();
            wasOn = false;
            activePlate = null;
            previousPlate = null;
            previousSegment = -1;
            performance.Clear();
            arcDuringWindow = false;
            return;
        }
        attemptedMeasurements = false;
        nextRoomLoad = 0;
        if (!scanMode || !planes || !seenPermission || step>0) return;
        if (!capturing && PhysicalTable && !measured) return;
        capturing = false;
        LoadMrukRoom();
        if (!measured) ClearSurface();
        planes.enabled = boxes.enabled = false;
        planes.enabled = boxes.enabled = seenPermission;
        retryAt = Time.unscaledTime + 1;
        retryUntil = retryAt + 5;
        roomInfo.text = "Buscando mesas en la sala";
        Hint(roomInfo.text,7);
    }

    private void ClearSurface()
    {
        if (selected) selected.boundaryChanged -= BoundaryChanged;
        selected = null;
        measured = false;
        hideOutline = 0;
        if (scannedTop) { scannedTop.enabled = false; Destroy(scannedTop.gameObject); }
        scannedTop = null;
        if (tableMesh) Destroy(tableMesh);
        tableMesh = null;
        if (virtualTop) virtualTop.enabled = true;
    }

    private Material worktopInk;

    private void DrawWorktop()
    {
        if (!scanMode || !scannedTop) return;
        // Reuse the physics polygon. Rectangular tables get a matching visual quad.
        Mesh surface = tableMesh;
        if (scannedTop is BoxCollider box)
        {
            if (!surface) surface = tableMesh = new Mesh { name = "Tablero rectangular" };
            surface.Clear();
            var c = box.center + Vector3.up * box.size.y * .5f;
            var x = Vector3.right * box.size.x * .5f;
            var z = Vector3.forward * box.size.z * .5f;
            surface.vertices = new[] { c-x-z,c-x+z,c+x+z,c+x-z };
            surface.triangles = new[] { 0,1,2,0,2,3 };
        }
        if (!surface) return;
        if (!worktopInk) worktopInk = new Material(Resources.Load<Shader>("TableroXR"));
        var top = new GameObject("Superficie de trabajo XR");
        top.transform.SetParent(scannedTop.transform,false);
        top.transform.localPosition = Vector3.up * .002f;
        top.AddComponent<MeshFilter>().sharedMesh = surface;
        var renderer = top.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = worktopInk;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var bounds = surface.bounds;
        var props = new MaterialPropertyBlock();
        props.SetVector("_Board",new Vector4(bounds.center.x,bounds.center.z,bounds.extents.x,bounds.extents.z));
        renderer.SetPropertyBlock(props);
        Debug.Log($"[Mesa] Tablero visible {bounds.size} · {scannedTop.GetType().Name}");
    }

    private void BoundaryChanged(ARPlaneBoundaryChangedEventArgs args)
    {
        if (selected) BuildSurface(selected);
    }

    private void BuildSurface(ARPlane plane)
    {
        if (scannedTop) { scannedTop.enabled = false; Destroy(scannedTop.gameObject); }
        if (tableMesh) Destroy(tableMesh);
        var go = new GameObject("Superficie física de mesa");
        go.transform.SetParent(plane.transform,false);
        var boundary = plane.boundary;
        tableMesh = new Mesh { name = "Contorno del tablero" };
        scannedTop = AddTableCollider(go,tableMesh,boundary,plane.centerInPlaneSpace,plane.size);
        DrawWorktop();
        Physics.SyncTransforms();
        virtualTop.enabled = false;
        Debug.Log($"[Mesa] {plane.size} puntos={boundary.Length} colisión={scannedTop.GetType().Name}");
    }

    public static Collider AddTableCollider(GameObject go, Mesh mesh, Unity.Collections.NativeArray<Vector2> boundary, Vector2 center, Vector2 size)
    {
        if (boundary.IsCreated && boundary.Length >= 3 && ARPlaneMeshGenerator.TryGenerateMesh(mesh,boundary))
        {
            var meshCollider = go.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = mesh;
            return meshCollider;
        }
        else
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(center.x,-.02f,center.y);
            box.size = new Vector3(size.x,.04f,size.y);
            return box;
        }
    }

    private bool Supports(Vector3 point)
    {
        if (!PhysicalTable) return false;
        return scannedTop.Raycast(new Ray(new Vector3(point.x,TopY+.35f,point.z),Vector3.down),out _,.7f);
    }

    private bool SelectTable(Vector3 forward, out Vector3 center, out Vector3 facing)
    {
        center = WorldCenter;
        facing = forward;
        confirmUntil = 0;
        if (!mixed || !seenPermission)
        {
            roomInfo.text = "Activa la sala y permite el acceso espacial";
            Hint(roomInfo.text);
            return false;
        }
        if (TryMrukTable(forward, out center, out facing)) return true;
        LoadMrukRoom();
        ARPlane best = null;
        float rank = float.PositiveInfinity;
        int count = 0;
        foreach (var p in planes.trackables)
        {
            count++;
            if ((p.classifications & PlaneClassifications.Table) == 0 || p.normal.y < .98f ||
                p.trackingState == TrackingState.None || p.subsumedBy != null || Mathf.Max(p.size.x, p.size.y) < .9f || Mathf.Min(p.size.x, p.size.y) < .55f) continue;
            var to = Vector3.ProjectOnPlane(p.center-view.transform.position,Vector3.up);
            float score = to.magnitude + 2f * (1f - Vector3.Dot(forward,to.normalized));
            if (score < rank) { best = p; rank = score; }
        }
        int volumes = 0;
        ARBoundingBox furniture = null;
        foreach (var box in boxes.trackables)
        {
            volumes++;
            if ((box.classifications & BoundingBoxClassifications.Table) == 0 ||
                box.trackingState == TrackingState.None || Mathf.Max(box.size.x, box.size.z) < .9f || Mathf.Min(box.size.x, box.size.z) < .55f) continue;
            Vector3 to = Vector3.ProjectOnPlane(box.transform.position-view.transform.position,Vector3.up);
            float score = to.magnitude + 2f*(1-Vector3.Dot(forward,to.normalized));
            if (score + .1f < rank) { rank = score; furniture = box; }
        }
        Debug.Log($"[Mesa] planos={count} servicio={planes.subsystem?.running} volúmenes={volumes} servicio3D={boxes.subsystem?.running} mesa2D={best!=null} mesa3D={furniture!=null}");
        if (furniture)
        {
            Vector3 acrossBox = Vector3.ProjectOnPlane(furniture.transform.forward,Vector3.up).normalized;
            Vector3 rightBox = Vector3.Cross(Vector3.up,acrossBox);
            bool swap = Mathf.Abs(Vector3.Dot(rightBox,forward)) > Mathf.Abs(Vector3.Dot(acrossBox,forward));
            facing = swap ? rightBox : acrossBox;
            if (Vector3.Dot(facing,forward)<0) facing = -facing;
            center = furniture.transform.position + Vector3.up * furniture.size.y * .5f;
            measuredSize = swap ? new Vector2(furniture.size.z,furniture.size.x) : new Vector2(furniture.size.x,furniture.size.z);
            measured = true;
            return true;
        }
        if (!best)
        {
            roomInfo.text = $"Sala   {count} planos   ·   {volumes} volúmenes   ·   Sin mesa detectada";
            if (retryUntil == 0)
            {
                retryAt = Time.unscaledTime + .5f;
                retryUntil = Time.unscaledTime + 1.5f;
                Hint("Buscando mesas en la sala…",2);
            }
            else if (Time.unscaledTime >= retryUntil)
            {
                Hint($"{count} planos · {volumes} volúmenes · Sin mesa\n" +
                    (PhysicalTable ? "Mesa conservada   ·   X escanear" : "A   Ajuste manual   /   X   Escanear"),120);
                if (PhysicalTable) { retryUntil=0; return false; }
                retryAt = Time.unscaledTime + 2;
                retryUntil = retryAt + 30;
            }
            return false;
        }
        ClearSurface();
        selected = best;
        selected.boundaryChanged += BoundaryChanged;
        BuildSurface(best);
        // Choose the nearest edge direction so the user faces across the worktop.
        Vector3 side = Vector3.ProjectOnPlane(best.transform.right, Vector3.up).normalized;
        Vector3 across = Vector3.Cross(side,Vector3.up);
        facing = Mathf.Abs(Vector3.Dot(across, forward)) >= Mathf.Abs(Vector3.Dot(side, forward)) ? across : side;
        if (Vector3.Dot(facing,forward) < 0) facing = -facing;
        center = best.center;
        bool swapSize = Mathf.Abs(Vector3.Dot(facing, best.transform.right)) > .5f;
        measuredSize = swapSize ? new Vector2(best.size.y, best.size.x) : best.size;
        return true;
    }

    private void CheckTable()
    {
        if (measured || !virtualTop || virtualTop.enabled || Time.unscaledTime < nextTableCheck) return;
        nextTableCheck = Time.unscaledTime + .5f;
        if (!selected || !scannedTop || selected.trackingState == TrackingState.None || !selected.gameObject.activeInHierarchy)
        {
            ClearSurface();
            roomInfo.text = "Mesa perdida. X para buscar de nuevo";
            confirmUntil = 0;
            return;
        }
        if (Vector3.Distance(selected.center, WorldCenter) > .01f)
            Align(selected.center, transform.rotation);
    }

    private Rigidbody MakeTool(Transform tool, Vector3 size, Vector3 center)
    {
        var shape = tool.gameObject.AddComponent<BoxCollider>();
        shape.center = center;
        shape.size = size;
        shape.enabled = false;
        var body = tool.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.mass = .35f;
        return body;
    }

    private void ToolPhysics(Rigidbody body, bool drop)
    {
        if (!body) return;
        if (!body.isKinematic)
        {
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        }
        body.isKinematic = !drop;
        body.GetComponent<BoxCollider>().enabled = drop;
        if (!drop) return;
        if (IsOverTable(body.position) && body.position.y < TopY + .12f)
            body.position = new Vector3(body.position.x,TopY+.13f,body.position.z);
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.WakeUp();
    }

    private void CycleWorkPlate()
    {
        if (!mixed || !virtualTop.enabled) return;
        if (left.HeldPlate != null || right.HeldPlate != null || torchHand?.Firing == true)
        {
            Hint("Suelta la placa y el gatillo para cambiar");
            return;
        }
        int next = (plates.IndexOf(displayedPlate)+1)%plates.Count;
        LoadWorkPlate(plates[next]);
        previousPlate = null;
        previousSegment = -1;
        Hint($"Placa {next+1} de {plates.Count}   ·   {displayedPlate.Name}");
        notice.PlayOneShot(bell);
    }

    private void LoadWorkPlate(Plate active)
    {
        // Reuse the three rack slots, preserving each plate's welds and score.
        int slot = 1;
        foreach (var plate in plates)
        {
            if (plate == active) continue;
            var home = plates[slot++];
            PlacePlate(plate,home.HomePosition,home.HomeRotation);
        }
        PlacePlate(active,TableCenter + Vector3.up * (PlateSurface + .025f),Quaternion.identity);
        active.Body.isKinematic = false;
        active.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        active.Body.WakeUp();
        displayedPlate = active;
        Physics.SyncTransforms();
    }

    private void PrepareTable()
    {
        LoadWorkPlate(plates[0]);
        if (!maskOn) ReturnMask();
        PlaceTorchOnTable();
        Physics.SyncTransforms();
        Debug.Log($"[Mesa] soporte central={Supports(WorldCenter)} virtual={virtualTop.enabled}");
    }

    private void RecoverTools()
    {
        if (!maskOn && maskHand == null && mask.position.y < TopY-.55f) ReturnMask();
        if (torchHand == null && torch.position.y < TopY-.55f) PlaceTorchOnTable();
    }
}
