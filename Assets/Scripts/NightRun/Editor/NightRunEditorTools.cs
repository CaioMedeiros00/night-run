using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightRun.EditorTools
{
    /// <summary>
    /// Editor-only helpers (this file is in an "Editor" folder, so it is left out of the game build).
    ///
    /// 1. Every PNG under Assets/Resources/NightRun is imported as crisp pixel art:
    ///    Sprite, Point filter, no compression, 96 Pixels Per Unit (one 96 px tile from the 6x exports = 1 unit),
    ///    with a pivot suited to its job (feet for the runner, top-left for tiles, and so on).
    /// 2. Menu NIGHT RUN > Add Game To Scene: creates the GameObject that runs the game.
    /// 3. Menu NIGHT RUN > Reimport Art: re-applies the settings if anything looks blurry or the wrong size.
    /// </summary>
    public class NightRunSpriteImporter : AssetPostprocessor
    {
        const string ArtRoot = "Assets/Resources/NightRun/";

        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(ArtRoot)) return;

            var importer = (TextureImporter)assetImporter;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = 96f;
            settings.spriteAlignment = (int)PivotFor(path);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.filterMode = FilterMode.Point;   // keep pixels sharp
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);

            importer.textureCompression = TextureImporterCompression.Uncompressed;   // no colour banding
            importer.maxTextureSize = 2048;
        }

        static SpriteAlignment PivotFor(string path)
        {
            if (path.Contains("/Tiles/")) return SpriteAlignment.TopLeft;              // tile grid placement
            if (path.Contains("/Character/")) return SpriteAlignment.BottomCenter;     // runner's feet
            if (path.Contains("Goal Flag")) return SpriteAlignment.BottomCenter;
            if (path.Contains("/Obstacles/"))
            {
                // 0-2 sit on the roof; 3-4 (drone) and 5 (searchlight) share a centre so the beam lines up.
                bool groundProp = path.EndsWith("_0.png") || path.EndsWith("_1.png") || path.EndsWith("_2.png");
                return groundProp ? SpriteAlignment.BottomCenter : SpriteAlignment.Center;
            }
            return SpriteAlignment.Center;
        }

        [MenuItem("NIGHT RUN/Reimport Art")]
        static void ReimportArt()
        {
            AssetDatabase.ImportAsset("Assets/Resources/NightRun",
                ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[NIGHT RUN] Art reimported with pixel-art settings.");
        }

        [MenuItem("NIGHT RUN/Add Game To Scene")]
        static void AddGameToScene()
        {
            var existing = Object.FindAnyObjectByType<NightRunGame>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("[NIGHT RUN] The scene already has a NIGHT RUN Game object (selected it).");
                return;
            }

            var go = new GameObject("NIGHT RUN Game");
            go.AddComponent<NightRunGame>();
            Undo.RegisterCreatedObjectUndo(go, "Add NIGHT RUN Game");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[NIGHT RUN] Added. Save the scene (Ctrl+S) and press Play.");
        }
    }
}
