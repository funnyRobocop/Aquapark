// Remaps materials of models inside Assets/ithappy/Battle_Stadium/Meshes
// to the matching project materials in Assets/Project/Art/Materials.
using UnityEngine;
using UnityEditor;

public class AssignBattleStadiumMaterialsPostprocessor : AssetPostprocessor
{
    private const string TargetFolder = "Assets/ithappy/Battle_Stadium/Meshes";
    private const string ColorMatPath = "Assets/Project/Art/Materials/Color.mat";
    private const string MetallMatPath = "Assets/Project/Art/Materials/Metall.mat";
    private const string EmissionMatPath = "Assets/Project/Art/Materials/Emission.mat";
    private const string GlassMatPath = "Assets/Project/Art/Materials/Glass.mat";

    Material OnAssignMaterialModel(Material material, Renderer renderer)
    {
        if (!assetPath.StartsWith(TargetFolder))
            return null;

        if (material == null)
            return null;

        switch (material.name.ToLowerInvariant())
        {
            case "color":
                return AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
            case "metal":
            case "metall":
            case "metall (metal)":
                return AssetDatabase.LoadAssetAtPath<Material>(MetallMatPath);
            case "emission":
                return AssetDatabase.LoadAssetAtPath<Material>(EmissionMatPath);
            case "glass":
                return AssetDatabase.LoadAssetAtPath<Material>(GlassMatPath);
            default:
                return null;
        }
    }
}
