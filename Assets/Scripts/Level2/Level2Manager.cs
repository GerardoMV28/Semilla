using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;
using MisionBotanica.UI;

namespace MisionBotanica.Level2
{
    /// <summary>
    /// Level 2 - Zona de Fuego (Atrapa y Crece):
    /// Move the seed/sprout horizontally with Arrow keys, A/D, or Touch/Mouse drag so falling
    /// Agua, Sol, and Tierra land directly on it while dodging distractors (Smog & Plaga).
    /// Select the matching absorption root ([1] Agua, [2] Sol, [3] Tierra) — or press Space to
    /// launch an upward root pulse — using limited root energy shown in the HUD.
    /// Every correct catch visibly grows the seed into a sprout, young plant, and blooming flower!
    /// </summary>
    public class Level2Manager : MonoBehaviour
    {
        private const int TargetHitsToWin = 10;
        private const int InitialAmmo = 18;
        private const int MaxHealth = 4;
        private const float MoveSpeed = 8.6f;
        private const float MinX = -6.5f;
        private const float MaxX = 6.5f;

        private GameState state = GameState.Playing;
        private LevelModalController modals;
        private Camera mainCam;

        // Movable growing seed/plant references
        private Transform plantTransform;
        private SpriteRenderer plantRenderer;
        private SpriteRenderer auraRenderer;
        private SpriteRenderer topBloomRenderer;
        private float currentVisualScale = 0.90f;
        private float bounceAnim;

        private ElementKind selectedAmmo = ElementKind.Agua;
        private int ammoRemaining = InitialAmmo;
        private int hitsCorrect;
        private int health = MaxHealth;
        private int score;
        private float elapsedSeconds;
        private float spawnTimer = 0.75f;
        private float shootCooldown;
        private int activeProjectiles;

        private bool inEducationalReload;
        private float reloadTimer;

        private readonly List<BotanicalTarget> activeTargets = new List<BotanicalTarget>();

        // HUD references
        private Text hudScoreText;
        private Text hudAmmoText;
        private Text hudProgressText;
        private Text hudHealthText;
        private Text hudStageText;
        private Text hudTimeText;
        private Image[] ammoButtonsBg = new Image[3];
        private GameObject reloadOverlay;
        private Text reloadMessageText;
        private Text reloadCountdownText;

        // Live interactive tutorial strip for Level 2
        private GameObject quickTutorialStrip;
        private Text quickTutorialText;
        private bool tutMoved;
        private bool tutSwitchedAura;
        private bool tutFirstCatch;

        // Multi-touch buttons for mobile
        private TouchHoldButton touchLeftBtn;
        private TouchHoldButton touchRightBtn;
        private TouchHoldButton touchPulseBtn;

        private readonly Color skyStart = new Color(0.24f, 0.27f, 0.30f, 1f);
        private readonly Color skyEnd = new Color(0.28f, 0.50f, 0.44f, 1f);

        private void Start()
        {
            Time.timeScale = 1f;
            SaveSystem.MarkGameStarted();
            AudioManager.EnsureInstance().PlayMusic("bgm_level2");

            SetupCamera();
            BuildArena();
            BuildHUDAndModals();
            SelectAmmo(ElementKind.Agua);
            UpdatePlantGrowthVisual(playBurst: false);
            UpdateHUD();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (state == GameState.Playing && !inEducationalReload) PauseGame();
                else if (state == GameState.Paused) ResumeGame();
            }

            if (state != GameState.Playing) return;

            if (inEducationalReload)
            {
                reloadTimer -= Time.unscaledDeltaTime;
                if (reloadCountdownText != null)
                    reloadCountdownText.text = string.Format("Reanudando en {0:0.0}s... (clic o Espacio)", Mathf.Max(0f, reloadTimer));

                if (reloadTimer <= 0f || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    CloseEducationalReload();
                }
                return;
            }

            elapsedSeconds += Time.deltaTime;
            if (hudTimeText != null)
                hudTimeText.text = UIFactory.FormatTime(elapsedSeconds);

