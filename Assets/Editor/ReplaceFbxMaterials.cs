// Assets/Editor/ReplaceFbxMaterials.cs
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class ReplaceFbxMaterials
{
    private static readonly string root = "Assets/ithappy/Platformer_2_Obstacles/Meshes";
    private static readonly string colorMatPath = "Assets/Project/Art/Materials/Color.mat";

    [MenuItem("Tools/Replace FBX Materials in Obstacles")]
    private static void Replace()
    {
        var colorMat = AssetDatabase.LoadAssetAtPath<Material>(colorMatPath);
        if (colorMat == null)
        {
            Debug.LogError($"Material not found: {colorMatPath}");
            return;
        }

        var fbxFiles = Directory.GetFiles(root, "*.fbx", SearchOption.AllDirectories);
        int changed = 0;
        int skipped = 0;

        foreach (var path in fbxFiles)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;

            // Load the model to discover its material names
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null) continue;

            var materialNames = new HashSet<string>();
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat != null)
                        materialNames.Add(mat.name);
                }
            }

            if (materialNames.Count == 0)
            {
                skipped++;
                continue;
            }

            // Remap every material in the model to the Colour material
            foreach (var name in materialNames)
            {
                importer.AddRemap(
                    new AssetImporter.SourceAssetIdentifier(typeof(Material), name),
                    colorMat);
            }

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.External;
            importer.SaveAndReimport();
            changed++;
        }

        Debug.Log($"Remapped {changed} fbx(s) to {colorMatPath}. Skipped {skipped} fbx(s) with no removable materials.");
    }
}
