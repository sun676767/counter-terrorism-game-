using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public sealed class RaidModelImport : AssetPostprocessor
{
    bool IsRaidModel => assetPath.StartsWith("Assets/PhysicsRaid/Resources/RaidModels/");
    static readonly Dictionary<string,string> Palette = new()
    {
        {"Basalt","24333b"},{"Carbon","121d23"},{"Slate","50616b"},{"Steel","83989e"},
        {"Ivory","ded7bd"},{"Saffron","ef9045"},{"Lagoon","53cebf"},{"Uniform","425657"},
        {"Fabric","34474c"},{"Skin","b87c61"},{"DarkSkin","89503d"},{"Canvas","89958b"},
        {"Rescue","e8ad55"},{"Glass","29505a"},{"Leather","5e5148"},{"Nickel","b3bcba"}
    };

    void OnPreprocessModel()
    {
        if (!IsRaidModel) return;
        var importer = (ModelImporter)assetImporter;
        bool actor = assetPath.EndsWith("Warden.fbx") || assetPath.EndsWith("Evacuee.fbx");
        importer.animationType = actor ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        importer.importAnimation = actor;
        importer.addCollider = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.optimizeGameObjects = false;
    }

    void OnPreprocessAnimation()
    {
        if (!IsRaidModel) return;
        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        if (clips.Length == 0) return;
        ModelImporterClipAnimation Loop(string name, int start, int end) => new()
        {
            name = name, takeName = clips[0].takeName, firstFrame = start, lastFrame = end,
            loopTime = true, lockRootRotation = true, lockRootHeightY = true, lockRootPositionXZ = true
        };
        importer.clipAnimations = new[] { Loop("Idle", 0, 48), Loop("Walk", 48, 72) };
    }

    void OnPostprocessMaterial(Material material)
    {
        if (!IsRaidModel || !Palette.TryGetValue(material.name, out string hex)) return;
        material.shader = Shader.Find("Universal Render Pipeline/Lit");
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        material.SetColor("_BaseColor", color);
        bool metal = material.name == "Steel" || material.name == "Nickel";
        material.SetFloat("_Metallic", metal ? .62f : .04f);
        material.SetFloat("_Smoothness", metal || material.name == "Glass" ? .65f : .28f);
    }
}
