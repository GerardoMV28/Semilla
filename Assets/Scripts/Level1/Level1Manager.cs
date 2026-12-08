using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;
using MisionBotanica.UI;

namespace MisionBotanica.Level1
{
    /// <summary>
    /// Level 1 - Exploración:
    /// Interactive in-world tutorial that reacts to real player actions (floating seed prompt,
    /// bouncing objective arrows, live key badges), 4 guided step-by-step missions,
    /// water & sun collectibles with floating +score feedback & sound, high margin of error,
    /// and all 4 required states (Playing, Paused, LevelComplete, GameOver).
    /// </summary>
    public class Level1Manager : MonoBehaviour
    {
        private GameState state = GameState.Playing;
        private LevelModalController modals;
        private SeedPlayerController player;
        private Camera mainCam;

        // Interactive in-world tutorial helpers
        private TextMesh seedFloatingHint;
        private Transform objectiveArrow;
        private TextMesh objectiveArrowText;
        private Transform firstRockTransform;
        private Transform firstMushroomTransform;
        private Transform fertileGoalTransform;
        private readonly List<CollectibleItem> activeCollectibles = new List<CollectibleItem>();

        // Progress & mission tracking
        private int score;
        private float elapsedSeconds;
        private int waterCount;
        private int sunCount;
        private const int TargetWater = 5;
        private const int TargetSun = 4;

        private bool movedDone;
        private bool jumpedDone;
        private bool waterMissionDone;
        private bool sunMissionDone;
        private bool bouncedDone;

        // HUD elements
        private Text hudScoreText;
        private Text hudWaterText;
        private Text hudSunText;
        private Text hudTimeText;
        private Text missionStepHeader;
        private Image missionProgressFill;
        private Text missionChecklistText;
        private Text tutorialBannerText;
        private Image keyMoveBadge;
        private Image keyJumpBadge;
        private Text keyMoveLabel;
        private Text keyJumpLabel;

        // On-screen multi-touch controls for mobile & tablets
        private TouchHoldButton touchLeftBtn;
        private TouchHoldButton touchRightBtn;
        private TouchHoldButton touchJumpBtn;

        // Colors for world progression (grey -> spring sage)
        private readonly Color skyStart = new Color(0.27f, 0.30f, 0.34f, 1f);
        private readonly Color skyVibrant = new Color(0.35f, 0.58f, 0.49f, 1f);

        private void Start()
        {
            Time.timeScale = 1f;
            SaveSystem.MarkGameStarted();
            AudioManager.EnsureInstance().PlayMusic("bgm_level1");

            SetupCamera();
            BuildWorld();
            BuildHUDAndModals();
            UpdateHUD();
            SetBanner("PASO 1: Presiona [A]/[D] o [←]/[→] para rodar y recoge 3 gotas de agua.");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (state == GameState.Playing) PauseGame();
                else if (state == GameState.Paused) ResumeGame();
            }

            if (state == GameState.Playing)
            {
                elapsedSeconds += Time.deltaTime;
                if (hudTimeText != null)
                    hudTimeText.text = "Tiempo: " + UIFactory.FormatTime(elapsedSeconds);

                if (player != null)
                {
                    float touchDir = 0f;
                    if (touchLeftBtn != null && touchLeftBtn.IsPressed) touchDir -= 1f;
                    if (touchRightBtn != null && touchRightBtn.IsPressed) touchDir += 1f;
                    player.SetTouchHorizontal(touchDir);
                }

                UpdateInWorldTutorialGuides();
            }

            // Smooth camera follow
            if (mainCam != null && player != null)
            {
                Vector3 desired = new Vector3(
                    Mathf.Clamp(player.transform.position.x + 2.2f, 2f, 66f),
                    Mathf.Clamp(player.transform.position.y + 1.4f, 0.5f, 8.2f),
                    -10f
                );
                mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, desired, Time.deltaTime * 5.5f);

