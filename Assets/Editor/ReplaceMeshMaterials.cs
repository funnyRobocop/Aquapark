using UnityEngine;
using UnityEditor;
using System.IO;

public class ReplaceMeshMaterials
{
    private static readonly string meshesRoot = "Assets/ithappy/Platformer_2_Obstacles/Meshes";
    private static readonly string materialPath = "Assets/Project/Art/Materials/Color.mat";

    [MenuItem("Tools/Replace Mesh Materials in Obstacles")]
    private static void Replace()
    {
        var defaultMat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (defaultMat == null)
        {
            Debug.LogError($"Material not found at {materialPath}");
            return;
        }

        var meshFiles = Directory.GetFiles(meshesRoot, "*.fbx", SearchOption.AllDirectories);
        int processed = 0;

        foreach (var path in meshFiles)
        {
            var go = PrefabUtility.LoadPrefabContents(path);
            if (go == null) continue;

            bool changed = false;

            var renderers = go.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                // Replace all materials with default
                var newMats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < newMats.Length; i++)
                {
                    newMats[i] = defaultMat;
                }
                r.sharedMaterials = newMats;
                EditorUtility.SetDirty(r);
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(go, path);
                processed++;
            }

            PrefabUtility.UnloadPrefabContents(go);
        }

        Debug.Log($"Replaced materials in {processed} prefab(s) under {meshesRoot}");
    }
}
