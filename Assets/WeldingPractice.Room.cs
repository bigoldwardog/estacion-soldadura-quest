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
    private string Saved => scanMode ? "taller.scan" : "taller.normal";
    private ARPlaneManager planes;
    private ARAnchorManager anchors;
    private ARCameraManager passthrough;
    private ARMeshManager roomMesh;
    private InputAction place, scan, toggle, heightStick;
    private bool centered, adjusting;
    private float confirmUntil;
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
        heightStick = Action("Altura", "<XRController>{RightHand}/thumbstick");
        place = Action("Colocar", "<XRController>{RightHand}/primaryButton");
        scan = Action("Mesa", "<XRController>{LeftHand}/primaryButton");
        toggle = Action("Modo", "<XRController>{RightHand}/thumbstickClicked");
        roomInfo = Label("", new Vector3(0,1.84f,1.153f), .034f, Color.white);
        Cube("Estado sala", new Vector3(0,1.84f,1.19f), new Vector3(1.32f,.095f,.035f), new Color(.08f,.13f,.16f));
        session = new GameObject("Sesión XR").AddComponent<ARSession>();
        rig.gameObject.SetActive(false);
        var offset = new GameObject("Altura de cámara");
        offset.transform.SetParent(rig,false);
        view.transform.SetParent(offset.transform,false);
        left.Object.transform.SetParent(offset.transform,false);
        right.Object.transform.SetParent(offset.transform,false);
        var origin = rig.gameObject.AddComponent<XROrigin>();
        origin.Camera = view;
        origin.CameraFloorOffsetObject = offset;
        origin.CameraYOffset = 0;
        passthrough = view.gameObject.AddComponent<ARCameraManager>();
        anchors = rig.gameObject.AddComponent<ARAnchorManager>();
        planes = rig.gameObject.AddComponent<ARPlaneManager>();
        planes.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
        boxes = rig.gameObject.AddComponent<ARBoundingBoxManager>();
        boxes.enabled = false;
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
        BuildCalibration();
        SetMixed(true);
    }

    private void SetMixed(bool value)
    {
        if (!value) { EndMeasurement(); ClearSurface(); retryUntil = 0; }
        mixed = value;
        passthrough.enabled = value;
        view.backgroundColor = value ? Color.clear : new Color(.07f,.10f,.13f);
        foreach (Transform part in transform)
            if (part.name is "Piso" or "Pared" or "Zócalo" or "Pata" or "Refuerzo" or "Mesa" or "Borde de seguridad")
                part.GetComponent<Renderer>().enabled = !value;
        if (!scanMode)
            foreach (Transform part in transform)
                if (part.name is "Mesa" or "Borde de seguridad" or "Pata" or "Refuerzo")
                    part.GetComponent<Renderer>().enabled = true;
        if (seenPermission) roomMesh.enabled = value;
        foreach (var mesh in roomMesh.meshes)
            if (mesh) mesh.GetComponent<Renderer>().enabled = value;
        roomInfo.text = value ? "Mira al frente y pulsa A para centrar" : "VR   /   Stick derecho: volver a sala";
    }

    private bool lastA, lastX, lastStick;
    private static bool Pressed(InputAction action, UnityEngine.XR.XRNode node,
        UnityEngine.XR.InputFeatureUsage<bool> usage, ref bool previous)
    {
        var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
        bool down = action.ReadValue<float>() > .5f ||
            (device.TryGetFeatureValue(usage, out bool button) && button);
        bool edge = down && !previous;
        previous = down;
        return edge;
    }

    private void RoomControls()
    {
        TickGuide();
        if (Pressed(toggle, UnityEngine.XR.XRNode.RightHand, UnityEngine.XR.CommonUsages.primary2DAxisClick, ref lastStick))
        {
            if (PhysicalTable)
            {
                if (torchHand == null)
                {
                    PlaceTorchOnTable();
                    Hint("Pistola a la derecha   ·   Tómala con grip");
                }
                else Hint("Ya tienes la pistola en la mano");
            }
            else if (!scanMode) SetMixed(!mixed);
        }
        bool manual = Pressed(place, UnityEngine.XR.XRNode.RightHand, UnityEngine.XR.CommonUsages.primaryButton, ref lastA);
        bool search = Pressed(scan, UnityEngine.XR.XRNode.LeftHand, UnityEngine.XR.CommonUsages.primaryButton, ref lastX);
        if (PhysicalTable && CheckTableLock(manual)) return;
        if (scanMode)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!seenPermission && UnityEngine.Android.Permission.HasUserAuthorizedPermission(RoomPermission))
            {
                seenPermission = true;
                planes.enabled = boxes.enabled = roomMesh.enabled = true;
            }
