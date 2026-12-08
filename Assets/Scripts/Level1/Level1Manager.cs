using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;
using MisionBotanica.UI;

namespace MisionBotanica.Level1
{
    /// <summary>
    /// Level 1 - Exploración:
    /// Interactive tutorial with live triggers, 4 guided step-by-step missions,
    /// water & sun collectibles with audio-visual feedback, high margin of error,
    /// and all 4 required states (Playing, Paused, LevelComplete, GameOver).
    /// </summary>
    public class Level1Manager : MonoBehaviour
    {
        private GameState state = GameState.Playing;
        private LevelModalController modals;
        private SeedPlayerController player;
        private Camera mainCam;

        // Progress & mission tracking
        private int score;
        private float elapsedSeconds;
        private int waterCount;
        private int sunCount;
        private const int TargetWater = 5;
        private const int TargetSun = 3;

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
        private Text missionChecklistText;
        private Text tutorialBannerText;
        private Image keyMoveBadge;
        private Image keyJumpBadge;
        private Text keyMoveLabel;
        private Text keyJumpLabel;

        // Colors for world progression (grey -> subtle sage green)
        private readonly Color skyStart = new Color(0.27f, 0.30f, 0.34f, 1f);
        private readonly Color skyVibrant = new Color(0.35f, 0.56f, 0.48f, 1f);

        private void Start()
        {
            Time.timeScale = 1f;
            SaveSystem.MarkGameStarted();
            AudioManager.EnsureInstance().PlayMusic("bgm_level1");

            SetupCamera();
            BuildWorld();
            BuildHUDAndModals();
            UpdateHUD();
            SetBanner("¡Bienvenido! Muévete con [A]/[D] y recoge las primeras 3 gotas de agua.");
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
            }

            // Smooth camera follow
            if (mainCam != null && player != null)
            {
                Vector3 desired = new Vector3(
                    Mathf.Clamp(player.transform.position.x + 2.2f, 2f, 52f),
                    Mathf.Clamp(player.transform.position.y + 1.4f, 0.5f, 7.5f),
                    -10f
                );
                mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, desired, Time.deltaTime * 5.5f);

                float worldProgress = Mathf.Clamp01((waterCount + sunCount) / (float)(TargetWater + TargetSun));
                mainCam.backgroundColor = Color.Lerp(mainCam.backgroundColor, Color.Lerp(skyStart, skyVibrant, worldProgress), Time.deltaTime * 2f);
            }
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
            GameAssets.CreateAmbientLeaves(world.transform, new Vector3(25f, 8.5f, 0f), 65f);

