#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// IMPORTANTE: este archivo tiene que estar dentro de una carpeta llamada "Editor"
// (por ejemplo Assets/_Project/Scripts/Editor/AddEmittersToWaves.cs). No va en el build.
public static class AddEmittersToWaves
{
    private const string EmitterPrefabName = "H_Emitter";
    private static readonly string[] WaveContainerNames = { "H_Wave_1", "H_Wave_2", "H_Wave_3" };

    [MenuItem("Tools/Boss/Agregar H_Emitter fijo a los puntos de H_Wave")]
    private static void AddEmitters()
    {
        GameObject emitterPrefab = FindEmitterPrefab();
        if (emitterPrefab == null)
        {
            Debug.LogError("No encontré un prefab llamado '" + EmitterPrefabName + "' en el proyecto.");
            return;
        }

        int added = 0;
        int skipped = 0;

        foreach (string containerName in WaveContainerNames)
        {
            GameObject container = GameObject.Find(containerName);
            if (container == null) continue;

            foreach (Transform point in container.transform)
            {
                // Si el punto ya tiene un emisor (algo con Animator), no se duplica
                if (point.GetComponentInChildren(typeof(Animator), true) != null)
                {
                    skipped++;
                    continue;
                }

                GameObject emitter = (GameObject)PrefabUtility.InstantiatePrefab(emitterPrefab, point);
                emitter.transform.localPosition = Vector3.zero;
                emitter.transform.localRotation = Quaternion.identity;

                Undo.RegisterCreatedObjectUndo(emitter, "Agregar H_Emitter");
                EditorSceneManager.MarkSceneDirty(point.gameObject.scene);
                added++;
            }
        }

        Debug.Log("H_Emitter agregados: " + added + " | puntos que ya tenían emisor: " + skipped);
    }

    private static GameObject FindEmitterPrefab()
    {
        string[] guids = AssetDatabase.FindAssets(EmitterPrefabName + " t:Prefab");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == EmitterPrefabName)
            {
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
        }
        return null;
    }
}
#endif