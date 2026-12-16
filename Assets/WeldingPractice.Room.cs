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
    private InputAction place, scan, toggle, heightStick;
    private bool centered, adjusting;
    private float confirmUntil;
    private TextMesh roomInfo;
    private int generation;
    private bool seenPermission, triedRestore, mixed;
    private float startup;
    private Material depth;
    private ARAnchor currentAnchor;
    private bool anchorLost;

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
        var offset = new GameObject("TrackingSpace");
        offset.transform.SetParent(rig,false);
        view.name = "CenterEyeAnchor";
        view.transform.SetParent(offset.transform,false);
        left.Object.transform.SetParent(offset.transform,false);
        right.Object.transform.SetParent(offset.transform,false);
        var origin = rig.gameObject.AddComponent<XROrigin>();
        origin.Camera = view;
        origin.CameraFloorOffsetObject = offset;
        origin.CameraYOffset = 0;
        // Only the camera needs an XR provider. No scene queries or access prompt.
        passthrough = view.gameObject.AddComponent<ARCameraManager>();
        passthrough.enabled = false;
        rig.gameObject.SetActive(true);
        BuildCalibration();
        SetMixed(false);
    }

    private void SetMixed(bool value)
    {
        mixed = value;
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = value ? Color.clear : new Color(.07f,.10f,.13f);
        passthrough.enabled = value;
        if (value) StartCoroutine(CheckRoomCamera());
        foreach (Transform part in transform)
            if (part.name is "Piso" or "Pared" or "Zócalo")
                part.GetComponent<Renderer>().enabled = !value;
        virtualTop.enabled = true;
        roomInfo.text = value ? "Modo libre   ·   A para centrar" : "Clásico   ·   A para centrar";
    }
    private System.Collections.IEnumerator CheckRoomCamera()
    {
        yield return new WaitForSecondsRealtime(1);
        if (!mixed || !passthrough) yield break;
        bool running = passthrough.subsystem != null && passthrough.subsystem.running;
        Debug.Log($"[Sala] Cámara OpenXR activa={running} fondo={view.backgroundColor.a}");
        if (!running) Hint("Cámara sin iniciar. Comprueba la vista de sala",6);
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
        bool manual = Pressed(place, UnityEngine.XR.XRNode.RightHand, UnityEngine.XR.CommonUsages.primaryButton, ref lastA);
        if (mixed && Pressed(toggle, UnityEngine.XR.XRNode.RightHand, UnityEngine.XR.CommonUsages.primary2DAxisClick, ref lastStick))
        {
            if (torchHand == null) { PlaceTorchOnTable(); Hint("Pistola a la derecha   ·   Tómala con grip"); }
            else Hint("Ya tienes la pistola en la mano");
        }
        if (!headReady) return;
        bool free = torchHand == null && maskHand == null && left.HeldPlate == null && right.HeldPlate == null;
        if (manual && !free) { Hint("Suelta los objetos antes de centrar"); return; }
        if ((!centered || manual) && free)
        {
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward,Vector3.up);
            if (forward.sqrMagnitude < .01f) forward = Vector3.Cross(view.transform.right,Vector3.up);
            if (forward.sqrMagnitude < .01f) return;
            forward.Normalize();
            Align(view.transform.position + forward * .64f - Vector3.up * .57f,Quaternion.LookRotation(forward));
            centered = true;
            if (manual)
            {
                confirmUntil = Time.unscaledTime + 1.5f;
                notice.PlayOneShot(bell);
                Pulse(right);
            }
            Debug.Log($"[Mesa] Estación centrada. Virtual={virtualTop.enabled} passthrough={mixed}");
            return;
        }
        float stick = heightStick.ReadValue<Vector2>().y;
        if (!mixed && heightMode && free && Mathf.Abs(stick) > .45f)
        {
            adjusting = true;
            float y = Mathf.Clamp(TopY + stick*.25f*Time.unscaledDeltaTime,
                view.transform.position.y-.87f,view.transform.position.y-.32f);
            Align(new Vector3(WorldCenter.x,y,WorldCenter.z),transform.rotation);
            roomInfo.text = "Suelta la palanca para fijar la altura";
        }
        else if (adjusting)
        {
            adjusting = false;
            roomInfo.text = "Altura ajustada";
        }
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

    private async void ForgetSavedAnchor(string key)
    {
        string value = PlayerPrefs.GetString(key);
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.DeleteKey(key + ".w");
        PlayerPrefs.DeleteKey(key + ".d");
        PlayerPrefs.Save();
        if (!anchors || anchors.subsystem == null || !anchors.subsystem.running ||
            !System.Guid.TryParse(value, out var guid)) return;
        try { await anchors.TryEraseAnchorAsync(new AnchorId(guid)); }
        catch (System.Exception e) { if (this) Debug.LogWarning("[Ancla] Borrado: " + e.Message); }
    }

    private bool restoringAnchor;
    private float restoreDeadline;

    private void TickAnchorRestore()
    {
        if (!mixed || !headReady || triedRestore || !anchors || anchors.subsystem == null ||
            !anchors.subsystem.running || (scanMode && !seenPermission)) return;
        triedRestore = true;
        if (System.Guid.TryParse(PlayerPrefs.GetString(Saved), out var guid))
        {
            restoringAnchor = true;
            restoreDeadline = Time.unscaledTime + 10;
            Hint("Recuperando la posición guardada…", 10);
            Restore(new AnchorId(guid), generation, Saved);
        }
    }

    private void ReleaseAnchor(ARAnchor anchor)
    {
        if (anchor && anchors) anchors.TryRemoveAnchor(anchor);
    }

    private async void Restore(AnchorId id, int ticket, string key)
    {
        ARAnchor loadedAnchor = null;
        try
        {
            var loaded = await anchors.TryLoadAnchorAsync(id);
            loadedAnchor = loaded.value;
            if (!this || ticket != generation || !mixed || !loaded.status.IsSuccess() || !loadedAnchor) return;
            // A fresh anchor can be pending for a few frames while its space is localized.
            while (loadedAnchor && loadedAnchor.trackingState != TrackingState.Tracking &&
                   this && ticket == generation && Time.unscaledTime < restoreDeadline)
                await System.Threading.Tasks.Task.Yield();
            if (!this || ticket != generation || !loadedAnchor ||
                loadedAnchor.trackingState != TrackingState.Tracking) return;
            var t = loadedAnchor.transform;
            if (Vector3.Distance(t.position, view.transform.position) > 3 ||
                torchHand != null || maskHand != null || left.HeldPlate != null || right.HeldPlate != null) return;
            ReleaseAnchor(currentAnchor);
            currentAnchor = loadedAnchor;
            loadedAnchor = null;
            Align(t.position, t.rotation);
            centered = true;
            if (scanMode)
            {
                Vector2 size = new(PlayerPrefs.GetFloat(key + ".w"), PlayerPrefs.GetFloat(key + ".d"));
                if (size.x < .9f || size.y < .55f)
                {
                    Hint("Posición recuperada. A para medir el tablero", 8);
                    return;
                }
                CreateMeasuredSurface(size);
                pendingCapture = false;
                retryUntil = 0;
            }
            roomInfo.text = "Ancla recuperada · verifica la posición antes de usar";
            Hint(roomInfo.text, 8);
        }
        catch (System.Exception e) { if (this) Debug.LogWarning("[Ancla] " + e.Message); }
        finally
        {
            if (this)
            {
                ReleaseAnchor(loadedAnchor);
                if (ticket == generation)
                {
                    restoringAnchor = false;
                    if (!currentAnchor && scanMode && step == 0)
                        Hint("No se recuperó el ancla. X escanea / A mide una mesa", 12);
                }
            }
        }
    }

    private async void Save(int ticket)
    {
        ARAnchor created = null;
        string key = Saved;
        try
        {
            var result = await anchors.TryAddAnchorAsync(new Pose(WorldCenter, transform.rotation));
            created = result.value;
            if (!this || ticket != generation || !result.status.IsSuccess() || !created) return;
            float deadline = Time.unscaledTime + 8;
            while (this && ticket == generation && created &&
                   created.trackingState != TrackingState.Tracking && Time.unscaledTime < deadline)
                await System.Threading.Tasks.Task.Yield();
            if (!this || ticket != generation || !created) return;
            if (created.trackingState != TrackingState.Tracking)
            {
                Hint("No se localizó el ancla. La mesa sigue colocada en esta sesión", 8);
                return;
            }
            var saved = await anchors.TrySaveAnchorAsync(created);
            if (!this) return;
            if (!saved.status.IsSuccess())
            {
                Hint("Posición local activa. Quest no pudo guardar el ancla", 8);
                return;
            }
            if (ticket != generation || !mixed)
            {
                await anchors.TryEraseAnchorAsync(saved.value);
                return;
            }
            string old = PlayerPrefs.GetString(key);
            ReleaseAnchor(currentAnchor);
            currentAnchor = created;
            created = null;
            PlayerPrefs.SetString(key, saved.value.guid.ToString());
            PlayerPrefs.SetFloat(key + ".w", measuredSize.x);
            PlayerPrefs.SetFloat(key + ".d", measuredSize.y);
            PlayerPrefs.Save();
            Hint("Ancla guardada. Verifica su recuperación al reabrir", 6);
            if (System.Guid.TryParse(old, out var previous) && previous != saved.value.guid)
                await anchors.TryEraseAnchorAsync(new AnchorId(previous));
        }
        catch (System.Exception e)
        {
            if (this) { Debug.LogWarning("[Ancla] " + e.Message); Hint("No se guardó el ancla. La mesa sigue en esta sesión", 8); }
        }
        finally { if (this) ReleaseAnchor(created); }
    }
}
