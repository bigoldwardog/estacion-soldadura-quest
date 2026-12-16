using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class WeldingPractice
{
    private const float TableHeight = .98f;
    private const float PlateThickness = .024f;
    private const float PlateSurface = PlateThickness / 2;
    private static readonly Vector3 WorkPosition = new(0, TableHeight + PlateSurface, .68f);
    private static readonly Color Unwelded = new(.32f, .68f, .65f);
    private static readonly Color Welded = new(.94f, .60f, .28f);
    private readonly List<Plate> plates = new(4);

    private sealed class Plate
    {
        public string Name;
        public Rigidbody Body;
        public BoxCollider GripBounds;
        public Vector3 HomePosition;
        public Quaternion HomeRotation;
        public SeamPiece[] Seam;
        public Hand HeldBy;
        public int Count;
        public bool Exported;
        public PracticeScore Score = new();
    }

    private sealed class SeamPiece
    {
        public Vector3 Start, End;
        public Renderer Marker;
        public float Length, DistanceAlongPath;
        public bool Welded;

        public Vector3 ClosestPoint(Vector3 point)
        {
            Vector3 delta = End - Start;
            return Start + delta * Mathf.Clamp01(Vector3.Dot(point - Start, delta) / delta.sqrMagnitude);
        }
    }

    private void BuildPlates(Color steel, Color groove, Color frame)
    {
        CreatePlate("Recta", WorkPosition, Quaternion.identity, steel, groove,
            new(-.23f, 0), new(.23f, 0));

        const float rackX = 1.02f;
        const float rackZ = 1.21f;
        Cube("Soporte de placas", new Vector3(rackX, .86f, rackZ + .105f),
            new Vector3(.61f, 1.72f, .075f), frame, solid: true);
        for (int i = 0; i < 3; i++)
            Cube("Repisa", new Vector3(rackX, .69f + .33f * i, rackZ + .035f),
                new Vector3(.63f, .032f, .25f), frame, solid: true);
        Label("PLACAS DE PRÁCTICA", new Vector3(rackX, 1.76f, rackZ + .06f), .027f, Mint);

        Quaternion upright = Quaternion.Euler(-82, 0, 0);
        CreatePlate("Ángulo", new Vector3(rackX, .86f, rackZ), upright, steel, groove,
            new(-.22f, -.08f), new(.07f, -.08f), new(.21f, .09f));
        CreatePlate("Zigzag", new Vector3(rackX, 1.19f, rackZ), upright, steel, groove,
            new(-.23f, -.07f), new(-.12f, .07f), new(0, -.07f), new(.12f, .07f), new(.23f, -.07f));
        CreatePlate("Arco", new Vector3(rackX, 1.52f, rackZ), upright, steel, groove,
            new(-.22f, -.07f), new(-.16f, .012f), new(-.09f, .063f), new(0, .08f),
            new(.09f, .063f), new(.16f, .012f), new(.22f, -.07f));

        displayedPlate = plates[0];
    }

    private void CreatePlate(string name, Vector3 position, Quaternion rotation, Color steel, Color groove,
        params Vector2[] path)
    {
        var root = new GameObject("Placa · " + name);
        root.transform.SetParent(transform, false);
        root.transform.SetPositionAndRotation(position, rotation);
        var surface = Cube("Acero", Vector3.zero, new Vector3(.56f, PlateThickness, .29f), steel, root.transform, solid: true);
        var body = root.AddComponent<Rigidbody>();
        body.mass = .7f;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var pieces = new List<SeamPiece>();
        float alongPath = 0;
        for (int i = 1; i < path.Length; i++)
        {
            Vector3 start = new(path[i - 1].x, PlateSurface, path[i - 1].y);
            Vector3 end = new(path[i].x, PlateSurface, path[i].y);
            Vector3 delta = end - start;
            Quaternion angle = Quaternion.LookRotation(delta);
            float length = delta.magnitude;
            var track = Cube("Ranura", (start + end) * .5f + Vector3.up * .001f,
                new Vector3(.009f, .002f, length), groove, root.transform);
            track.transform.localRotation = angle;

            int divisions = Mathf.CeilToInt(length / .015f);
            for (int j = 0; j < divisions; j++)
            {
                Vector3 a = Vector3.Lerp(start, end, (float)j / divisions);
                Vector3 b = Vector3.Lerp(start, end, (float)(j + 1) / divisions);
                float pieceLength = length / divisions;
                var bead = Cube("Cordón", (a + b) * .5f + Vector3.up * .003f,
                    new Vector3(.005f, .004f, pieceLength), Unwelded, root.transform);
                bead.transform.localRotation = angle;
                pieces.Add(new SeamPiece { Start = a, End = b, Marker = bead.GetComponent<Renderer>(), Length = pieceLength, DistanceAlongPath = alongPath });
                alongPath += pieceLength;
            }
        }

        plates.Add(new Plate
        {
            Name = name, Body = body, GripBounds = surface.GetComponent<BoxCollider>(),
            HomePosition = position, HomeRotation = rotation, Seam = pieces.ToArray()
        });
    }

    private static void UpdateThrowVelocity(Hand hand, Vector3 position)
    {
        float delta = Time.unscaledDeltaTime;
        if (hand.HadTracking && delta > .001f && delta < .10f)
        {
            Vector3 velocity = Vector3.ClampMagnitude((position - hand.LastPosition) / delta, 6f);
            hand.ThrowVelocity = Vector3.Lerp(hand.ThrowVelocity, velocity, 1 - Mathf.Exp(-delta * 24f));
        }
        else
            hand.ThrowVelocity = Vector3.zero;

        hand.LastPosition = position;
        hand.HadTracking = true;
    }

    private void TryGrabPlate(Hand hand, Transform controller)
    {
        Plate nearest = null;
        float best = .13f * .13f;
        foreach (Plate plate in plates)
        {
            if (plate.HeldBy != null)
                continue;
            Vector3 nearPoint = plate.GripBounds.ClosestPoint(controller.position);
            float distance = (nearPoint - controller.position).sqrMagnitude;
            if (distance < best)
            {
                nearest = plate;
                best = distance;
            }
        }

        if (nearest == null)
            return;
        var body = nearest.Body;
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
        }
        hand.GripOffset = controller.InverseTransformPoint(body.transform.position);
        hand.GripRotation = Quaternion.Inverse(controller.rotation) * body.transform.rotation;
        nearest.HeldBy = hand;
        hand.HeldPlate = nearest;
        Pulse(hand);
        displayedPlate = nearest;
    }

    private void UpdateHeldPlate(Hand hand, Transform controller, bool grip)
    {
        if (hand.HeldPlate == null)
            return;
        hand.HeldPlate.Body.transform.SetPositionAndRotation(controller.TransformPoint(hand.GripOffset),
            controller.rotation * hand.GripRotation);
        if (!grip)
            ReleasePlate(hand, hand.ThrowVelocity);
    }

    private void ReleasePlate(Hand hand, Vector3 velocity)
    {
        if (hand.HeldPlate == null)
            return;
        Plate plate = hand.HeldPlate;
        hand.HeldPlate = null;
        plate.HeldBy = null;

        var body = plate.Body;
        var position = body.transform.position;
        if (velocity.sqrMagnitude < .65f * .65f && IsOverTable(position) &&
            position.y > TopY - .07f && position.y < TopY + .17f &&
            Vector3.Dot(body.transform.up, Vector3.up) > .62f)
        {
            position.y = TopY + PlateSurface + .008f;
            body.transform.SetPositionAndRotation(position, Quaternion.Euler(0, body.transform.eulerAngles.y, 0));
            velocity = Vector3.zero;
        }

        body.isKinematic = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.linearVelocity = velocity;
    }

    private float TopY => transform.position.y + TableHeight;

    private bool IsOverTable(Vector3 point)
    {
        if (PhysicalTable) return Supports(point);
        point = transform.InverseTransformPoint(point);
        return Mathf.Abs(point.x) <= .74f && Mathf.Abs(point.z - .76f) <= .39f;
    }

    private Plate FindContact(Vector3 point, out int segment, out Vector3 origin)
    {
        segment = -1;
        origin = Vector3.zero;
        if (float.IsInfinity(point.x))
            return null;
        Plate target = null;
        float best = .029f * .029f;
        foreach (Plate plate in plates)
        {
            Transform surface = plate.Body.transform;
            if (plate.HeldBy != null || !IsOverTable(surface.position) ||
                Mathf.Abs(surface.position.y - (TopY + PlateSurface)) > .038f ||
                Vector3.Dot(surface.up, Vector3.up) < .90f)
                continue;
            Vector3 local = surface.InverseTransformPoint(point);
            if (Mathf.Abs(local.y - PlateSurface) > .047f || Mathf.Abs(local.x) > .30f || Mathf.Abs(local.z) > .17f)
                continue;
            local.y = PlateSurface;
            for (int i = 0; i < plate.Seam.Length; i++)
            {
                Vector3 projected = plate.Seam[i].ClosestPoint(local);
                float distance = (projected - local).sqrMagnitude;
                if (distance >= best)
                    continue;
                segment = i;
                best = distance;
                target = plate;
                origin = surface.TransformPoint(projected + Vector3.up * .011f);
            }
        }
        return target;
    }

    private void MarkWeld(Plate plate, int segment)
    {
        bool adjacent = plate == previousPlate && Mathf.Abs(previousSegment - segment) <= 3;
        int start = adjacent ? Mathf.Min(previousSegment, segment) : segment;
        int end = adjacent ? Mathf.Max(previousSegment, segment) : segment;
        for (int i = start; i <= end; i++)
        {
            SeamPiece piece = plate.Seam[i];
            if (piece.Welded)
                continue;
            piece.Welded = true;
            PaintPiece(piece);
            plate.Count++;
        }
        previousPlate = plate;
        previousSegment = segment;
    }

    private void PaintPiece(SeamPiece piece)
    {
        piece.Marker.sharedMaterial = Paint(piece.Welded ? Welded : Unwelded);
        piece.Marker.transform.localScale = piece.Welded
            ? new Vector3(.010f, .008f, piece.Length + .001f)
            : new Vector3(.005f, .004f, piece.Length);
    }

    private static void PlacePlate(Plate plate, Vector3 position, Quaternion rotation)
    {
        if (plate.HeldBy != null)
            plate.HeldBy.HeldPlate = null;
        plate.HeldBy = null;
        if (!plate.Body.isKinematic)
        {
            plate.Body.linearVelocity = Vector3.zero;
            plate.Body.angularVelocity = Vector3.zero;
            plate.Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            plate.Body.isKinematic = true;
        }
        plate.Body.transform.SetLocalPositionAndRotation(position, rotation);
    }

    private void RecoverLostPlates()
    {
        foreach (Plate plate in plates)
            if (plate.HeldBy == null && plate.Body.position.y < TopY - .65f)
                PlacePlate(plate, plate == plates[0] ? new Vector3(1.02f, .47f, 1.21f) : plate.HomePosition,
                    plate == plates[0] ? Quaternion.Euler(-82, 0, 0) : plate.HomeRotation);
    }

    private void SelectDesktopPlate(Keyboard keyboard)
    {
        if (keyboard == null)
            return;
        int index = keyboard.digit1Key.wasPressedThisFrame ? 0 :
            keyboard.digit2Key.wasPressedThisFrame ? 1 :
            keyboard.digit3Key.wasPressedThisFrame ? 2 :
            keyboard.digit4Key.wasPressedThisFrame ? 3 : -1;
        if (index < 0 || plates[index] == displayedPlate)
            return;
        foreach (Plate plate in plates)
            PlacePlate(plate, plate == plates[0] ? new Vector3(-1.02f, .60f, 1.21f) : plate.HomePosition, plate.HomeRotation);
        displayedPlate = plates[index];
        PlacePlate(displayedPlate, WorkPosition, Quaternion.identity);
        previousPlate = null;
        previousSegment = -1;
    }

    private void ResetPractice()
    {
        if (torchHand == null) PlaceTorchOnTable();
        if (!maskOn && maskHand == null) ReturnMask();
        requireRelease = true;
        harness = clipped = blocked = false;
        unprotected = 0;
        UpdateScenario();
        unsafePlate = null;
        activePlate = null;
        nextReport = 0;
        previousPlate = null;
        previousSegment = -1;
        foreach (Plate plate in plates)
        {
            plate.Count = 0;
            plate.Exported = false;
            plate.Score = new PracticeScore();
            foreach (SeamPiece piece in plate.Seam)
            {
                piece.Welded = false;
                PaintPiece(piece);
            }
            PlacePlate(plate, plate.HomePosition, plate.HomeRotation);
        }
        displayedPlate = plates[0];
        if (PhysicalTable) PrepareTable();
    }
}
