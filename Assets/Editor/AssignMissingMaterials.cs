// Assets/Editor/AssignMissingMaterials.cs
using UnityEngine;
using UnityEditor;
using System.IO;

public class AssignMissingMaterials
{
    private static readonly string prefabRoot = "Assets/ithappy/Platformer_2_Obstacles/Prefabs";
    private static readonly string defaultMaterialPath = "Assets/Project/Art/Materials/Color.mat";

    [MenuItem("Tools/Assign Missing Materials")]
    private static void Assign()
    {
        var defaultMat = AssetDatabase.LoadAssetAtPath<Material>(defaultMaterialPath);
        if (defaultMat == null)
        {
            Debug.LogError($"Default material not found at {defaultMaterialPath}");
            return;
        }

        var prefabFiles = Directory.GetFiles(prefabRoot, "*.prefab", SearchOption.AllDirectories);
        int processed = 0;

        foreach (var path in prefabFiles)
        {
            var go = PrefabUtility.LoadPrefabContents(path);
            if (go == null) continue;

            bool changed = false;

            // 1. Проставить материал и обновить объект
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    if (r.sharedMaterials[i] == null)
                    {
                        r.sharedMaterials[i] = defaultMat;
                        r.sharedMaterial = defaultMat; // force editor refresh
                        EditorUtility.SetDirty(r);
                        changed = true;
                    }
                }
            }

            // 2. Удалить отсутствующие скрипты
            var components = go.GetComponents<Component>();
            foreach (var comp in components)
            {
                if (comp.GetType() == null)
                {
                    Object.DestroyImmediate(comp);
                    changed = true;
                }
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(go, path);
                processed++;
            }

            PrefabUtility.UnloadPrefabContents(go);
        }

        Debug.Log($"Processed {processed} prefab(s) – missing materials set and missing scripts removed.");
    }
}