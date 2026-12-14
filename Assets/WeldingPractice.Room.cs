using UnityEngine.XR.OpenXR.Features.Meta;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;
using AnchorId = UnityEngine.XR.ARSubsystems.SerializableGuid;

public sealed partial class WeldingPractice
{
    const string RoomPermission = "com.oculus.permission.USE_SCENE";
    const string Saved = "taller.anchor";
    private ARPlaneManager planes;
    private ARAnchorManager anchors;
    private ARCameraManager passthrough;
    private ARMeshManager roomMesh;
    private InputAction place, scan, toggle;
    private TextMesh roomInfo;
    private int generation;
    private bool seenPermission, triedRestore, mixed;
    private float startup;
    private Material depth;
    private ARAnchor currentAnchor;

    private void SetupRoom()
    {
        if (!xr) return;
        startup = Time.unscaledTime;
        var display = UnityEngine.XR.Management.XRGeneralSettings.Instance.Manager.activeLoader
            .GetLoadedSubsystem<UnityEngine.XR.XRDisplaySubsystem>();
        if (display != null && display.TryGetSupportedDisplayRefreshRates(Unity.Collections.Allocator.Temp, out var rates))
        {
            float desired = 0;
            foreach (var rate in rates)
                if (rate > 72.5f && (desired == 0 || rate < desired)) desired = rate;
            if (desired > 0) Debug.Log($"Frecuencia {desired} Hz solicitada: {display.TryRequestDisplayRefreshRate(desired)}");
            rates.Dispose();
        }
        place = Action("Colocar", "<XRController>{RightHand}/primaryButton");
        scan = Action("Mesa", "<XRController>{LeftHand}/primaryButton");
        toggle = Action("Modo", "<XRController>{RightHand}/thumbstickClicked");
        roomInfo = Label("", new Vector3(0,1.84f,1.166f), .024f, Color.white);
        Cube("Estado sala", new Vector3(0,1.84f,1.19f), new Vector3(1.32f,.095f,.035f), new Color(.08f,.13f,.16f));
        new GameObject("Sesión XR").AddComponent<ARSession>();
        rig.gameObject.SetActive(false);
        var offset = new GameObject("Altura de cámara");
        offset.transform.SetParent(rig,false);
        view.transform.SetParent(offset.transform,false);
        var origin = rig.gameObject.AddComponent<XROrigin>();
        origin.Camera = view;
        origin.CameraFloorOffsetObject = offset;
        origin.CameraYOffset = 0;
        passthrough = view.gameObject.AddComponent<ARCameraManager>();
        anchors = rig.gameObject.AddComponent<ARAnchorManager>();
        planes = rig.gameObject.AddComponent<ARPlaneManager>();
        planes.enabled = false;
        var child = new GameObject("Malla de sala");
        child.transform.SetParent(rig,false);
        roomMesh = child.AddComponent<ARMeshManager>();
        roomMesh.enabled = false;
        var template = new GameObject("Oclusor");
        template.SetActive(false);
        roomMesh.meshPrefab = template.AddComponent<MeshFilter>();
        depth = new Material(Resources.Load<Shader>("RoomDepth"));
        template.AddComponent<MeshRenderer>().sharedMaterial = depth;
        rig.gameObject.SetActive(true);
        SetMixed(true);
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(RoomPermission))
            UnityEngine.Android.Permission.RequestUserPermission(RoomPermission);
#endif
    }

    private void SetMixed(bool value)
    {
        mixed = value;
        passthrough.enabled = value;
        view.backgroundColor = value ? Color.clear : new Color(.07f,.10f,.13f);
        foreach (Transform part in transform)
            if (part.name is "Piso" or "Pared" or "Zócalo" or "Pata" or "Refuerzo" or "Mesa" or "Borde de seguridad")
                part.GetComponent<Renderer>().enabled = !value;
        if (seenPermission) roomMesh.enabled = value;
        foreach (var mesh in roomMesh.meshes)
            if (mesh) mesh.GetComponent<Renderer>().enabled = value;
        roomInfo.text = value ? "RM   /   A: centro manual    X: buscar mesa    Stick derecho: VR" : "VR   /   Stick derecho: volver a sala";
    }

    private void RoomControls()
    {
        if (toggle.WasPressedThisFrame()) SetMixed(!mixed);
        if (!mixed) return;
        if (currentAnchor && currentAnchor.trackingState == TrackingState.Tracking)
        {
            var pose = currentAnchor.transform;
            if (Vector3.Distance(pose.position,TableCenter) > .004f ||
                Mathf.Abs(Mathf.DeltaAngle(pose.eulerAngles.y,0)) > .6f) Align(pose.position,pose.rotation);
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!seenPermission && UnityEngine.Android.Permission.HasUserAuthorizedPermission(RoomPermission))
        {
            seenPermission = true;
            planes.enabled = roomMesh.enabled = true;
        }
#endif
        if (!triedRestore && anchors.subsystem != null && anchors.subsystem.running && Time.unscaledTime - startup > 2)
        {
            triedRestore = true;
            if (System.Guid.TryParse(PlayerPrefs.GetString(Saved), out var guid))
                Restore(new AnchorId(guid), generation);
        }
        bool manual = place.WasPressedThisFrame();
        if (!manual && !scan.WasPressedThisFrame()) return;
        if (torchHand != null || maskHand != null || left.HeldPlate != null || right.HeldPlate != null)
        {
            roomInfo.text = "Suelta los objetos antes de colocar la estación";
            return;
        }
        Vector3 center = Vector3.zero;
        if (manual)
        {
            if (right.Tracked.ReadValue<float>() < .5f) return;
            center = rig.TransformPoint(right.Position.ReadValue<Vector3>());
        }
        else
        {
            float best = float.PositiveInfinity;
            foreach (var plane in planes.trackables)
            {
                if ((plane.classifications & PlaneClassifications.Table) == 0 || plane.normal.y < .9f) continue;
                float d = Vector3.Distance(plane.center,view.transform.position);
                if (d < best) { best = d; center = plane.center; }
            }
            if (float.IsInfinity(best))
            {
                roomInfo.text = "Sin mesa detectada   /   A con el mando en el centro para colocar";
                return;
            }
        }
        var forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
        if (forward.sqrMagnitude < .01f) return;
        triedRestore = true;
        generation++;
        currentAnchor = null;
        Align(center, Quaternion.LookRotation(forward));
        roomInfo.text = "Colocación local   /   A: ajustar    X: mesa";
        if (anchors.subsystem != null && anchors.subsystem.running) Save(generation);
    }

    private static readonly Vector3 TableCenter = new(0, TableHeight, .76f);
    private void Align(Vector3 center, Quaternion facing)
    {
        var delta = Quaternion.Euler(0,-facing.eulerAngles.y,0);
        rig.SetPositionAndRotation(TableCenter + delta * (rig.position - center), delta * rig.rotation);
        left.HadTracking = right.HadTracking = false;
        UpdateHead();
    }

    private async void Restore(AnchorId id, int ticket)
    {
        try
        {
            var loaded = await anchors.TryLoadAnchorAsync(id);
            if (!this || ticket != generation || !mixed || !loaded.status.IsSuccess()) return;
            var t = loaded.value.transform;
            if (loaded.value.trackingState != TrackingState.Tracking || torchHand != null || maskHand != null) return;
            currentAnchor = loaded.value;
            Align(t.position,t.rotation);
            roomInfo.text = "Ancla recuperada   /   A: ajustar    X: mesa";
        }
        catch (System.Exception e) { Debug.LogWarning(e.Message); }
    }

    private async void Save(int ticket)
    {
        try
        {
            var result = await anchors.TryAddAnchorAsync(new Pose(TableCenter,Quaternion.identity));
            if (!this || ticket != generation || !result.status.IsSuccess()) return;
            var saved = await anchors.TrySaveAnchorAsync(result.value);
            if (!this || !saved.status.IsSuccess()) return;
            if (ticket != generation) { await anchors.TryEraseAnchorAsync(saved.value); return; }
            string old = PlayerPrefs.GetString(Saved);
            currentAnchor = result.value;
            PlayerPrefs.SetString(Saved,saved.value.guid.ToString());
            PlayerPrefs.Save();
            roomInfo.text = "Ancla guardada   /   A: ajustar    X: mesa";
            if (System.Guid.TryParse(old,out var previous) && previous != saved.value.guid)
                await anchors.TryEraseAnchorAsync(new AnchorId(previous));
        }
        catch (System.Exception e) { Debug.LogWarning(e.Message); }
    }
}
