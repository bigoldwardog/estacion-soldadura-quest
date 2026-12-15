using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TableChecks
{
    public static void VerifyAndBuild()
    {
        if (Application.isBatchMode) EditorSceneManager.OpenScene("Assets/Practica.unity");
        Verify();
        QuestBuild.Build();
    }

    [MenuItem("Soldadura/Verificar colisiones de mesa")]
    public static void Verify()
    {
        if (Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length > 0)
            throw new System.InvalidOperationException("Para ejecutar la prueba abre una escena vacía.");
        var q = Quaternion.Euler(0,37,0);
        var p = new Vector3(.4f,.83f,-1);
        var pose = WeldingPractice.EdgePose(p,q*Vector3.forward+Vector3.down,new Vector2(1.2f,.7f));
        if (Vector3.Distance(pose.position,p+q*Vector3.forward*.35f)>.001f || Quaternion.Angle(pose.rotation,q)>.1f)
            throw new System.Exception("Centro de mesa incorrecto");
        Debug.Log("[EnsayoMesa] Centro y orientación correctos");
        foreach (bool useBoundary in new[] {true,false})
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var physics = scene.GetPhysicsScene();
            var mode = Physics.simulationMode;
            var mesh = new Mesh();
            using var outline = new NativeArray<Vector2>(new[] {
                new Vector2(-.6f,-.35f),new Vector2(-.6f,.35f),
                new Vector2(.6f,.35f),new Vector2(.6f,-.35f)
            },Allocator.Temp);
            try
            {
                var top = new GameObject("Tablero");
                SceneManager.MoveGameObjectToScene(top,scene);
                top.transform.SetPositionAndRotation(new Vector3(1,.83f,-1),Quaternion.Euler(0,37,0));
                var collider = WeldingPractice.AddTableCollider(top,mesh,useBoundary ? outline : default,Vector2.zero,new Vector2(1.2f,.7f));
                if ((collider is MeshCollider) != useBoundary) throw new System.Exception("Tipo de colisión incorrecto");
                Rigidbody Drop(float x,Vector3 dimensions)
                {
                    var go = new GameObject("Prueba");
                    SceneManager.MoveGameObjectToScene(go,scene);
                    go.transform.SetPositionAndRotation(top.transform.TransformPoint(x,.2f,0),top.transform.rotation);
                    go.AddComponent<BoxCollider>().size = dimensions;
                    return go.AddComponent<Rigidbody>();
                }
                var plate = Drop(0,new Vector3(.56f,.024f,.29f));
                var tool = Drop(.44f,new Vector3(.06f,.1f,.19f));
                var outside = Drop(.8f,Vector3.one*.08f);
                Physics.simulationMode = SimulationMode.Script;
                Physics.SyncTransforms();
                for (int i=0;i<120;i++) physics.Simulate(.01f);
                Debug.Log($"[EnsayoMesa] {collider.GetType().Name} placa={plate.position.y:F3} objeto={tool.position.y:F3} fuera={outside.position.y:F3}");
                if (Mathf.Abs(plate.position.y-.842f)>.01f || Mathf.Abs(tool.position.y-.88f)>.01f || outside.position.y>.3f)
                    throw new System.Exception("Error en el apoyo o el límite del tablero");
            }
            finally
            {
                Physics.simulationMode = mode;
                EditorSceneManager.CloseScene(scene,true);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