            HandleAmmoSelectionInput();
            UpdatePlantMovementAndOptionalPulse();
            UpdateSpawning();

            // Background transitions from grey toward vibrant green-teal as the plant grows
            float prog = Mathf.Clamp01(hitsCorrect / (float)TargetHitsToWin);
            if (mainCam != null)
                mainCam.backgroundColor = Color.Lerp(mainCam.backgroundColor, Color.Lerp(skyStart, skyEnd, prog), Time.deltaTime * 2f);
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
            mainCam.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void BuildArena()
        {
            var arena = new GameObject("Level2_Arena");
            GameAssets.CreateAmbientLeaves(arena.transform, new Vector3(0f, 6.2f, 0f), 18f);

            // Fertile soil strip along bottom
            var ground = new GameObject("ArenaGround");
            ground.transform.SetParent(arena.transform);
            ground.transform.position = new Vector3(0f, -4.55f, 0f);
            var gSr = ground.AddComponent<SpriteRenderer>();
            gSr.sprite = GameAssets.GetSprite("tile_ground_green");
            gSr.drawMode = SpriteDrawMode.Tiled;
            gSr.size = new Vector2(22f, 1.8f);
            gSr.sortingOrder = 2;

            // Movable seed/sprout catcher
            var plantGo = new GameObject("MovableSeedPlant");
            plantGo.transform.SetParent(arena.transform);
            plantGo.transform.position = new Vector3(0f, -3.15f, 0f);
            plantTransform = plantGo.transform;

            var rb = plantGo.AddComponent<Rigidbody2D>();
            rb.isKinematic = true;

            var col = plantGo.AddComponent<CircleCollider2D>();
            col.radius = 0.68f;
            col.isTrigger = true;

            var catcher = plantGo.AddComponent<PlantCatcherTrigger>();
            catcher.OnCaughtTarget = HandleCaughtDirectly;

            // Colored absorption aura behind the seed/sprout
            var auraGo = new GameObject("AbsorptionAura");
            auraGo.transform.SetParent(plantGo.transform, false);
            auraGo.transform.localScale = new Vector3(2.3f, 2.3f, 1f);
            auraRenderer = auraGo.AddComponent<SpriteRenderer>();
            auraRenderer.sprite = GameAssets.GetSprite("circle_soft");
            auraRenderer.sortingOrder = 12;

            // Main seed -> sprout -> plant visual
            plantRenderer = plantGo.AddComponent<SpriteRenderer>();
            plantRenderer.sprite = GameAssets.GetSprite("seed_player");
            plantRenderer.sortingOrder = 16;

            // Mini flower crown that appears when nearly full-grown (hits >= 9)
            var bloomGo = new GameObject("TopBloomCrown");
            bloomGo.transform.SetParent(plantGo.transform, false);
            bloomGo.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            bloomGo.transform.localScale = Vector3.zero;
            topBloomRenderer = bloomGo.AddComponent<SpriteRenderer>();
            topBloomRenderer.sprite = GameAssets.GetSprite("puzzle_flower_bloom");
            topBloomRenderer.sortingOrder = 18;
        }

