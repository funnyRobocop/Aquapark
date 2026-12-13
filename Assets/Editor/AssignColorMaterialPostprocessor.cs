using UnityEngine;
using UnityEditor;

public class AssignColorMaterialPostprocessor : AssetPostprocessor
{
    private const string TargetFolder = "Assets/ithappy/Platformer_2_Obstacles/Meshes";
    private const string ColorMatPath = "Assets/Project/Art/Materials/Color.mat";

    Material OnAssignMaterialModel(Material material, Renderer renderer)
    {
        // Only affect models inside the target folder (and its sub-folders)
        if (!assetPath.StartsWith(TargetFolder))
            return null;

        var color = AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
        return color;
    }
}
