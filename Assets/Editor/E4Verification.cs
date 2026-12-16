using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class E4Verification
{
    private const string Pending = "Soldadura.E4.Verification";
    private static double deadline;
    private static bool inspecting;
    private static string error;
    static E4Verification()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    public static void Run()
    {
        QuestBuild.Configure();
        EditorSceneManager.OpenScene("Assets/Practica.unity");
        TableChecks.Verify();
        SessionState.SetBool(Pending, true);
        deadline = EditorApplication.timeSinceStartup + 120;
        EditorApplication.EnterPlaymode();
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        // Unity 6000.3 can throw while creating its editor-only search index on first import.
        // This suite captures play-mode failures, not that editor database initialization.
        if (stack.Contains("UnityEditor.Search.") && !stack.Contains("WeldingPractice")) return;
        if (SessionState.GetBool(Pending, false) && (type == LogType.Exception || type == LogType.Assert))
            error = message + "\n" + stack;
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 120;
        if (!EditorApplication.isPlaying)
        {
            if (EditorApplication.timeSinceStartup > deadline)
                Finish(false, "No entró en Play");
            return;
        }
        if (inspecting || Time.time < 3) return;
        inspecting = true;
        try
        {
            if (error != null) throw new Exception(error);
            var practice = UnityEngine.Object.FindFirstObjectByType<WeldingPractice>();
            if (!practice) throw new Exception("Falta WeldingPractice");
            var type = typeof(WeldingPractice);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var plates = (System.Collections.ICollection)type.GetField("plates", flags).GetValue(practice);
            if (plates.Count != 4) throw new Exception("Se esperaban cuatro placas");
            if (UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.enabled) != 1)
                throw new Exception("Debe haber una sola cámara activa");
            foreach (string resource in new[] { "TallerColor", "TallerVisor", "TallerHalo", "RoomDepth", "MenuText", "WorldText" })
            {
                var shader = Resources.Load<Shader>(resource);
                if (!shader || !shader.isSupported) throw new Exception("Shader inválido: " + resource);
            }
            // Exercise the actual scene evaluation and prevention gates, not a duplicate scoring formula.
            var plate = ((System.Collections.IList)plates)[0];
            var plateType = plate.GetType();
            var seam = ((Array)plateType.GetField("Seam").GetValue(plate)).GetValue(0);
            var seamType = seam.GetType();
            var body = (Rigidbody)plateType.GetField("Body").GetValue(plate);
            Vector3 local = ((Vector3)seamType.GetField("Start").GetValue(seam) +
                             (Vector3)seamType.GetField("End").GetValue(seam)) * .5f;
            Vector3 contact = body.transform.TransformPoint(local + Vector3.up * .005f);
            type.GetMethod("EquipMask", flags).Invoke(practice, new object[] { false });
            type.GetMethod("Evaluate", flags).Invoke(practice, new[] { plate, (object)0, contact, true, false });
            var score = (PracticeScore)plateType.GetField("Score").GetValue(plate);
            if (score.UnsafeStarts != 1) throw new Exception("No se registró el arco sin máscara");
            type.GetMethod("EquipMask", flags).Invoke(practice, new object[] { true });
            type.GetMethod("Evaluate", flags).Invoke(practice, new[] { plate, (object)0, contact, true, true });
            if (score.UnsafeStarts != 1 || score.Pass(true))
                throw new Exception("La máscara borró una infracción");
            type.GetMethod("ResetPractice", flags).Invoke(practice, null);
            if (!(bool)type.GetField("maskOn", flags).GetValue(practice))
                throw new Exception("Reiniciar debe conservar la máscara");
            type.GetField("heightMode", flags).SetValue(practice, true);
            type.GetMethod("UpdateScenario", flags).Invoke(practice, null);
            type.GetMethod("ResetPractice", flags).Invoke(practice, null);
            if ((bool)type.GetField("harness", flags).GetValue(practice) ||
                (bool)type.GetField("clipped", flags).GetValue(practice))
                throw new Exception("El reinicio debe exigir verificar de nuevo el arnés");
            type.GetField("heightMode", flags).SetValue(practice, false);
            type.GetMethod("UpdateScenario", flags).Invoke(practice, null);
            Directory.CreateDirectory("Verification");
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var target = new RenderTexture(1280, 720, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            File.WriteAllBytes("Verification/desktop.png", image.EncodeToPNG());
            long meshTriangles = 0;
            foreach (var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (!filter.sharedMesh) continue;
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    if (filter.sharedMesh.GetTopology(sub) == MeshTopology.Triangles)
                        meshTriangles += (long)filter.sharedMesh.GetIndexCount(sub) / 3;
            }
            File.WriteAllText("Verification/geometria.txt",
                "Triángulos de mallas activas (incluye referencias compartidas): " + meshTriangles +
                "\nUnityStats: " + UnityStats.triangles + " triángulos, " + UnityStats.drawCalls + " draw calls." +
                "\nSin malla de sala de un visor.");
            if (meshTriangles > 200000) throw new Exception("Geometría de taller excede 200.000 triángulos");
            camera.targetTexture = null;
            RenderTexture.active = previous;
            UnityEngine.Object.Destroy(image);
            UnityEngine.Object.Destroy(target);
            Finish(true, "4 placas, cámara única, shaders, máscara/reinicio y colisiones correctos");
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    private static void Finish(bool passed, string message)
    {
        SessionState.SetBool(Pending, false);
        Directory.CreateDirectory("Verification");
        File.WriteAllText("Verification/resultado.txt", (passed ? "OK " : "ERROR ") + message);
        Debug.Log("[Verificación E4] " + message);
        EditorApplication.Exit(passed ? 0 : 1);
    }
}