            // --- ZONE 1 (x: -4 to 14): Flat learning zone, 3 water drops ---
            CreatePlatform(world.transform, "Ground_Zone1", new Vector2(5f, -2.5f), new Vector2(20f, 2f), false);
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(3.5f, -0.7f));
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(7.0f, -0.7f));
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(10.5f, -0.7f));
            CreateTrigger(world.transform, new Vector2(12.2f, 0f), new Vector2(2f, 5f),
                "¡Excelente! Ahora presiona [ESPACIO] para saltar la piedra y recoger luz solar.");

            // --- ZONE 2 (x: 15 to 31): Rocks to jump + low sunny platforms ---
            CreatePlatform(world.transform, "Ground_Zone2", new Vector2(23f, -2.5f), new Vector2(16f, 2f), false);
            CreateRock(world.transform, new Vector2(16.5f, -1.0f), 1.15f);
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(16.5f, 1.1f));

            CreatePlatform(world.transform, "Plat_Sun1", new Vector2(21.5f, 0.2f), new Vector2(4.2f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(21.5f, 1.4f));

            CreateRock(world.transform, new Vector2(25.5f, -1.0f), 1.25f);
            CreatePlatform(world.transform, "Plat_Sun2", new Vector2(28.0f, 1.4f), new Vector2(4.2f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(28.0f, 2.6f));

            CreateTrigger(world.transform, new Vector2(30.5f, 1f), new Vector2(2f, 6f),
                "¡Genial! Pisa el hongo elástico amarillo para subir a las plataformas altas.");

            // --- ZONE 3 (x: 32 to 48): Bouncy mushrooms + gentle platforms + 2 more water drops + bonus sun ---
            CreatePlatform(world.transform, "Ground_Zone3A", new Vector2(35.5f, -2.5f), new Vector2(7f, 2f), true);
            CreateMushroom(world.transform, new Vector2(34.5f, -1.05f), 16.0f);

            CreatePlatform(world.transform, "Plat_High1", new Vector2(38.8f, 2.2f), new Vector2(4.8f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(38.8f, 3.4f));

            CreatePlatform(world.transform, "Plat_High2", new Vector2(44.5f, 3.4f), new Vector2(5.2f, 0.7f), true);
            CreateCollectible(world.transform, CollectibleType.Water, new Vector2(44.5f, 4.6f));
            CreateCollectible(world.transform, CollectibleType.Sun, new Vector2(46.2f, 4.6f)); // Bonus extra!

            // Safe lower path so player never gets stuck + second mushroom
            CreatePlatform(world.transform, "Ground_Zone3B", new Vector2(44.5f, -2.5f), new Vector2(8f, 2f), true);
            CreateMushroom(world.transform, new Vector2(42.5f, -1.05f), 16.5f);

            // --- ZONE 4 (x: 49 to 59): Fertile Goal Zone + optional clearly signposted drought pit below ---
            CreateTrigger(world.transform, new Vector2(49.5f, 1f), new Vector2(2f, 8f),
                "¡Ya casi llegas! Cruza hacia el Hoyo Fértil brillante para germinar.");

            // Bridge directly to fertile hole (easy & safe!)
            CreatePlatform(world.transform, "Ground_Goal", new Vector2(54.5f, -1.8f), new Vector2(9.5f, 2f), true);
            CreateFertileGoal(world.transform, new Vector2(56.5f, -0.35f));

            // Invisible left/right walls so player cannot walk off map
            CreateBoundaryWall(world.transform, new Vector2(-5.2f, 4f));
            CreateBoundaryWall(world.transform, new Vector2(60.0f, 4f));

            // Forgiving respawn safety net along zones 1-3 (zero penalty!)
            var safeNet = new GameObject("SafeRespawnNet");
            safeNet.transform.SetParent(world.transform);
            safeNet.transform.position = new Vector2(22f, -6.5f);
            var safeCol = safeNet.AddComponent<BoxCollider2D>();
            safeCol.size = new Vector2(56f, 1.5f);
            safeCol.isTrigger = true;
            var safeZone = safeNet.AddComponent<SafeRespawnZone>();
            safeZone.OnSoftFall = () =>
            {
                SetBanner("¡Sin problema! Volviste a terreno seguro sin perder puntos.");
            };

            // Exceptional Drought Pit tucked far down past x=50 (only if player deliberately jumps off the far cliff)
            CreateDroughtPit(world.transform, new Vector2(54.5f, -7.2f), new Vector2(10f, 1.2f));

            // Spawn Seed Player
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

            player = go.AddComponent<SeedPlayerController>();
            player.Initialize(visual.transform);

            player.OnMovedFirstTime = () =>
            {
                movedDone = true;
                UpdateHUD();
            };

            player.OnJumpedFirstTime = () =>
            {
                jumpedDone = true;
                UpdateHUD();
            };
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

        private void CreateRock(Transform parent, Vector2 pos, float scale)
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
        }

        private void CreateMushroom(Transform parent, Vector2 pos, float bounceForce)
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
                bouncedDone = true;
                score += 25;
                UpdateHUD();
            };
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

        private void CreateFertileGoal(Transform parent, Vector2 pos)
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
            UIFactory.CreateFixedText(topBar, "LvlName", "NIVEL 1: EXPLORACIÓN", 20, UIFactory.GreenBright, new Vector2(280, 40), new Vector2(-460, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
            hudWaterText = UIFactory.CreateFixedText(topBar, "Water", "Agua: 0/5", 20, UIFactory.BlueAccent, new Vector2(150, 40), new Vector2(-210, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudSunText = UIFactory.CreateFixedText(topBar, "Sun", "Sol: 0/3", 20, UIFactory.YellowAccent, new Vector2(140, 40), new Vector2(-55, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudScoreText = UIFactory.CreateFixedText(topBar, "Score", "Puntaje: 0", 20, Color.white, new Vector2(180, 40), new Vector2(115, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudTimeText = UIFactory.CreateFixedText(topBar, "Time", "Tiempo: 00:00", 19, new Color(0.85f, 0.90f, 0.88f), new Vector2(170, 40), new Vector2(305, 0), TextAnchor.MiddleCenter);

            UIFactory.CreateButton(topBar, "BtnPause", "Pausa [Esc]", new Vector2(140, 40), new Vector2(515, 0), UIFactory.GreyMuted, PauseGame, 16);

            // Guided Mission Checklist card (top-left)
            var missionCard = UIFactory.CreatePanel(canvas.transform, "MissionCard", UIFactory.PanelDark, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -278), new Vector2(368, -86));
            UIFactory.CreateFixedText(missionCard, "MTitle", "MISIONES GUIADAS", 16, UIFactory.YellowAccent, new Vector2(320, 26), new Vector2(0, 74), TextAnchor.MiddleLeft, FontStyle.Bold);
            missionChecklistText = UIFactory.CreateFixedText(missionCard, "MList", "", 15, Color.white, new Vector2(326, 146), new Vector2(0, -14), TextAnchor.UpperLeft);

            // Live Interactive Key Badges (top-right)
            var keysCard = UIFactory.CreatePanel(canvas.transform, "KeysCard", UIFactory.PanelDark, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-300, -172), new Vector2(-16, -86));
            var kb1 = UIFactory.CreateCenteredPanel(keysCard, "KeyMove", UIFactory.GreyMuted, new Vector2(124, 52), new Vector2(-68, 0));
            keyMoveBadge = kb1.GetComponent<Image>();
            keyMoveLabel = UIFactory.CreateText(kb1, "Lbl", "[A / D]\nMoverse", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            var kb2 = UIFactory.CreateCenteredPanel(keysCard, "KeyJump", UIFactory.GreyMuted, new Vector2(124, 52), new Vector2(68, 0));
            keyJumpBadge = kb2.GetComponent<Image>();
            keyJumpLabel = UIFactory.CreateText(kb2, "Lbl", "[ESPACIO]\nSaltar", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Bottom tutorial banner
            var banner = UIFactory.CreatePanel(canvas.transform, "TutorialBanner", UIFactory.PanelDark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-460, 16), new Vector2(460, 72));
            tutorialBannerText = UIFactory.CreateText(banner, "BannerText", "", 19, UIFactory.YellowAccent, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Shared modals (Pause, Options, Level Complete, Game Over)
            var modalGo = new GameObject("LevelModals");
            modals = modalGo.AddComponent<LevelModalController>();
            modals.Initialize(canvas, 1, ResumeGame, () => SceneManager.LoadScene(SceneNames.Level1));
        }

        private void HandleCollectible(CollectibleItem item)
        {
            score += item.pointValue;
            if (item.itemType == CollectibleType.Water)
            {
                waterCount++;
                if (waterCount >= 3 && !waterMissionDone)
                {
                    waterMissionDone = true;
                    SetBanner("¡Misión de agua lista! Sigue adelante para saltar piedras y recoger sol.");
                }
            }
            else
            {
                sunCount++;
                if (sunCount >= TargetSun && !sunMissionDone)
                {
                    sunMissionDone = true;
                    SetBanner("¡Rayos solares absorbidos! Rebota en el hongo hacia el Hoyo Fértil.");
                }
            }

            UpdateHUD();
        }

        private void HandleReachedGoal()
        {
            if (state != GameState.Playing) return;

            if (waterCount < 3 || sunCount < 1)
            {
                SetBanner("Antes de germinar, recoge al menos 3 gotas de agua y 1 rayo de sol.");
                return;
            }

            state = GameState.LevelComplete;
            player.SetControlEnabled(false);
            score += 300; // Germination bonus
            GameAssets.SpawnBurst(player.transform.position, UIFactory.GreenBright, 32, "leaf_particle", 5f);
            GameAssets.SpawnBurst(player.transform.position, UIFactory.YellowAccent, 24, "circle_soft", 4.2f);
            UpdateHUD();

            modals.ShowLevelComplete(
                score,
                elapsedSeconds,
                "¡La semilla encontró suelo fértil y comenzó a brotar!\nEl planeta gris empieza a recuperar su color."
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

            if (missionChecklistText != null)
            {
                missionChecklistText.text =
                    (waterCount >= 3 ? "✓ " : "○ ") + "1. Recoge 3 gotas de agua (" + Mathf.Min(waterCount, 3) + "/3)\n" +
                    (jumpedDone && sunCount >= TargetSun ? "✓ " : "○ ") + "2. Salta piedras y junta Sol (" + Mathf.Min(sunCount, TargetSun) + "/" + TargetSun + ")\n" +
                    (bouncedDone ? "✓ " : "○ ") + "3. Rebota en un hongo elástico\n" +
                    (state == GameState.LevelComplete ? "✓ " : "○ ") + "4. Llega al Hoyo Fértil y germina";
            }
        }
    }
}
