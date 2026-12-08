using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using MisionBotanica.Core;
using MisionBotanica.UI;
using MisionBotanica.Level1;
using MisionBotanica.Level2;
using MisionBotanica.Level3;

namespace MisionBotanica.Editor
{
    [InitializeOnLoad]
    public static class MisionBotanicaBuilder
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string TilesFolder = "Assets/Art/Tiles";
        private const string PrefabsFolder = "Assets/Prefabs";

        static MisionBotanicaBuilder()
        {
            EditorApplication.delayCall += AutoSetupIfNeeded;
        }

        private static void AutoSetupIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            string splashPath = Path.Combine(ScenesFolder, SceneNames.Splash + ".unity");
            string seedPrefabPath = Path.Combine(PrefabsFolder, "SeedPlayer.prefab");
            if (!File.Exists(splashPath) || !File.Exists(seedPrefabPath))
            {
                BuildAllScenesInternal(showDialog: false);
            }
        }

        [MenuItem("Misión Botánica/Construir Todas las Escenas")]
        public static void BuildAllScenesMenu()
        {
            BuildAllScenesInternal(showDialog: true);
        }

        [MenuItem("Misión Botánica/Resetear Progreso Guardado (PlayerPrefs)")]
        public static void ClearSavedProgress()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[Misión Botánica] Progreso guardado (PlayerPrefs) reiniciado.");
        }

        private static void BuildAllScenesInternal(bool showDialog)
        {
            Directory.CreateDirectory(ScenesFolder);
            Directory.CreateDirectory(TilesFolder);
            Directory.CreateDirectory(PrefabsFolder);

            ConfigureSpriteImporters();
            ConfigureProjectAndWebGLSettings();

            // 1. Create real Tile assets (Assets/Art/Tiles/)
            Tile greyTile = CreateOrLoadTile("Tile_GroundGrey", "tile_ground_grey");
            Tile greenTile = CreateOrLoadTile("Tile_GroundGreen", "tile_ground_green");
            Tile dryPitTile = CreateOrLoadTile("Tile_DryPit", "dry_pit");

            // 2. Create real 2D Prefabs (Assets/Prefabs/)
            GameObject pfSeed = CreateOrUpdatePrefab("SeedPlayer", "seed_player", 0.88f, 20, true, 0.48f);
            GameObject pfPlant = CreateOrUpdatePrefab("PlantSprout", "plant_shooter", 1.10f, 16, true, 0.55f);
            GameObject pfWater = CreateOrUpdatePrefab("WaterDrop", "water_drop", 0.72f, 12, true, 0.50f);
            GameObject pfSun = CreateOrUpdatePrefab("SunRay", "sun_ray", 0.72f, 12, true, 0.50f);
            GameObject pfSoil = CreateOrUpdatePrefab("SoilClod", "soil_clod", 0.78f, 12, true, 0.50f);
            GameObject pfRock = CreateOrUpdatePrefab("RockObstacle", "rock_obstacle", 1.15f, 8, true, 0.44f);
            GameObject pfMushroom = CreateOrUpdatePrefab("BounceMushroom", "mushroom_bounce", 0.95f, 10, true, 0.45f);
            GameObject pfGoal = CreateOrUpdatePrefab("FertileHole", "fertile_hole", 1.10f, 9, false, 0f);
            GameObject pfSmog = CreateOrUpdatePrefab("DistractorSmog", "distractor_smog", 0.85f, 15, true, 0.50f);
            GameObject pfPlaga = CreateOrUpdatePrefab("DistractorPlaga", "distractor_plaga", 0.85f, 15, true, 0.50f);

            // 3. Build all 5 scenes with visible Tilemaps, Prefabs, and Managers
            string s0 = BuildSplashScene(greenTile);
            string s1 = BuildMainMenuScene(greenTile, pfSeed, pfPlant);
            string s2 = BuildLevel1Scene(greyTile, greenTile, dryPitTile, pfSeed, pfWater, pfSun, pfRock, pfMushroom, pfGoal);
            string s3 = BuildLevel2Scene(greenTile, pfPlant, pfWater, pfSun, pfSoil, pfSmog, pfPlaga);
            string s4 = BuildLevel3Scene(greenTile);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(s0, true),
                new EditorBuildSettingsScene(s1, true),
                new EditorBuildSettingsScene(s2, true),
                new EditorBuildSettingsScene(s3, true),
                new EditorBuildSettingsScene(s4, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(s2, OpenSceneMode.Single);

            Debug.Log("[Misión Botánica] ¡5 escenas, Tilemaps, Tiles y 10 Prefabs generados y registrados en Build Settings!");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Misión Botánica",
                    "Se generaron:\n• 3 Tile Assets (Assets/Art/Tiles/)\n• 10 Prefabs 2D (Assets/Prefabs/)\n• 5 Escenas con Grid + Tilemap y objetos visibles en Scene View\n• Build Settings y WebGL configurados.\n\nYa puedes inspeccionar las escenas o presionar Play ▶.",
                    "¡Excelente!"
                );
            }
        }

        // ---------------------------------------------------------------------
        // Scene Builders (with visible Tilemaps & Prefabs in Edit Mode)
        // ---------------------------------------------------------------------

        private static string BuildSplashScene(Tile greenTile)
        {
            Scene scene = CreateBaseScene<SplashController>("SplashManager", new Color(0.16f, 0.20f, 0.23f, 1f), new Vector3(0f, 0f, -10f));
            var preview = CreatePreviewRoot();

            var tilemap = CreateGridAndTilemap(preview.transform, "SplashTilemap", addCollider: false);
            FillTileRect(tilemap, -7, -4, 7, -4, greenTile);
            CreateVisualSprite(preview.transform, "LogoEmblem", "logo_mision_botanica", new Vector3(0f, 0.6f, 0f), 1.6f, 10);

            string path = ScenesFolder + "/" + SceneNames.Splash + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildMainMenuScene(Tile greenTile, GameObject pfSeed, GameObject pfPlant)
        {
            Scene scene = CreateBaseScene<MainMenuController>("MainMenuManager", new Color(0.22f, 0.26f, 0.29f, 1f), new Vector3(0f, 0f, -10f));
            var preview = CreatePreviewRoot();

            var tilemap = CreateGridAndTilemap(preview.transform, "MenuGroundTilemap", addCollider: false);
            FillTileRect(tilemap, -8, -4, 8, -4, greenTile);

            CreateVisualSprite(preview.transform, "MenuLogo", "logo_mision_botanica", new Vector3(-3.2f, 1.2f, 0f), 1.5f, 10);
            PlacePrefab(pfSeed, preview.transform, new Vector3(-5.2f, -3.5f, 0f));
            PlacePrefab(pfPlant, preview.transform, new Vector3(4.8f, -3.3f, 0f));
            CreateVisualSprite(preview.transform, "MenuBloomDecor", "puzzle_flower_bloom", new Vector3(3.2f, 1.1f, 0f), 1.15f, 10);

            string path = ScenesFolder + "/" + SceneNames.MainMenu + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildLevel1Scene(
            Tile greyTile, Tile greenTile, Tile dryPitTile,
            GameObject pfSeed, GameObject pfWater, GameObject pfSun,
            GameObject pfRock, GameObject pfMushroom, GameObject pfGoal)
        {
            Scene scene = CreateBaseScene<Level1Manager>("Level1Manager", new Color(0.27f, 0.30f, 0.34f, 1f), new Vector3(4f, 1.2f, -10f));
            var preview = CreatePreviewRoot();

            // Real Grid + Tilemap with TilemapCollider2D spanning all 4 guided zones!
            var tilemap = CreateGridAndTilemap(preview.transform, "Nivel1_GroundTilemap", addCollider: true);

            // Zone 1 & 2 grey planet ground (cells x = -4..24, y = -3..-2)
            FillTileRect(tilemap, -4, -3, 25, -2, greyTile);
            // Zone 3 & 4 fertile green ground & elevated platforms
            FillTileRect(tilemap, 26, -3, 44, -2, greenTile);
            FillTileRect(tilemap, 48, -2, 57, -1, greenTile); // Goal plateau
            // Elevated sunny platforms
            FillTileRect(tilemap, 15, 0, 18, 0, greenTile);
            FillTileRect(tilemap, 21, 1, 24, 1, greenTile);
            FillTileRect(tilemap, 30, 2, 33, 2, greenTile);
            FillTileRect(tilemap, 35, 3, 38, 3, greenTile);
            FillTileRect(tilemap, 40, 2, 43, 2, greenTile);
            FillTileRect(tilemap, 45, -1, 47, -1, greenTile);
            // Exceptional drought pit below final gap
            FillTileRect(tilemap, 48, -6, 56, -6, dryPitTile);

            // Organized Hierarchy groups with real Prefab instances
            var playerGroup = new GameObject("Player").transform;
            playerGroup.SetParent(preview.transform);
            PlacePrefab(pfSeed, playerGroup, new Vector3(-1.5f, -0.5f, 0f));

            var collectibles = new GameObject("Collectibles").transform;
            collectibles.SetParent(preview.transform);
            PlacePrefab(pfWater, collectibles, new Vector3(3.5f, -0.7f, 0f));
            PlacePrefab(pfWater, collectibles, new Vector3(7.0f, -0.7f, 0f));
            PlacePrefab(pfWater, collectibles, new Vector3(10.5f, -0.7f, 0f));
            PlacePrefab(pfWater, collectibles, new Vector3(39.8f, 3.8f, 0f));
            PlacePrefab(pfWater, collectibles, new Vector3(51.8f, 3.8f, 0f));
            PlacePrefab(pfSun, collectibles, new Vector3(16.8f, 1.2f, 0f));
            PlacePrefab(pfSun, collectibles, new Vector3(21.5f, 1.6f, 0f));
            PlacePrefab(pfSun, collectibles, new Vector3(28.5f, 2.8f, 0f));
            PlacePrefab(pfSun, collectibles, new Vector3(45.5f, 5.0f, 0f));

            var obstacles = new GameObject("ObstaclesAndMushrooms").transform;
            obstacles.SetParent(preview.transform);
            PlacePrefab(pfRock, obstacles, new Vector3(16.8f, -1.0f, 0f));
            PlacePrefab(pfRock, obstacles, new Vector3(25.8f, -1.0f, 0f));
            PlacePrefab(pfMushroom, obstacles, new Vector3(35.5f, -1.0f, 0f));
            PlacePrefab(pfMushroom, obstacles, new Vector3(43.5f, -1.0f, 0f));
            PlacePrefab(pfMushroom, obstacles, new Vector3(52.5f, -1.0f, 0f));

            var goalGroup = new GameObject("GoalZone").transform;
            goalGroup.SetParent(preview.transform);
            PlacePrefab(pfGoal, goalGroup, new Vector3(69.2f, -0.35f, 0f));

            string path = ScenesFolder + "/" + SceneNames.Level1 + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildLevel2Scene(
            Tile greenTile, GameObject pfPlant, GameObject pfWater, GameObject pfSun,
            GameObject pfSoil, GameObject pfSmog, GameObject pfPlaga)
        {
            Scene scene = CreateBaseScene<Level2Manager>("Level2Manager", new Color(0.24f, 0.27f, 0.30f, 1f), new Vector3(0f, 0f, -10f));
            var preview = CreatePreviewRoot();

            var tilemap = CreateGridAndTilemap(preview.transform, "Nivel2_ArenaTilemap", addCollider: true);
            FillTileRect(tilemap, -8, -4, 8, -4, greenTile);

            PlacePrefab(pfPlant, preview.transform, new Vector3(0f, -3.15f, 0f));

            var wavePreview = new GameObject("FallingElementsPreview").transform;
            wavePreview.SetParent(preview.transform);
            PlacePrefab(pfWater, wavePreview, new Vector3(-3.8f, 2.2f, 0f));
            PlacePrefab(pfSun, wavePreview, new Vector3(0.2f, 2.8f, 0f));
            PlacePrefab(pfSoil, wavePreview, new Vector3(3.9f, 2.0f, 0f));
            PlacePrefab(pfSmog, wavePreview, new Vector3(-2.0f, 0.4f, 0f));
            PlacePrefab(pfPlaga, wavePreview, new Vector3(2.3f, 0.6f, 0f));

            string path = ScenesFolder + "/" + SceneNames.Level2 + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildLevel3Scene(Tile greenTile)
        {
            Scene scene = CreateBaseScene<Level3Manager>("Level3Manager", new Color(0.22f, 0.26f, 0.30f, 1f), new Vector3(0f, 0f, -10f));
            var preview = CreatePreviewRoot();

            var tilemap = CreateGridAndTilemap(preview.transform, "Nivel3_GardenFrameTilemap", addCollider: false);
            FillTileRect(tilemap, -8, -4, 8, -4, greenTile);

            CreateVisualSprite(preview.transform, "PuzzleIllustrationPreview", "puzzle_scene_base", new Vector3(0f, 0.4f, 0f), 0.92f, 8);
            CreateVisualSprite(preview.transform, "BloomFinalePreview", "puzzle_flower_bloom", new Vector3(-0.14f, 2.28f, 0f), 0.85f, 12);

            string path = ScenesFolder + "/" + SceneNames.Level3 + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // ---------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------

        private static Scene CreateBaseScene<T>(string managerName, Color bgColor, Vector3 camPos) where T : Component
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = bgColor;
            camGo.transform.position = camPos;
            camGo.AddComponent<AudioListener>();

            var mgrGo = new GameObject(managerName);
            mgrGo.AddComponent<T>();

            return scene;
        }

        private static GameObject CreatePreviewRoot()
        {
            var go = new GameObject("SceneLayout_TilemapAndPrefabs");
            go.AddComponent<EditorScenePreview>();
            return go;
        }

        private static Tilemap CreateGridAndTilemap(Transform parent, string tilemapName, bool addCollider)
        {
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(parent, false);
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1.28f, 1.28f, 0f);

            var tmGo = new GameObject(tilemapName);
            tmGo.transform.SetParent(gridGo.transform, false);
            var tilemap = tmGo.AddComponent<Tilemap>();
            var renderer = tmGo.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = 2;

            if (addCollider)
            {
                tmGo.AddComponent<TilemapCollider2D>();
            }
            return tilemap;
        }

        private static void FillTileRect(Tilemap tilemap, int xMin, int yMin, int xMax, int yMax, Tile tile)
        {
            if (tilemap == null || tile == null) return;
            for (int x = xMin; x <= xMax; x++)
            {
                for (int y = yMin; y <= yMax; y++)
                {
                    tilemap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }
        }

        private static Tile CreateOrLoadTile(string tileAssetName, string spriteName)
        {
            string assetPath = TilesFolder + "/" + tileAssetName + ".asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, assetPath);
            }
            tile.sprite = LoadSpriteAsset(spriteName);
            tile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static GameObject CreateOrUpdatePrefab(string prefabName, string spriteName, float scale, int sortOrder, bool addCircleCollider, float radius)
        {
            string prefabPath = PrefabsFolder + "/" + prefabName + ".prefab";
            var temp = new GameObject(prefabName);
            temp.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = temp.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSpriteAsset(spriteName);
            sr.sortingOrder = sortOrder;

            if (addCircleCollider)
            {
                var col = temp.AddComponent<CircleCollider2D>();
                col.radius = radius;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void PlacePrefab(GameObject prefab, Transform parent, Vector3 pos)
        {
            if (prefab == null) return;
            var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance != null)
            {
                instance.transform.position = pos;
            }
        }

        private static void CreateVisualSprite(Transform parent, string name, string spriteName, Vector3 pos, float scale, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSpriteAsset(spriteName);
            sr.sortingOrder = sortOrder;
        }

        private static Sprite LoadSpriteAsset(string spriteName)
        {
            string path = "Assets/Resources/Sprites/" + spriteName + ".png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void ConfigureSpriteImporters()
        {
            string spritesPath = "Assets/Resources/Sprites";
            if (!Directory.Exists(spritesPath)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { spritesPath });
            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (Math.Abs(importer.spritePixelsPerUnit - 100f) > 0.1f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                bool isTile = assetPath.Contains("tile_ground") || assetPath.Contains("dry_pit");
                if (isTile && importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    changed = true;
                }

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void ConfigureProjectAndWebGLSettings()
        {
            PlayerSettings.companyName = "GerardoMV28";
            PlayerSettings.productName = "Mision Botanica";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.WebGL.decompressionFallback = true;
        }
    }
}
