using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

//Menu: Herramientas > Hornear NavMesh Fuerte
//Hornea el NavMesh de la base enemiga (el objeto "Fuerte" y sus alrededores) para que los enemigos
//puedan patrullar. Los enemigos se ocultan durante el horneado para que sus colliders no dejen huecos.
public static class HornearNavMeshFuerte
{
    const string SurfaceName = "NavMeshFuerte";
    //Zona horneada alrededor del centro del fuerte (ancho, alto, largo)
    static readonly Vector3 VolumeSize = new Vector3(90f, 40f, 90f);

    [MenuItem("Herramientas/Hornear NavMesh Fuerte")]
    public static void Hornear()
    {
        GameObject fort = GameObject.Find("Fuerte");
        if (fort == null)
        {
            Debug.LogError("No hay ningun objeto llamado 'Fuerte' en la escena");
            return;
        }

        //Objeto con el NavMeshSurface, centrado en el fuerte
        GameObject holder = GameObject.Find(SurfaceName);
        if (holder == null)
        {
            holder = new GameObject(SurfaceName);
            Undo.RegisterCreatedObjectUndo(holder, "NavMesh Fuerte");
            holder.transform.position = FortCenter(fort);
        }
        NavMeshSurface surface = holder.GetComponent<NavMeshSurface>();
        if (surface == null) surface = holder.AddComponent<NavMeshSurface>();

        surface.collectObjects = CollectObjects.Volume;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.center = Vector3.zero;
        surface.size = VolumeSize;

        //Oculta los enemigos mientras se hornea
        var hidden = new List<GameObject>();
        foreach (EnemyController enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
        {
            if (!enemy.gameObject.activeSelf) continue;
            enemy.gameObject.SetActive(false);
            hidden.Add(enemy.gameObject);
        }

        try
        {
            surface.BuildNavMesh();
        }
        finally
        {
            foreach (GameObject go in hidden) go.SetActive(true);
        }

        //Guarda el NavMesh como asset junto a la escena
        var scene = holder.scene;
        string folder = System.IO.Path.ChangeExtension(scene.path, null);
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(scene.path), System.IO.Path.GetFileName(folder));
        }
        string assetPath = folder + "/NavMesh-Fuerte.asset";
        if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null) AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
        AssetDatabase.SaveAssets();

        EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("NavMesh del fuerte horneado en " + assetPath);
    }

    static Vector3 FortCenter(GameObject fort)
    {
        var bounds = new Bounds(fort.transform.position, Vector3.zero);
        foreach (Renderer r in fort.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        return new Vector3(bounds.center.x, fort.transform.position.y, bounds.center.z);
    }
}
