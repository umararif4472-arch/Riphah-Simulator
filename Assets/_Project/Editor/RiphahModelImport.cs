using UnityEditor;
using UnityEngine;

namespace SmashKarts.Editor
{
    internal sealed class RiphahModelImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/_Project/Resources/Riphah/")) return;
            var model = (ModelImporter)assetImporter;
            bool collision = assetPath.EndsWith("/CampusCollision.fbx");
            model.bakeAxisConversion = true;
            model.preserveHierarchy = true;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.addCollider = false;
            model.importBlendShapes = false;
            model.meshCompression = ModelImporterMeshCompression.Off;
            model.isReadable = false;
            model.importNormals = collision ? ModelImporterNormals.None : ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.None;
            model.materialImportMode = collision
                ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
        }
    }
}