                float worldProgress = Mathf.Clamp01((waterCount + sunCount) / (float)(TargetWater + TargetSun));
                mainCam.backgroundColor = Color.Lerp(mainCam.backgroundColor, Color.Lerp(skyStart, skyVibrant, worldProgress), Time.deltaTime * 2f);
            }
        }

        private void UpdateInWorldTutorialGuides()
        {
            if (player == null) return;

            // Keep floating seed prompt upright right above the seed
            if (seedFloatingHint != null)
            {
                seedFloatingHint.transform.position = player.transform.position + Vector3.up * 1.15f;

                if (!movedDone)
                {
                    seedFloatingHint.text = "[ ← → / A D ] ¡Muévete!";
                    seedFloatingHint.color = UIFactory.YellowAccent;
                }
                else if (waterCount < 3)
                {
                    seedFloatingHint.text = "Recoge agua (" + waterCount + "/3)";
                    seedFloatingHint.color = UIFactory.BlueAccent;
                }
                else if (!jumpedDone)
                {
                    seedFloatingHint.text = "[ ESPACIO ] ¡Salta!";
                    seedFloatingHint.color = UIFactory.YellowAccent;
                }
                else if (sunCount < TargetSun)
                {
                    seedFloatingHint.text = "Junta rayos de sol (" + sunCount + "/" + TargetSun + ")";
                    seedFloatingHint.color = UIFactory.YellowAccent;
                }
                else if (!bouncedDone)
                {
                    seedFloatingHint.text = "¡Pisa el hongo elástico!";
                    seedFloatingHint.color = UIFactory.GreenBright;
                }
                else
                {
                    seedFloatingHint.text = "¡Ve al Hoyo Fértil →";
                    seedFloatingHint.color = UIFactory.GreenBright;
                }
            }

            // Bouncing golden arrow pointing at the current active mission target
            if (objectiveArrow != null)
            {
                Vector3? targetPos = GetNextTutorialTargetPosition();
                if (targetPos.HasValue)
                {
                    objectiveArrow.gameObject.SetActive(true);
                    float bob = Mathf.Sin(Time.time * 5.2f) * 0.22f;
                    objectiveArrow.position = targetPos.Value + new Vector3(0f, 1.35f + bob, 0f);
                }
                else
                {
                    objectiveArrow.gameObject.SetActive(false);
                }
            }
        }

        private Vector3? GetNextTutorialTargetPosition()
        {
            if (waterCount < 3)
            {
                var water = FindNearestCollectible(CollectibleType.Water);
                if (water != null)
                {
                    if (objectiveArrowText != null) objectiveArrowText.text = "▼ AGUA";
                    return water.transform.position;
                }
            }

            if (!jumpedDone && firstRockTransform != null)
            {
                if (objectiveArrowText != null) objectiveArrowText.text = "▼ SALTA AQUÍ";
                return firstRockTransform.position + Vector3.up * 0.4f;
            }

            if (sunCount < TargetSun)
            {
                var sun = FindNearestCollectible(CollectibleType.Sun);
                if (sun != null)
                {
                    if (objectiveArrowText != null) objectiveArrowText.text = "▼ SOL";
                    return sun.transform.position;
                }
            }

            if (!bouncedDone && firstMushroomTransform != null)
            {
                if (objectiveArrowText != null) objectiveArrowText.text = "▼ REBOTA";
                return firstMushroomTransform.position;
            }

            if (fertileGoalTransform != null)
            {
                if (objectiveArrowText != null) objectiveArrowText.text = "▼ META";
                return fertileGoalTransform.position + Vector3.up * 0.4f;
            }

            return null;
        }

        private CollectibleItem FindNearestCollectible(CollectibleType type)
        {
            CollectibleItem best = null;
            float bestDist = float.MaxValue;
            for (int i = activeCollectibles.Count - 1; i >= 0; i--)
            {
                var item = activeCollectibles[i];
                if (item == null) { activeCollectibles.RemoveAt(i); continue; }
                if (item.itemType != type) continue;
                float d = Vector2.Distance(player.transform.position, item.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
            return best;
        }

        private void SetupCamera()
        {
            mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                mainCam = camGo.AddComponent<Camera>();
                mainCam.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 5.4f;
            mainCam.backgroundColor = skyStart;
            mainCam.transform.position = new Vector3(2f, 1.5f, -10f);
        }

        private void BuildWorld()
        {
            var world = new GameObject("Level1_World");

            // Ambient leaves drifting across the grey planet
            GameAssets.CreateAmbientLeaves(world.transform, new Vector3(32f, 9f, 0f), 82f);

            // --- ZONE 1 (x: -4 to 14): Interactive Movement & First Water Drops ---
            CreatePlatform(world.transform, "Ground_Zone1", new Vector2(5f, -2.5f), new Vector2(20f, 2f), false);
            CreateWorldSign(world.transform, new Vector2(0.8f, -0.3f), "① MUEVE LA SEMILLA\n[A / D] o [← / →]", UIFactory.YellowAccent);
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(3.5f, -0.7f));
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(7.0f, -0.7f));
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(10.5f, -0.7f));
            CreateTrigger(world.transform, new Vector2(12.2f, 0f), new Vector2(2f, 5f),
                "PASO 2: Presiona [ESPACIO] para saltar las piedras y recoger los rayos de sol.");

            // --- ZONE 2 (x: 15 to 33): Rocks to jump + Low sunny platforms ---
            CreatePlatform(world.transform, "Ground_Zone2", new Vector2(24f, -2.5f), new Vector2(18f, 2f), false);
            CreateWorldSign(world.transform, new Vector2(14.6f, 0.2f), "② SALTA LA PIEDRA\n[ESPACIO] o [W]", UIFactory.YellowAccent);
            firstRockTransform = CreateRock(world.transform, new Vector2(16.8f, -1.0f), 1.15f);
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(16.8f, 1.15f));

            CreatePlatform(world.transform, "Plat_Sun1", new Vector2(21.5f, 0.2f), new Vector2(4.4f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(21.5f, 1.4f));

            CreateRock(world.transform, new Vector2(25.8f, -1.0f), 1.25f);
            CreatePlatform(world.transform, "Plat_Sun2", new Vector2(28.5f, 1.4f), new Vector2(4.4f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(28.5f, 2.6f));

            CreateTrigger(world.transform, new Vector2(32.0f, 1f), new Vector2(2f, 6f),
                "PASO 3: Pisa los hongos elásticos amarillos para subir a las plataformas altas y explorar.");

            // --- ZONE 3 (x: 33 to 57): Bouncy mushrooms + Sunny garden plateaus (forgiving exploration) ---
            CreatePlatform(world.transform, "Ground_Zone3A", new Vector2(36.5f, -2.5f), new Vector2(8f, 2f), true);
            CreateWorldSign(world.transform, new Vector2(35.0f, 0.4f), "③ HONGO ELÁSTICO\n¡Písalo para rebotar!", UIFactory.GreenBright);
            firstMushroomTransform = CreateMushroom(world.transform, new Vector2(35.5f, -1.05f), 16.0f);

            CreatePlatform(world.transform, "Plat_High1", new Vector2(39.8f, 2.2f), new Vector2(4.8f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(39.8f, 3.4f));

            CreatePlatform(world.transform, "Plat_High2", new Vector2(45.5f, 3.4f), new Vector2(5.2f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(45.5f, 4.6f));

            CreatePlatform(world.transform, "Plat_High3", new Vector2(51.8f, 2.4f), new Vector2(5.2f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(51.8f, 3.6f));
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(53.4f, 3.6f)); // Bonus extra!

            // Forgiving lower path + second & third mushrooms so player can explore freely
            CreatePlatform(world.transform, "Ground_Zone3B", new Vector2(47.5f, -2.5f), new Vector2(14f, 2f), true);
            CreateMushroom(world.transform, new Vector2(43.5f, -1.05f), 16.5f);
            CreateMushroom(world.transform, new Vector2(52.5f, -1.05f), 15.8f);

            // Stepping stones leading smoothly to the Goal plateau
            CreatePlatform(world.transform, "Plat_Bridge", new Vector2(58.5f, -1.4f), new Vector2(4.6f, 0.8f), true);
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(58.5f, -0.1f));

            // --- ZONE 4 (x: 61 to 73): Fertile Goal Zone + Clearly signposted exceptional Drought Pit ---
            CreateTrigger(world.transform, new Vector2(60.8f, 1f), new Vector2(2f, 8f),
                "PASO 4: ¡Último tramo! Entra al Hoyo Fértil brillante para germinar y pasar al Nivel 2.");

            CreatePlatform(world.transform, "Ground_Goal", new Vector2(67.5f, -1.8f), new Vector2(10.5f, 2f), true);
            CreateWorldSign(world.transform, new Vector2(69.2f, 1.3f), "④ HOYO FÉRTIL\n¡Meta del Nivel 1!", UIFactory.GreenBright);
            fertileGoalTransform = CreateFertileGoal(world.transform, new Vector2(69.2f, -0.35f));

            // Invisible left/right walls
            CreateBoundaryWall(world.transform, new Vector2(-5.2f, 4f));
            CreateBoundaryWall(world.transform, new Vector2(73.8f, 4f));

            // Forgiving respawn safety net along zones 1-3 (zero penalty!)
            var safeNet = new GameObject("SafeRespawnNet");
            safeNet.transform.SetParent(world.transform);
            safeNet.transform.position = new Vector2(26f, -6.5f);
            var safeCol = safeNet.AddComponent<BoxCollider2D>();
            safeCol.size = new Vector2(64f, 1.5f);
            safeCol.isTrigger = true;
            var safeZone = safeNet.AddComponent<SafeRespawnZone>();
            safeZone.OnSoftFall = () =>
            {
                SetBanner("¡Sin penalización! Volviste automáticamente a terreno seguro.");
            };

            // Clearly signposted Exceptional Drought Pit below the final gap (rare Game Over verification)
            CreateWorldSign(world.transform, new Vector2(62.2f, -4.4f), "⚠ GRIETA DE SEQUÍA\n(Zona Game Over)", UIFactory.RedDanger);
            CreateDroughtPit(world.transform, new Vector2(66.5f, -7.2f), new Vector2(14f, 1.2f));

            // Bouncing objective arrow
            var arrowGo = new GameObject("ObjectiveArrow");
            arrowGo.transform.SetParent(world.transform);
            objectiveArrow = arrowGo.transform;
            objectiveArrowText = arrowGo.AddComponent<TextMesh>();
            objectiveArrowText.text = "▼ AGUA";
            objectiveArrowText.fontSize = 40;
            objectiveArrowText.characterSize = 0.085f;
            objectiveArrowText.anchor = TextAnchor.MiddleCenter;
            objectiveArrowText.alignment = TextAlignment.Center;
            objectiveArrowText.fontStyle = FontStyle.Bold;
            objectiveArrowText.color = UIFactory.YellowAccent;
            var arrowMr = arrowGo.GetComponent<MeshRenderer>();
            if (arrowMr != null) arrowMr.sortingOrder = 55;

            // Spawn Seed Player + floating live tutorial prompt
            CreatePlayer(world.transform, new Vector2(-1.5f, -0.5f));
        }

        private void CreatePlayer(Transform parent, Vector2 pos)
        {
            var go = new GameObject("SeedPlayer");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.48f;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.88f, 0.88f, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite("seed_player");
            sr.sortingOrder = 20;

            // Floating upright tutorial prompt above the seed
            var hintGo = new GameObject("SeedFloatingHint");
            hintGo.transform.SetParent(parent);
            seedFloatingHint = hintGo.AddComponent<TextMesh>();
            seedFloatingHint.fontSize = 36;
            seedFloatingHint.characterSize = 0.075f;
            seedFloatingHint.anchor = TextAnchor.MiddleCenter;
            seedFloatingHint.alignment = TextAlignment.Center;
            seedFloatingHint.fontStyle = FontStyle.Bold;
            seedFloatingHint.color = UIFactory.YellowAccent;
            var hmr = hintGo.GetComponent<MeshRenderer>();
            if (hmr != null) hmr.sortingOrder = 55;

            player = go.AddComponent<SeedPlayerController>();
            player.Initialize(visual.transform);

            player.OnMovedFirstTime = () =>
            {
                movedDone = true;
                FloatingPopup.Spawn(player.transform.position, "✓ ¡Movimiento listo!", UIFactory.GreenBright);
                AudioManager.EnsureInstance().PlaySfx("sfx_ui_click", 1.2f);
                UpdateHUD();
            };

            player.OnJumpedFirstTime = () =>
            {
                jumpedDone = true;
                FloatingPopup.Spawn(player.transform.position, "✓ ¡Salto listo!", UIFactory.GreenBright);
                UpdateHUD();
            };
        }

        private void CreateWorldSign(Transform parent, Vector2 pos, string text, Color color)
        {
            var go = new GameObject("WorldSign");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 34;
            tm.characterSize = 0.072f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 14;
        }

        private void CreatePlatform(Transform parent, string name, Vector2 pos, Vector2 size, bool fertile)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite(fertile ? "tile_ground_green" : "tile_ground_grey");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 2;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private Transform CreateRock(Transform parent, Vector2 pos, float scale)
        {
            var go = new GameObject("RockObstacle");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite("rock_obstacle");
            sr.sortingOrder = 8;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.44f;
            return go.transform;
        }

        private Transform CreateMushroom(Transform parent, Vector2 pos, float bounceForce)
        {
            var go = new GameObject("BounceMushroom");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite("mushroom_bounce");
            sr.sortingOrder = 10;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.9f, 0.7f);
            col.isTrigger = true;

            var mush = go.AddComponent<BounceMushroom>();
            mush.bounceForce = bounceForce;
            mush.OnBounced = () =>
            {
                if (!bouncedDone)
                {
                    bouncedDone = true;
                    FloatingPopup.Spawn(pos, "✓ ¡Rebote +25!", UIFactory.YellowAccent);
                }
                else
                {
                    FloatingPopup.Spawn(pos, "+25", UIFactory.YellowAccent);
                }
                score += 25;
                UpdateHUD();
            };
            return go.transform;
        }

        private void CreateCollectible(Transform parent, CollectibleType type, Vector2 pos)
        {
            var go = new GameObject("Collectible_" + type);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.72f, 0.72f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite(type == CollectibleType.Water ? "water_drop" : "sun_ray");
            sr.sortingOrder = 12;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.55f;
            col.isTrigger = true;

            var item = go.AddComponent<CollectibleItem>();
            item.itemType = type;
            item.pointValue = type == CollectibleType.Water ? 100 : 120;
            item.OnCollected = HandleCollectible;
            activeCollectibles.Add(item);
        }

        private void CreateTrigger(Transform parent, Vector2 pos, Vector2 size, string message)
        {
            var go = new GameObject("TutorialTrigger");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = true;

            var trig = go.AddComponent<TutorialTriggerZone>();
            trig.hintMessage = message;
            trig.OnEntered = SetBanner;
        }

        private Transform CreateFertileGoal(Transform parent, Vector2 pos)
        {
            var go = new GameObject("FertileHoleGoal");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite("fertile_hole");
            sr.sortingOrder = 9;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.8f, 1.2f);
            col.isTrigger = true;

            var goal = go.AddComponent<FertileHoleGoal>();
            goal.OnReached = HandleReachedGoal;
            return go.transform;
        }

        private void CreateDroughtPit(Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("ExceptionalDroughtPit");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite("dry_pit");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 4;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = true;

            var dz = go.AddComponent<ExceptionalDroughtZone>();
            dz.OnDroughtGameOver = TriggerGameOver;
        }

        private void CreateBoundaryWall(Transform parent, Vector2 pos)
        {
            var go = new GameObject("BoundaryWall");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 24f);
        }

        private void BuildHUDAndModals()
        {
            var canvas = UIFactory.CreateCanvas("Level1Canvas", 10);

            // Top HUD bar
            var topBar = UIFactory.CreatePanel(canvas.transform, "TopHUD", UIFactory.PanelDark, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -74), new Vector2(-16, -12));
            UIFactory.CreateFixedText(topBar, "LvlName", "NIVEL 1: EXPLORACIÓN", 20, UIFactory.GreenBright, new Vector2(270, 40), new Vector2(-465, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
            hudWaterText = UIFactory.CreateFixedText(topBar, "Water", "Agua: 0/5", 20, UIFactory.BlueAccent, new Vector2(150, 40), new Vector2(-210, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudSunText = UIFactory.CreateFixedText(topBar, "Sun", "Sol: 0/4", 20, UIFactory.YellowAccent, new Vector2(140, 40), new Vector2(-55, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudScoreText = UIFactory.CreateFixedText(topBar, "Score", "Puntaje: 0", 20, Color.white, new Vector2(180, 40), new Vector2(115, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudTimeText = UIFactory.CreateFixedText(topBar, "Time", "Tiempo: 00:00", 19, new Color(0.85f, 0.90f, 0.88f), new Vector2(170, 40), new Vector2(305, 0), TextAnchor.MiddleCenter);

            UIFactory.CreateButton(topBar, "BtnPause", "Pausa [Esc]", new Vector2(140, 40), new Vector2(515, 0), UIFactory.GreyMuted, PauseGame, 16);

            // Guided Tutorial & Mission Checklist card (top-left)
            var missionCard = UIFactory.CreatePanel(canvas.transform, "MissionCard", UIFactory.PanelDark, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -304), new Vector2(382, -86));
            missionStepHeader = UIFactory.CreateFixedText(missionCard, "MTitle", "TUTORIAL INTERACTIVO · PASO 1/4", 15, UIFactory.YellowAccent, new Vector2(342, 26), new Vector2(0, 88), TextAnchor.MiddleLeft, FontStyle.Bold);

            // Progress bar inside tutorial card
            var barBg = UIFactory.CreateCenteredPanel(missionCard, "ProgBg", new Color(0.09f, 0.12f, 0.14f, 1f), new Vector2(342, 12), new Vector2(0, 62));
            var fillRt = UIFactory.CreatePanel(barBg, "ProgFill", UIFactory.GreenBright, Vector2.zero, new Vector2(0f, 1f), new Vector2(2, 2), new Vector2(-2, -2), true);
            missionProgressFill = fillRt.GetComponent<Image>();

            missionChecklistText = UIFactory.CreateFixedText(missionCard, "MList", "", 15, Color.white, new Vector2(342, 148), new Vector2(0, -24), TextAnchor.UpperLeft);

            // Live Interactive Key Badges (top-right)
            var keysCard = UIFactory.CreatePanel(canvas.transform, "KeysCard", UIFactory.PanelDark, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-300, -172), new Vector2(-16, -86));
            var kb1 = UIFactory.CreateCenteredPanel(keysCard, "KeyMove", UIFactory.GreyMuted, new Vector2(124, 52), new Vector2(-68, 0));
            keyMoveBadge = kb1.GetComponent<Image>();
            keyMoveLabel = UIFactory.CreateText(kb1, "Lbl", "[A / D]\nMoverse", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            var kb2 = UIFactory.CreateCenteredPanel(keysCard, "KeyJump", UIFactory.GreyMuted, new Vector2(124, 52), new Vector2(68, 0));
            keyJumpBadge = kb2.GetComponent<Image>();
            keyJumpLabel = UIFactory.CreateText(kb2, "Lbl", "[ESPACIO]\nSaltar", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Bottom tutorial banner (centered cleanly between touch buttons)
            var banner = UIFactory.CreatePanel(canvas.transform, "TutorialBanner", UIFactory.PanelDark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-360, 16), new Vector2(360, 80));
            tutorialBannerText = UIFactory.CreateText(banner, "BannerText", "", 17, UIFactory.YellowAccent, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Multi-touch controls (bottom-left: Left/Right, bottom-right: Jump)
            Color padColor = new Color(0.18f, 0.24f, 0.29f, 0.84f);
            touchLeftBtn = TouchHoldButton.Create(canvas.transform, "TouchLeft", "◀", new Vector2(94, 84), new Vector2(0, 0), new Vector2(68, 58), padColor, 34);
            touchRightBtn = TouchHoldButton.Create(canvas.transform, "TouchRight", "▶", new Vector2(94, 84), new Vector2(0, 0), new Vector2(176, 58), padColor, 34);
            touchJumpBtn = TouchHoldButton.Create(canvas.transform, "TouchJump", "▲\nSALTAR", new Vector2(130, 88), new Vector2(1, 0), new Vector2(-84, 60), new Color(0.30f, 0.68f, 0.34f, 0.88f), 20, () =>
            {
                if (state == GameState.Playing && player != null)
                    player.RequestTouchJump();
            });

            // Shared modals
            var modalGo = new GameObject("LevelModals");
            modals = modalGo.AddComponent<LevelModalController>();
            modals.Initialize(canvas, 1, ResumeGame, () => SceneManager.LoadScene(SceneNames.Level1));
        }

        private void HandleCollectible(CollectibleItem item)
        {
            activeCollectibles.Remove(item);
            score += item.pointValue;

            Color popColor = item.itemType == CollectibleType.Water ? UIFactory.BlueAccent : UIFactory.YellowAccent;
            FloatingPopup.Spawn(item.transform.position, "+" + item.pointValue, popColor);

            if (item.itemType == CollectibleType.Water)
            {
                waterCount++;
                if (waterCount >= 3 && !waterMissionDone)
                {
                    waterMissionDone = true;
                    SetBanner("¡Misión 1 completada ✓! Ahora salta las piedras con [ESPACIO] y junta luz solar.");
                }
            }
            else
            {
                sunCount++;
                if (sunCount >= TargetSun && !sunMissionDone)
                {
                    sunMissionDone = true;
                    SetBanner("¡Rayos solares absorbidos ✓! Rebota en el hongo amarillo y avanza al Hoyo Fértil.");
                }
            }

            UpdateHUD();
        }

        private void HandleReachedGoal()
        {
            if (state != GameState.Playing) return;

            if (waterCount < 3 || sunCount < 1)
            {
                SetBanner("Antes de germinar, completa al menos 3 gotas de agua y 1 rayo de sol.");
                return;
            }

            state = GameState.LevelComplete;
            player.SetControlEnabled(false);
            score += 300;
            FloatingPopup.Spawn(player.transform.position, "¡GERMINACIÓN +300!", UIFactory.GreenBright, 1.3f);
            GameAssets.SpawnBurst(player.transform.position, UIFactory.GreenBright, 32, "leaf_particle", 5f);
            GameAssets.SpawnBurst(player.transform.position, UIFactory.YellowAccent, 24, "circle_soft", 4.2f);
            UpdateHUD();

            modals.ShowLevelComplete(
                score,
                elapsedSeconds,
                "¡La semilla completó su exploración y comenzó a germinar!\nEl planeta gris empieza a recuperar su color."
            );
        }

        private void TriggerGameOver()
        {
            if (state != GameState.Playing) return;
            state = GameState.GameOver;
            player.SetControlEnabled(false);
            modals.ShowGameOver(score, "La semilla cayó en la Grieta de Sequía Profunda.\n¡Vuelve a intentarlo!");
        }

        private void PauseGame()
        {
            if (state != GameState.Playing) return;
            state = GameState.Paused;
            Time.timeScale = 0f;
            modals.ShowPause();
        }

        private void ResumeGame()
        {
            if (state != GameState.Paused) return;
            state = GameState.Playing;
            Time.timeScale = 1f;
            modals.HideAll();
        }

        private void SetBanner(string message)
        {
            if (tutorialBannerText != null)
                tutorialBannerText.text = message;
        }

        private void UpdateHUD()
        {
            if (hudScoreText != null) hudScoreText.text = "Puntaje: " + score;
            if (hudWaterText != null) hudWaterText.text = string.Format("Agua: {0}/{1}", waterCount, TargetWater);
            if (hudSunText != null) hudSunText.text = string.Format("Sol: {0}/{1}", sunCount, TargetSun);

            if (keyMoveBadge != null)
            {
                keyMoveBadge.color = movedDone ? UIFactory.GreenPrimary : UIFactory.GreyMuted;
                keyMoveLabel.text = movedDone ? "✓ [A / D]\n¡Listo!" : "[A / D]\nMoverse";
            }

            if (keyJumpBadge != null)
            {
                keyJumpBadge.color = jumpedDone ? UIFactory.GreenPrimary : UIFactory.GreyMuted;
                keyJumpLabel.text = jumpedDone ? "✓ [ESPACIO]\n¡Listo!" : "[ESPACIO]\nSaltar";
            }

            bool m1 = movedDone && waterCount >= 3;
            bool m2 = jumpedDone && sunCount >= TargetSun;
            bool m3 = bouncedDone;
            bool m4 = state == GameState.LevelComplete;
            int doneCount = (m1 ? 1 : 0) + (m2 ? 1 : 0) + (m3 ? 1 : 0) + (m4 ? 1 : 0);
            int currentStep = Mathf.Min(4, doneCount + 1);

            if (missionStepHeader != null)
                missionStepHeader.text = m4
                    ? "TUTORIAL INTERACTIVO · ¡COMPLETADO!"
                    : "TUTORIAL INTERACTIVO · PASO " + currentStep + "/4";

            if (missionProgressFill != null)
                missionProgressFill.rectTransform.anchorMax = new Vector2(doneCount / 4f, 1f);

            if (missionChecklistText != null)
            {
                missionChecklistText.text =
                    (m1 ? "✓ " : "▶ ") + "1. Muévete y recoge 3 gotas (" + Mathf.Min(waterCount, 3) + "/3)\n" +
                    (m2 ? "✓ " : (m1 ? "▶ " : "○ ")) + "2. Salta piedras y junta Sol (" + Mathf.Min(sunCount, TargetSun) + "/" + TargetSun + ")\n" +
                    (m3 ? "✓ " : (m2 ? "▶ " : "○ ")) + "3. Rebota en un hongo elástico\n" +
                    (m4 ? "✓ " : (m3 ? "▶ " : "○ ")) + "4. Llega al Hoyo Fértil y germina";
            }
        }
    }
}