        private void BuildHUDAndModals()
        {
            var canvas = UIFactory.CreateCanvas("Level2Canvas", 10);

            // Top HUD bar
            var topBar = UIFactory.CreatePanel(canvas.transform, "TopHUD", UIFactory.PanelDark, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -74), new Vector2(-16, -12));
            UIFactory.CreateFixedText(topBar, "LvlName", "NIVEL 2: ZONA DE FUEGO", 18, UIFactory.YellowAccent, new Vector2(245, 40), new Vector2(-478, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
            hudProgressText = UIFactory.CreateFixedText(topBar, "Prog", "Crecimiento: 0/10", 18, UIFactory.GreenBright, new Vector2(185, 40), new Vector2(-258, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudStageText = UIFactory.CreateFixedText(topBar, "Stage", "Fase: Semilla", 16, new Color(0.84f, 0.96f, 0.80f), new Vector2(150, 40), new Vector2(-95, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudAmmoText = UIFactory.CreateFixedText(topBar, "Ammo", "Raíces: 18", 18, UIFactory.YellowAccent, new Vector2(125, 40), new Vector2(45, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudHealthText = UIFactory.CreateFixedText(topBar, "Health", "Hojas: ♥♥♥♥", 18, new Color(0.55f, 0.92f, 0.50f), new Vector2(150, 40), new Vector2(185, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudScoreText = UIFactory.CreateFixedText(topBar, "Score", "Pts: 0", 18, Color.white, new Vector2(105, 40), new Vector2(315, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudTimeText = UIFactory.CreateFixedText(topBar, "Time", "00:00", 17, new Color(0.82f, 0.88f, 0.85f), new Vector2(78, 40), new Vector2(405, 0), TextAnchor.MiddleCenter);

            UIFactory.CreateButton(topBar, "BtnPause", "Pausa [Esc]", new Vector2(125, 40), new Vector2(525, 0), UIFactory.GreyMuted, PauseGame, 15);

            // Bottom Touch & Keyboard Absorption Selector Bar (compact so left/right touch pads sit cleanly on the sides)
            var bottomBar = UIFactory.CreatePanel(canvas.transform, "AmmoBar", UIFactory.PanelDark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-360, 12), new Vector2(360, 88));
            UIFactory.CreateFixedText(bottomBar, "Tip", "Mueve con ← → / Touch · Elige aura [1][2][3] · Esquiva SMOG y PLAGA", 14, new Color(0.88f, 0.92f, 0.89f), new Vector2(690, 22), new Vector2(0, 24));

            ammoButtonsBg[0] = CreateAmmoChoice(bottomBar, "[1] AGUA", new Vector2(-225, -12), ElementKind.Agua, UIFactory.BlueAccent);
            ammoButtonsBg[1] = CreateAmmoChoice(bottomBar, "[2] SOL", new Vector2(0, -12), ElementKind.Sol, UIFactory.YellowAccent);
            ammoButtonsBg[2] = CreateAmmoChoice(bottomBar, "[3] TIERRA", new Vector2(225, -12), ElementKind.Tierra, new Color(0.68f, 0.45f, 0.32f, 1f));

            // Multi-touch Left / Right + Upward Root Pulse buttons on bottom corners
            Color padColor = new Color(0.18f, 0.24f, 0.29f, 0.84f);
            touchLeftBtn = TouchHoldButton.Create(canvas.transform, "TouchLeft", "◀", new Vector2(84, 76), new Vector2(0, 0), new Vector2(56, 50), padColor, 32);
            touchRightBtn = TouchHoldButton.Create(canvas.transform, "TouchRight", "▶", new Vector2(84, 76), new Vector2(0, 0), new Vector2(150, 50), padColor, 32);
            touchPulseBtn = TouchHoldButton.Create(canvas.transform, "TouchPulse", "▲\nRAÍZ", new Vector2(106, 76), new Vector2(1, 0), new Vector2(-68, 50), new Color(0.30f, 0.68f, 0.34f, 0.88f), 18, () =>
            {
                if (state == GameState.Playing && !inEducationalReload && shootCooldown <= 0f)
                    TryLaunchUpwardPulse();
            });

            // Interactive mini-tutorial strip just under Top HUD (auto-hides once player masters all 3 actions!)
            var tutRt = UIFactory.CreatePanel(canvas.transform, "QuickTutStrip", new Color(0.12f, 0.17f, 0.21f, 0.88f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-420, -116), new Vector2(420, -80));
            quickTutorialStrip = tutRt.gameObject;
            quickTutorialText = UIFactory.CreateText(tutRt, "TutTxt", "", 15, UIFactory.YellowAccent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UpdateQuickTutorial();

            // Educational Reload Overlay
            var relBd = UIFactory.CreatePanel(canvas.transform, "ReloadBackdrop", new Color(0.06f, 0.08f, 0.11f, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            reloadOverlay = relBd.gameObject;
            var relCard = UIFactory.CreateCenteredPanel(relBd, "ReloadCard", UIFactory.PanelCard, new Vector2(640, 285));
            UIFactory.CreateFixedText(relCard, "Title", "RECARGA EDUCATIVA (-50 pts)", 26, UIFactory.YellowAccent, new Vector2(580, 42), new Vector2(0, 98), TextAnchor.MiddleCenter, FontStyle.Bold);
            reloadMessageText = UIFactory.CreateFixedText(relCard, "Msg", "", 20, Color.white, new Vector2(570, 98), new Vector2(0, 14), TextAnchor.MiddleCenter);
            reloadCountdownText = UIFactory.CreateFixedText(relCard, "Timer", "", 15, new Color(0.76f, 0.84f, 0.80f), new Vector2(500, 26), new Vector2(0, -52));
            UIFactory.CreateButton(relCard, "BtnOk", "¡Entendido!", new Vector2(210, 44), new Vector2(0, -98), UIFactory.GreenPrimary, CloseEducationalReload, 19);
            reloadOverlay.SetActive(false);

            // Shared Modals (Paused, Options, Level Complete, Game Over)
            var modalGo = new GameObject("LevelModals");
            modals = modalGo.AddComponent<LevelModalController>();
            modals.Initialize(canvas, 2, ResumeGame, () => SceneManager.LoadScene(SceneNames.Level2));
        }

        private Image CreateAmmoChoice(Transform parent, string label, Vector2 pos, ElementKind kind, Color baseColor)
        {
            var btn = UIFactory.CreateButton(parent, "Ammo_" + kind, label, new Vector2(204, 40), pos, baseColor, () => SelectAmmo(kind), 17);
            return btn.GetComponent<Image>();
        }

        private void HandleAmmoSelectionInput()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SelectAmmo(ElementKind.Agua);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SelectAmmo(ElementKind.Sol);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SelectAmmo(ElementKind.Tierra);

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.1f)
            {
                int next = ((int)selectedAmmo + (scroll > 0 ? 1 : 2)) % 3;
                SelectAmmo((ElementKind)next);
            }
        }

        private void SelectAmmo(ElementKind ammo)
        {
            if (selectedAmmo != ammo && Time.timeSinceLevelLoad > 0.2f)
            {
                tutSwitchedAura = true;
                UpdateQuickTutorial();
            }
            selectedAmmo = ammo;
            Color[] baseColors =
            {
                UIFactory.BlueAccent,
                UIFactory.YellowAccent,
                new Color(0.68f, 0.45f, 0.32f, 1f)
            };

            for (int i = 0; i < 3; i++)
            {
                if (ammoButtonsBg[i] == null) continue;
                bool active = (int)selectedAmmo == i;
                ammoButtonsBg[i].color = active ? baseColors[i] : Color.Lerp(baseColors[i], UIFactory.GreyMuted, 0.65f);
                ammoButtonsBg[i].rectTransform.localScale = active ? Vector3.one * 1.06f : Vector3.one * 0.96f;
            }

            if (auraRenderer != null)
            {
                Color ac = BotanicalTarget.GetElementColor(selectedAmmo);
                auraRenderer.color = new Color(ac.r, ac.g, ac.b, 0.42f);
            }
        }

        private void UpdatePlantMovementAndOptionalPulse()
        {
            Vector3 pos = plantTransform.position;
            float prevX = pos.x;

            // 1. Keyboard + on-screen touch button movement (Arrow Left/Right, A/D, or ◀ / ▶ buttons)
            float touchDir = 0f;
            if (touchLeftBtn != null && touchLeftBtn.IsPressed) touchDir -= 1f;
            if (touchRightBtn != null && touchRightBtn.IsPressed) touchDir += 1f;

            float h = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + touchDir, -1f, 1f);
            if (Mathf.Abs(h) > 0.05f)
            {
                pos.x = Mathf.Clamp(pos.x + h * MoveSpeed * Time.deltaTime, MinX, MaxX);
            }
            else
            {
                // 2. Touch or Mouse drag movement across playfield (ignoring UI buttons)
                bool hasPointer = false;
                Vector3 screenPos = Vector3.zero;

                if (Input.touchCount > 0)
                {
                    Touch touch = Input.GetTouch(0);
                    bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId);
                    if (!overUI)
                    {
                        hasPointer = true;
                        screenPos = touch.position;
                    }
                }
                else if (Input.GetMouseButton(0))
                {
                    bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                    if (!overUI)
                    {
                        hasPointer = true;
                        screenPos = Input.mousePosition;
                    }
                }

                if (hasPointer && mainCam != null)
                {
                    Vector3 worldPos = mainCam.ScreenToWorldPoint(screenPos);
                    float targetX = Mathf.Clamp(worldPos.x, MinX, MaxX);
                    pos.x = Mathf.MoveTowards(pos.x, targetX, MoveSpeed * 1.65f * Time.deltaTime);
                }
            }

            plantTransform.position = pos;
            if (!tutMoved && Mathf.Abs(pos.x - prevX) > 0.01f)
            {
                tutMoved = true;
                UpdateQuickTutorial();
            }

            // Gentle cute tilt in direction of movement + bouncy growth squash/stretch
            float vx = (pos.x - prevX) / Mathf.Max(0.001f, Time.deltaTime);
            float targetTilt = Mathf.Clamp(-vx * 1.8f, -12f, 12f);
            plantTransform.rotation = Quaternion.Lerp(plantTransform.rotation, Quaternion.Euler(0f, 0f, targetTilt), Time.deltaTime * 12f);

            if (bounceAnim > 0f)
            {
                bounceAnim = Mathf.Max(0f, bounceAnim - Time.deltaTime * 3.8f);
            }
            float s = currentVisualScale * (1f + Mathf.Sin(bounceAnim * Mathf.PI) * 0.22f);
            plantTransform.localScale = Vector3.Lerp(plantTransform.localScale, new Vector3(s, s, 1f), Time.deltaTime * 12f);

            // Subtle pulsing on absorption aura
            if (auraRenderer != null)
            {
                float aPulse = 2.15f + Mathf.Sin(Time.time * 4.5f) * 0.16f;
                auraRenderer.transform.localScale = new Vector3(aPulse, aPulse, 1f);
            }

            // Optional upward root pulse on Space (lets players snipe an item straight overhead!)
            shootCooldown = Mathf.Max(0f, shootCooldown - Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Space) && shootCooldown <= 0f)
            {
                TryLaunchUpwardPulse();
            }
        }

        private void TryLaunchUpwardPulse()
        {
            if (ammoRemaining <= 0)
            {
                CheckOutOfAmmoDefeat();
                return;
            }

            ammoRemaining--;
            shootCooldown = 0.28f;
            activeProjectiles++;
            AudioManager.EnsureInstance().PlaySfx("sfx_shoot");

            var projGo = new GameObject("RootPulse_" + selectedAmmo);
            projGo.transform.position = plantTransform.position + Vector3.up * 0.65f;
            projGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);

            var sr = projGo.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite("circle_soft");
            sr.color = BotanicalTarget.GetElementColor(selectedAmmo);
            sr.sortingOrder = 22;

            var col = projGo.AddComponent<CircleCollider2D>();
            col.radius = 0.55f;
            col.isTrigger = true;

            var rb = projGo.AddComponent<Rigidbody2D>();
            rb.isKinematic = true;

            var proj = projGo.AddComponent<RootProjectile>();
            proj.ammoType = selectedAmmo;
            proj.OnHitTarget = HandleProjectileHit;
            proj.OnExpired = HandleProjectileExpired;

            UpdateHUD();
        }

        private void UpdateSpawning()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;

            float difficulty = Mathf.Clamp01(hitsCorrect / (float)TargetHitsToWin);
            spawnTimer = Mathf.Lerp(1.75f, 1.05f, difficulty);

            if (activeTargets.Count >= 5) return;

            // 74% helpful elements (Agua/Sol/Tierra), 26% distractors (Smog/Plaga)
            ElementKind kind;
            if (Random.value < 0.74f)
            {
                kind = (ElementKind)Random.Range(0, 3);
            }
            else
            {
                kind = Random.value < 0.5f ? ElementKind.DistractorSmog : ElementKind.DistractorPlaga;
            }

            MovementBehavior moveBeh;
            float roll = Random.value;
            if (difficulty < 0.35f)
            {
                moveBeh = roll < 0.68f ? MovementBehavior.StraightFall : MovementBehavior.ZigZag;
            }
            else
            {
                if (roll < 0.30f) moveBeh = MovementBehavior.StraightFall;
                else if (roll < 0.70f) moveBeh = MovementBehavior.ZigZag;
                else moveBeh = MovementBehavior.PatrolDescend;
            }

            float speed = Mathf.Lerp(1.45f, 2.35f, difficulty) * (kind == ElementKind.DistractorPlaga ? 1.12f : 1f);

            var go = new GameObject("Falling_" + kind);
            go.transform.position = new Vector3(Random.Range(-5.8f, 5.8f), 5.6f, 0f);
            go.transform.localScale = new Vector3(0.88f, 0.88f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite(BotanicalTarget.GetSpriteName(kind));
            sr.sortingOrder = 18;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.56f;
            col.isTrigger = true;

            var target = go.AddComponent<BotanicalTarget>();
            target.Initialize(kind, moveBeh, speed);
            target.OnReachedBottom = HandleTargetMissed;
            activeTargets.Add(target);
        }

        private void HandleCaughtDirectly(BotanicalTarget target)
        {
            if (state != GameState.Playing || inEducationalReload) return;
            activeTargets.Remove(target);

            // Catching directly consumes 1 root absorption energy from the HUD
            if (ammoRemaining > 0) ammoRemaining--;
            ResolveElementContact(target, selectedAmmo);
        }

        private void HandleProjectileHit(RootProjectile proj, BotanicalTarget target)
        {
            activeProjectiles = Mathf.Max(0, activeProjectiles - 1);
            activeTargets.Remove(target);
            ResolveElementContact(target, proj.ammoType);
        }

        private void HandleProjectileExpired(RootProjectile proj)
        {
            activeProjectiles = Mathf.Max(0, activeProjectiles - 1);
            CheckOutOfAmmoDefeat();
        }

        private void ResolveElementContact(BotanicalTarget target, ElementKind usedAmmo)
        {
            if (!target.IsDistractor && usedAmmo == target.kind)
            {
                // Correct match -> Plant absorbs element and visibly GROWS!
                hitsCorrect++;
                score += 150;
                bounceAnim = 1f;
                tutFirstCatch = true;
                UpdateQuickTutorial();
                FloatingPopup.Spawn(target.transform.position, "+150 " + target.DisplayTag, BotanicalTarget.GetElementColor(target.kind));
                AudioManager.EnsureInstance().PlaySfx("sfx_hit_correct", 0.95f + hitsCorrect * 0.04f);
                GameAssets.SpawnBurst(target.transform.position, BotanicalTarget.GetElementColor(target.kind), 16, "leaf_particle", 4f);
                UpdatePlantGrowthVisual(playBurst: true);
                UpdateHUD();

                if (hitsCorrect >= TargetHitsToWin)
                {
                    TriggerVictory();
                    return;
                }
            }
            else
            {
                // Wrong aura or caught Smog/Plaga -> penalty + Educational Reload mini-pause
                score = Mathf.Max(0, score - 50);
                if (target.IsDistractor)
                    health = Mathf.Max(0, health - 1);

                FloatingPopup.Spawn(target.transform.position, "-50", UIFactory.RedDanger);
                AudioManager.EnsureInstance().PlaySfx("sfx_hit_wrong");
                GameAssets.SpawnBurst(target.transform.position, UIFactory.RedDanger, 14, "circle_soft", 3.2f);
                UpdateHUD();

                if (health <= 0)
                {
                    TriggerGameOver("La planta recibió demasiada contaminación y perdió sus hojas.");
                    return;
                }

                OpenEducationalReload(BuildHintMessage(target, usedAmmo));
            }

            CheckOutOfAmmoDefeat();
        }

        private void HandleTargetMissed(BotanicalTarget target)
        {
            activeTargets.Remove(target);
            if (state != GameState.Playing) return;

            if (!target.IsDistractor)
            {
                health--;
                AudioManager.EnsureInstance().PlaySfx("sfx_hit_wrong", 0.85f);
                UpdateHUD();
                if (health <= 0)
                {
                    TriggerGameOver("Se perdieron demasiados elementos esenciales antes de completar el crecimiento.");
                }
            }
        }

        private void UpdatePlantGrowthVisual(bool playBurst)
        {
            // Smooth visual evolution: Semilla -> Brote -> Planta Joven -> Planta Floreciendo
            if (hitsCorrect < 3)
            {
                plantRenderer.sprite = GameAssets.GetSprite("seed_player");
                currentVisualScale = 0.88f + hitsCorrect * 0.08f;
                if (topBloomRenderer != null) topBloomRenderer.transform.localScale = Vector3.zero;
            }
            else if (hitsCorrect < 6)
            {
                bool justEvolved = hitsCorrect == 3 && playBurst;
                plantRenderer.sprite = GameAssets.GetSprite("plant_shooter");
                currentVisualScale = 0.96f + (hitsCorrect - 3) * 0.09f;
                if (justEvolved)
                {
                    FloatingPopup.Spawn(plantTransform.position + Vector3.up * 0.6f, "¡BROTÓ LA PLANTA!", UIFactory.GreenBright, 1.25f);
                    GameAssets.SpawnBurst(plantTransform.position, UIFactory.GreenBright, 24, "leaf_particle", 4.5f);
                    AudioManager.EnsureInstance().PlaySfx("sfx_collect_sun");
                }
            }
            else if (hitsCorrect < 9)
            {
                bool justEvolved = hitsCorrect == 6 && playBurst;
                plantRenderer.sprite = GameAssets.GetSprite("plant_shooter");
                currentVisualScale = 1.22f + (hitsCorrect - 6) * 0.07f;
                if (justEvolved)
                {
                    GameAssets.SpawnBurst(plantTransform.position, UIFactory.GreenBright, 28, "leaf_particle", 5f);
                    AudioManager.EnsureInstance().PlaySfx("sfx_collect_sun", 1.12f);
                }
            }
            else
            {
                plantRenderer.sprite = GameAssets.GetSprite("plant_shooter");
                currentVisualScale = 1.40f;
                if (topBloomRenderer != null)
                    topBloomRenderer.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                if (playBurst)
                {
                    GameAssets.SpawnBurst(plantTransform.position + Vector3.up * 0.6f, UIFactory.YellowAccent, 24, "circle_soft", 4.6f);
                }
            }

            // Keep base anchored cleanly on the soil line as it grows taller
            float baseY = -3.35f + (currentVisualScale - 0.88f) * 0.42f;
            plantTransform.position = new Vector3(plantTransform.position.x, baseY, 0f);
        }

        private string GetGrowthStageLabel()
        {
            if (hitsCorrect < 3) return "Fase: Semilla";
            if (hitsCorrect < 6) return "Fase: Brote";
            if (hitsCorrect < 9) return "Fase: Planta";
            return "Fase: ¡Flor!";
        }

        private string BuildHintMessage(BotanicalTarget target, ElementKind usedAmmo)
        {
            if (target.kind == ElementKind.DistractorSmog)
                return "¡Esquiva el SMOG! Es un contaminante que daña las hojas de tu brote.\nMuévete a un lado con ← → o arrastrando para evitarlo.";
            if (target.kind == ElementKind.DistractorPlaga)
                return "¡Esquiva la PLAGA! Daña el crecimiento de tu planta.\nEvita atraparla para proteger tus hojas y raíces.";

            switch (target.kind)
            {
                case ElementKind.Agua:
                    return "Atrapaste AGUA con aura " + usedAmmo.ToString().ToUpper() + ".\nActiva [1] AGUA (azul) antes de recibir la gota para hidratar la semilla.";
                case ElementKind.Sol:
                    return "Atrapaste SOL con aura " + usedAmmo.ToString().ToUpper() + ".\nActiva [2] SOL (amarilla) para captar energía solar y hacer fotosíntesis.";
                default:
                    return "Atrapaste TIERRA con aura " + usedAmmo.ToString().ToUpper() + ".\nActiva [3] TIERRA (café) para absorber minerales nutritivos.";
            }
        }

        private void OpenEducationalReload(string message)
        {
            inEducationalReload = true;
            reloadTimer = 2.6f;
            Time.timeScale = 0f;
            reloadMessageText.text = message;
            reloadOverlay.SetActive(true);
        }

        private void CloseEducationalReload()
        {
            if (!inEducationalReload) return;
            inEducationalReload = false;
            reloadOverlay.SetActive(false);
            if (state == GameState.Playing)
            {
                Time.timeScale = 1f;
                CheckOutOfAmmoDefeat();
            }
        }

        private void CheckOutOfAmmoDefeat()
        {
            if (state != GameState.Playing || inEducationalReload) return;
            if (ammoRemaining <= 0 && activeProjectiles <= 0 && hitsCorrect < TargetHitsToWin)
            {
                TriggerGameOver("Se agotó tu energía de raíces antes de absorber los " + TargetHitsToWin + " elementos necesarios.");
            }
        }

        private void TriggerVictory()
        {
            state = GameState.LevelComplete;
            Time.timeScale = 0f;
            score += ammoRemaining * 25;
            UpdateHUD();
            modals.ShowLevelComplete(
                score,
                elapsedSeconds,
                "¡Tu semilla atrapó Agua, Sol y Tierra y creció hasta convertirse en una planta fuerte!\nAhora pasa al Nivel 3 para completar el rompecabezas de floración."
            );
        }

        private void TriggerGameOver(string reason)
        {
            if (state != GameState.Playing) return;
            state = GameState.GameOver;
            Time.timeScale = 0f;
            modals.ShowGameOver(score, reason);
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

        private void UpdateQuickTutorial()
        {
            if (quickTutorialStrip == null || quickTutorialText == null) return;
            if (tutMoved && tutSwitchedAura && tutFirstCatch)
            {
                quickTutorialStrip.SetActive(false);
                return;
            }
            quickTutorialStrip.SetActive(true);
            quickTutorialText.text =
                (tutMoved ? "✓ Movido   " : "○ Muévete (← → / Touch)   ") +
                (tutSwitchedAura ? "✓ Aura cambiada   " : "○ Cambia aura [1][2][3]   ") +
                (tutFirstCatch ? "✓ Primer elemento" : "○ Atrapa un elemento");
        }

        private void UpdateHUD()
        {
            if (hudScoreText != null) hudScoreText.text = "Pts: " + score;
            if (hudAmmoText != null)
            {
                hudAmmoText.text = "Raíces: " + ammoRemaining;
                hudAmmoText.color = ammoRemaining <= 4 ? UIFactory.RedDanger : UIFactory.YellowAccent;
            }
            if (hudProgressText != null) hudProgressText.text = string.Format("Crecimiento: {0}/{1}", hitsCorrect, TargetHitsToWin);
            if (hudStageText != null) hudStageText.text = GetGrowthStageLabel();
            if (hudHealthText != null)
            {
                string hearts = new string('♥', Mathf.Max(0, health)) + new string('♡', Mathf.Max(0, MaxHealth - health));
                hudHealthText.text = "Hojas: " + hearts;
            }
        }
    }
}
