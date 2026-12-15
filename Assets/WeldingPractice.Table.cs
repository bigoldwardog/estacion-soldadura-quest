using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.OpenXR.Features.Meta;

public sealed partial class WeldingPractice
{
    private ARSession session;
    private ARPlane selected;
    private Collider scannedTop;
    private BoxCollider virtualTop;
    private Mesh tableMesh;
    private float xStart, nextTableCheck;
    private bool scanHeld, capturing;
    private bool PhysicalTable => (measured || selected != null) && scannedTop && scannedTop.enabled && mixed;
    private Rigidbody maskBody, torchBody;

    // Short X chooses a table. Long X explicitly opens the system room setup.
    private bool TableButton(bool pressed)
    {
        if (pressed)
        {
            retryUntil = 0;
            xStart = Time.unscaledTime;
            scanHeld = true;
            notice.PlayOneShot(bell);
            Hint("Suelta X para buscar mesa\nMantén X para abrir el escaneo de Quest");
        }
        if (!scanHeld) return false;
        if (!lastX) { scanHeld = false; return true; }
        if (Time.unscaledTime - xStart < 1.2f) return false;
        scanHeld = false;
        confirmUntil = 0;
        if (!mixed || !seenPermission)
        {
            roomInfo.text = "Activa la sala y permite el acceso espacial";
            Hint(roomInfo.text);
            return false;
        }
        captureTimeout = Time.unscaledTime + 5;
        capturing = session.subsystem is MetaOpenXRSessionSubsystem meta && meta.TryRequestSceneCapture();
        roomInfo.text = capturing ? "Marca la mesa y guarda la sala en Quest" : "Configura la sala en Quest y pulsa X";
        Hint(roomInfo.text);
        Debug.Log($"[Mesa] Captura solicitada={capturing}");
        return false;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused || !capturing || !planes) return;
        capturing = false;
        ClearSurface();
        planes.enabled = false;
        planes.enabled = seenPermission;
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
        ARPlane best = null;
        float rank = float.PositiveInfinity;
        int count = 0;
        foreach (var p in planes.trackables)
        {
            count++;
            if ((p.classifications & PlaneClassifications.Table) == 0 || p.normal.y < .98f ||
                p.trackingState == TrackingState.None || p.subsumedBy != null || p.size.x < .1f || p.size.y < .1f) continue;
            var to = Vector3.ProjectOnPlane(p.center-view.transform.position,Vector3.up);
            float score = to.magnitude + 2f * (1f - Vector3.Dot(forward,to.normalized));
            if (score < rank) { best = p; rank = score; }
        }
        Debug.Log($"[Mesa] planos={count} encontrada={best != null}");
        if (!best)
        {
            roomInfo.text = "Sin mesa. Mantén X para escanear";
            if (Time.unscaledTime >= retryUntil) StartMeasurement(count);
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

    private void PrepareTable()
    {
        // Keep the other plates in the rack. Let gravity settle the working plate.
        foreach (var plate in plates)
            if (plate != plates[0]) PlacePlate(plate,plate.HomePosition,plate.HomeRotation);
        var first = plates[0];
        PlacePlate(first,TableCenter + Vector3.up * (PlateSurface + .025f),Quaternion.identity);
        first.Body.isKinematic = false;
        first.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        first.Body.WakeUp();
        displayedPlate = first;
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