#endif
            Survey();
            if (manual && step == 0)
            {
                if (!capturing && !pendingCapture && !PhysicalTable)
                {
                    retryUntil = 0;
                    StartMeasurement(0);
                }
                return;
            }
        }
        if (scanMode) TableButton(search);
        bool findTable = false;
        if (step > 0)
        {
            right.UpdatePose();
            left.UpdatePose();
            if (right.ResetDown || capturing)
            {
                EndMeasurement();
                if (!capturing) Hint("Ajuste cancelado");
            }
            else if (!scanHeld) Preview(manual);
            return;
        }
        if (manual) retryUntil = 0;
        if (retryUntil > 0 && Time.unscaledTime >= retryAt)
        {
            findTable = true;
            retryAt = Time.unscaledTime + .75f;
        }
        CheckTable();
        if (manual)
        {
            Debug.Log("[Centrado] A pulsado");
            notice.PlayOneShot(bell);
            UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand).SendHapticImpulse(0,.45f,.12f);
        }
        if (!headReady) return;
        Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward,Vector3.up);
        if (forward.sqrMagnitude < .01f) forward = Vector3.Cross(view.transform.right, Vector3.up);
        forward.Normalize();
        bool free = torchHand == null && maskHand == null && left.HeldPlate == null && right.HeldPlate == null;
        if (!centered && free && !manual && !findTable)
        {
            Align(view.transform.position + forward * .64f - Vector3.up * .57f, Quaternion.LookRotation(forward));
            centered = true;
            Debug.Log("[Taller] Centrado inicial");
            return;
        }
        float stick = heightStick.ReadValue<Vector2>().y;
        if (!scanMode && heightMode && !PhysicalTable && !manual && !findTable && free && Mathf.Abs(stick) > .45f)
        {
            if (!adjusting) { generation++; currentAnchor = null; triedRestore = true; }
            adjusting = true;
            float desiredY = Mathf.Clamp(TopY + stick * .25f * Time.unscaledDeltaTime,
                view.transform.position.y - .87f, view.transform.position.y - .32f);
            Align(new Vector3(WorldCenter.x, desiredY, WorldCenter.z), transform.rotation);
            roomInfo.text = "Suelta la palanca para fijar la altura";
            return;
        }
        if (adjusting)
        {
            adjusting = false;
            roomInfo.text = "Altura ajustada";
            if (!scanMode && mixed && anchors.subsystem != null && anchors.subsystem.running) Save(generation);
        }
        if (confirmUntil > 0 && Time.unscaledTime > confirmUntil)
        {
            confirmUntil = 0;
            roomInfo.text = PhysicalTable ? "Mesa real   ·   Colisión activa" : scanMode ? "X   Buscar mesa" : "Clásico   ·   A para centrar";
        }
        if (!PhysicalTable && mixed && currentAnchor && currentAnchor.trackingState == TrackingState.Tracking)
        {
            var pose = currentAnchor.transform;
            if (Vector3.Distance(pose.position,WorldCenter) > .004f ||
                Mathf.Abs(Mathf.DeltaAngle(pose.eulerAngles.y,transform.eulerAngles.y)) > .6f) Align(pose.position,pose.rotation);
        }

        if (!scanMode && mixed && !triedRestore && anchors.subsystem != null && anchors.subsystem.running && Time.unscaledTime - startup > 2)
        {
            triedRestore = true;
            if (System.Guid.TryParse(PlayerPrefs.GetString(Saved), out var guid))
                Restore(new AnchorId(guid), generation);
        }
        if (!manual && !findTable) return;
        if (!manual && !free)
        {
            retryUntil = 0;
            roomInfo.text = "Suelta los objetos antes de colocar la estación";
            Hint(roomInfo.text);
            return;
        }
        Vector3 center = Vector3.zero;
        if (manual)
        {
            ClearSurface();
            center = view.transform.position + forward * .64f - Vector3.up * .57f;
        }
        else if (!SelectTable(forward, out center, out forward))
        {
            if (Time.unscaledTime >= retryUntil) retryUntil = 0;
            return;
        }
        retryUntil = 0;

        triedRestore = true;
        generation++;
        currentAnchor = null;
        centered = true;
        if (!free) requireRelease = true;
        Align(center, Quaternion.LookRotation(forward));
        Debug.Log($"[Centrado] Aplicado manual={manual} mesa={view.transform.InverseTransformPoint(WorldCenter)}");
        if (!manual && measured)
        {
            CreateMeasuredSurface(measuredSize,true);
            if (anchors.subsystem != null && anchors.subsystem.running) Save(generation);
            return;
        }
        if (!manual) { ShowWorkshop(true); PrepareTable(); }
        roomInfo.text = manual ? "Estación centrada" : $"Mesa detectada   {selected.size.x*100:F0} x {selected.size.y*100:F0} cm";
        if (!manual)
        {
            float w = Mathf.Abs(Vector3.Dot(transform.right, selected.transform.right));
            ShowOutline(w>.5f ? selected.size.x : selected.size.y, w>.5f ? selected.size.y : selected.size.x);
            Hint(roomInfo.text + "\nColisión activa");
        }
        confirmUntil = Time.unscaledTime + 3;
        if (mixed && anchors.subsystem != null && anchors.subsystem.running) Save(generation);
    }

    private static readonly Vector3 TableCenter = new(0, TableHeight, .76f);
    private Vector3 WorldCenter => transform.TransformPoint(TableCenter);
    private void Align(Vector3 center, Quaternion facing)
    {
        // Only move the workshop. The tracking origin stays fixed for both hands and eyes.
        Quaternion yaw = Quaternion.Euler(0, facing.eulerAngles.y, 0);
        transform.SetPositionAndRotation(center - yaw * TableCenter, yaw);
        foreach (var plate in plates)
        {
            var body = plate.Body;
            if (body.isKinematic) continue;
            body.position = body.transform.position;
            body.rotation = body.transform.rotation;
        }
        Physics.SyncTransforms();
    }

    private async void Restore(AnchorId id, int ticket)
    {
        try
        {
            var loaded = await anchors.TryLoadAnchorAsync(id);
            if (!this || ticket != generation || !mixed || !loaded.status.IsSuccess()) return;
            var t = loaded.value.transform;
            if (loaded.value.trackingState != TrackingState.Tracking || torchHand != null || maskHand != null) return;
            var relative = view.transform.InverseTransformPoint(t.position);
            if (relative.z < .32f || relative.z > 1.15f || Mathf.Abs(relative.x) > .35f ||
                relative.y > -.15f || relative.y < -.95f || left.HeldPlate != null || right.HeldPlate != null) return;
            currentAnchor = loaded.value;
            Align(t.position,t.rotation);
            roomInfo.text = "Posición recuperada   ·   A para centrar";
            Vector2 size = new(PlayerPrefs.GetFloat(Saved+".w"),PlayerPrefs.GetFloat(Saved+".d"));
            if (scanMode && size.x >= .56f && size.y >= .31f) CreateMeasuredSurface(size);
        }
        catch (System.Exception e) { Debug.LogWarning(e.Message); }
    }

    private async void Save(int ticket)
    {
        try
        {
            var result = await anchors.TryAddAnchorAsync(new Pose(WorldCenter,transform.rotation));
            if (!this || ticket != generation || !result.status.IsSuccess()) return;
            var saved = await anchors.TrySaveAnchorAsync(result.value);
            if (!this || !saved.status.IsSuccess()) return;
            if (ticket != generation) { await anchors.TryEraseAnchorAsync(saved.value); return; }
            string old = PlayerPrefs.GetString(Saved);
            currentAnchor = result.value;
            PlayerPrefs.SetString(Saved,saved.value.guid.ToString());
            PlayerPrefs.SetFloat(Saved+".w",measured ? measuredSize.x : 0);
            PlayerPrefs.SetFloat(Saved+".d",measured ? measuredSize.y : 0);
            PlayerPrefs.Save();
            if (!PhysicalTable && Time.unscaledTime >= confirmUntil) roomInfo.text = "Posición guardada   ·   A para centrar";
            if (System.Guid.TryParse(old,out var previous) && previous != saved.value.guid)
                await anchors.TryEraseAnchorAsync(new AnchorId(previous));
        }
        catch (System.Exception e) { Debug.LogWarning(e.Message); }
    }
}
