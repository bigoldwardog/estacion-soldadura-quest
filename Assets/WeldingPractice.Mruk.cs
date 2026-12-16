using System;
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class WeldingPractice
{
    private MRUK mruk;
    private MRUKAnchor mrukTable;
    private bool loadingRoom;
    private float nextRoomLoad;
    private readonly List<GameObject> roomOccluders = new();

    private void SetupMruk()
    {
        // MRUK needs OVR's tracking-space reference. OpenXR remains the sole pose driver.
        // Reuse that space and disable the OVR pose writer to avoid two rigs moving the camera.
        var ovrRig = rig.gameObject.AddComponent<OVRCameraRig>();
        ovrRig.enabled = false;
        foreach (var camera in rig.GetComponentsInChildren<Camera>(true))
            if (camera != view) camera.enabled = false;
        if (!OVRManager.instance) rig.gameObject.AddComponent<OVRManager>();
        OVRManager.instance.trackingOriginType = preferFloor
            ? OVRManager.TrackingOrigin.Stage : OVRManager.TrackingOrigin.EyeLevel;
        var root = new GameObject("MRUK · Sala real");
        mruk = root.AddComponent<MRUK>();
        mruk.EnableWorldLock = false;
        mruk.SceneSettings = new MRUK.MRUKSettings { LoadSceneOnStartup = false };
        mruk.SceneLoadedEvent.AddListener(RoomLoaded);
    }

    private async void LoadMrukRoom()
    {
        if (!mruk || loadingRoom || !seenPermission || !mixed || Time.unscaledTime < nextRoomLoad) return;
        loadingRoom = true;
        nextRoomLoad = Time.unscaledTime + 5;
        try
        {
            // The X button owns the Space Setup dialog. Loading never opens another dialog.
            var result = await mruk.LoadSceneFromDevice(false);
            if (this) Debug.Log("[Sala] MRUK carga=" + result);
        }
        catch (Exception e)
        {
            if (this) Debug.LogWarning("[Sala] MRUK: " + e.Message);
        }
        finally { loadingRoom = false; }
    }

    private void RoomLoaded()
    {
        ClearRoomOccluders();
        foreach (var room in mruk.Rooms)
        {
            var global = room.GlobalMeshAnchor;
            if (global && global.GlobalMesh)
                AddRoomOccluder(global.transform, global.GlobalMesh);
            else
                foreach (var anchor in room.Anchors)
                    AddSurfaceOccluder(anchor);
        }
        Debug.Log($"[Sala] MRUK habitaciones={mruk.Rooms.Count} oclusores={roomOccluders.Count}");
        if (scanMode && !PhysicalTable && step == 0 && !restoringAnchor) SearchSavedRoom();
    }

    private void AddRoomOccluder(Transform owner, Mesh mesh)
    {
        var go = new GameObject("Oclusión MRUK");
        go.transform.SetParent(owner, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = depth;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        go.SetActive(mixed);
        roomOccluders.Add(go);
    }

    private void AddSurfaceOccluder(MRUKAnchor anchor)
    {
        // Openings must stay open. A plane is only a fallback when no room mesh exists.
        if (anchor.HasAnyLabel(MRUKAnchor.SceneLabels.DOOR_FRAME | MRUKAnchor.SceneLabels.WINDOW_FRAME))
            return;
        if (anchor.VolumeBounds is Bounds bounds)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Oclusión volumen MRUK";
            go.transform.SetParent(anchor.transform, false);
            go.transform.localPosition = bounds.center;
            go.transform.localScale = bounds.size;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = depth;
            go.SetActive(mixed);
            roomOccluders.Add(go);
        }
        else if (anchor.PlaneRect is Rect rect &&
                 anchor.HasAnyLabel(MRUKAnchor.SceneLabels.TABLE | MRUKAnchor.SceneLabels.FLOOR |
                                    MRUKAnchor.SceneLabels.CEILING))
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Oclusión plano MRUK";
            go.transform.SetParent(anchor.transform, false);
            go.transform.localPosition = new Vector3(rect.center.x, rect.center.y, 0);
            go.transform.localScale = new Vector3(rect.width, rect.height, 1);
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = depth;
            go.SetActive(mixed);
            roomOccluders.Add(go);
        }
    }

    private bool TryMrukTable(Vector3 forward, out Vector3 center, out Vector3 facing)
    {
        center = default;
        facing = forward;
        mrukTable = null;
        if (!mruk) return false;
        var room = mruk.GetCurrentRoom();
        if (!room) return false;
        MRUKAnchor best = null;
        float rank = float.PositiveInfinity;
        foreach (var anchor in room.Anchors)
        {
            if (!anchor.HasAnyLabel(MRUKAnchor.SceneLabels.TABLE)) continue;
            Vector3 point = anchor.VolumeBounds is Bounds volume
                ? anchor.transform.TransformPoint(new Vector3(volume.center.x, volume.center.y, volume.max.z))
                : anchor.transform.TransformPoint(anchor.PlaneRect is Rect rect
                    ? new Vector3(rect.center.x, rect.center.y, 0) : Vector3.zero);
            if (anchor.PlaneRect == null && anchor.VolumeBounds == null) continue;
            if (Vector3.Dot(anchor.transform.forward, Vector3.up) < .95f) continue;
            Vector3 to = Vector3.ProjectOnPlane(point - view.transform.position, Vector3.up);
            if (to.magnitude > 3 || point.y < view.transform.position.y - 1.3f ||
                point.y > view.transform.position.y - .2f) continue;
            float score = to.magnitude + 2 * (1 - Vector3.Dot(forward, to.normalized));
            if (score >= rank) continue;
            rank = score;
            best = anchor;
            center = point;
        }
        if (!best) return false;
        var size = best.PlaneRect is Rect surface ? surface.size :
            new Vector2(best.VolumeBounds.Value.size.x, best.VolumeBounds.Value.size.y);
        Vector3 across = Vector3.ProjectOnPlane(best.transform.up, Vector3.up).normalized;
        Vector3 side = Vector3.ProjectOnPlane(best.transform.right, Vector3.up).normalized;
        bool swap = Mathf.Abs(Vector3.Dot(side, forward)) > Mathf.Abs(Vector3.Dot(across, forward));
        facing = swap ? side : across;
        if (Vector3.Dot(facing, forward) < 0) facing = -facing;
        measuredSize = swap ? new Vector2(size.y, size.x) : size;
        if (measuredSize.x < .9f && measuredSize.y >= .9f)
        {
            measuredSize = new Vector2(measuredSize.y, measuredSize.x);
            facing = Vector3.Cross(Vector3.up, facing);
            if (Vector3.Dot(facing, forward) < 0) facing = -facing;
        }
        if (measuredSize.x < .9f || measuredSize.y < .55f) return false;
        measured = true;
        mrukTable = best;
        Debug.Log($"[Sala] Mesa MRUK {measuredSize.x:F2} x {measuredSize.y:F2} m");
        return true;
    }

    private void BuildMrukTableSurface()
    {
        if (!mrukTable || !mrukTable.PlaneRect.HasValue ||
            mrukTable.PlaneBoundary2D == null || mrukTable.PlaneBoundary2D.Count < 3) return;
        if (scannedTop) { scannedTop.enabled = false; Destroy(scannedTop.gameObject); }
        if (tableMesh) Destroy(tableMesh);
        var go = new GameObject("Tablero · contorno MRUK");
        go.transform.SetParent(mrukTable.transform, false);
        go.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var points = new Vector2[mrukTable.PlaneBoundary2D.Count];
        float area = 0;
        for (int i = 0; i < points.Length; i++)
        {
            var p = mrukTable.PlaneBoundary2D[i];
            points[i] = new Vector2(p.x, -p.y);
        }
        for (int i = 0; i < points.Length; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Length];
            area += a.x * b.y - b.x * a.y;
        }
        if (area > 0) Array.Reverse(points);
        using var boundary = new Unity.Collections.NativeArray<Vector2>(points, Unity.Collections.Allocator.Temp);
        tableMesh = new Mesh { name = "Contorno MRUK" };
        var rect = mrukTable.PlaneRect.Value;
        scannedTop = AddTableCollider(go, tableMesh, boundary,
            new Vector2(rect.center.x, -rect.center.y), rect.size);
        Physics.SyncTransforms();
    }

    private void ClearRoomOccluders()
    {
        foreach (var go in roomOccluders) if (go) Destroy(go);
        roomOccluders.Clear();
    }
}
