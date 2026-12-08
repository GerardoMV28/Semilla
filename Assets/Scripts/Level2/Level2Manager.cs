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
    /// Level 2 - Zona de Fuego:
    /// The sprouted plant shoots matching element roots ([1] Agua, [2] Sol, [3] Tierra)
    /// at falling/zigzagging/patrolling targets while avoiding distractors (Smog & Plaga).
    /// Limited ammo in HUD, educational "reload" mini-pause on mistakes, clear win/lose states.
    /// </summary>
    public class Level2Manager : MonoBehaviour
    {
        private const int TargetHitsToWin = 10;
        private const int InitialAmmo = 18;
        private const int MaxHealth = 3;

        private GameState state = GameState.Playing;
        private LevelModalController modals;
        private Camera mainCam;

        private Transform plantTransform;
        private LineRenderer aimLine;
        private Vector2 aimDirection = Vector2.up;
        private float keyboardAimAngle = 90f;

        private ElementKind selectedAmmo = ElementKind.Agua;
        private int ammoRemaining = InitialAmmo;
        private int hitsCorrect;
        private int health = MaxHealth;
        private int score;
        private float elapsedSeconds;
        private float spawnTimer = 0.8f;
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
        private Text hudTimeText;
        private Image[] ammoButtonsBg = new Image[3];
        private GameObject reloadOverlay;
        private Text reloadMessageText;
        private Text reloadCountdownText;

        private readonly Color skyStart = new Color(0.24f, 0.27f, 0.30f, 1f);
        private readonly Color skyEnd = new Color(0.28f, 0.45f, 0.38f, 1f);

        private void Start()
        {
            Time.timeScale = 1f;
            SaveSystem.MarkGameStarted();
            AudioManager.EnsureInstance().PlayMusic("bgm_level2");

            SetupCamera();
            BuildArena();
            BuildHUDAndModals();
            SelectAmmo(ElementKind.Agua);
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

            // Educational reload mini-pause countdown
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
                hudTimeText.text = "Tiempo: " + UIFactory.FormatTime(elapsedSeconds);

            HandleAmmoSelectionInput();
            UpdateAimAndShooting();
            UpdateSpawning();

            // Background becomes greener as the plant absorbs more elements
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

            // Fertile base strip
            var ground = new GameObject("ArenaGround");
            ground.transform.SetParent(arena.transform);
            ground.transform.position = new Vector3(0f, -4.5f, 0f);
            var gSr = ground.AddComponent<SpriteRenderer>();
            gSr.sprite = GameAssets.GetSprite("tile_ground_green");
            gSr.drawMode = SpriteDrawMode.Tiled;
            gSr.size = new Vector2(22f, 1.8f);
            gSr.sortingOrder = 2;

            // Sprouted plant shooter at center bottom
            var plantGo = new GameObject("PlantShooter");
            plantGo.transform.SetParent(arena.transform);
            plantGo.transform.position = new Vector3(0f, -3.25f, 0f);
            plantGo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            var pSr = plantGo.AddComponent<SpriteRenderer>();
            pSr.sprite = GameAssets.GetSprite("plant_shooter");
            pSr.sortingOrder = 15;
            plantTransform = plantGo.transform;

            // Aim dotted/soft line
            var lineGo = new GameObject("AimLine");
            lineGo.transform.SetParent(plantGo.transform, false);
            aimLine = lineGo.AddComponent<LineRenderer>();
            aimLine.positionCount = 2;
            aimLine.startWidth = 0.09f;
            aimLine.endWidth = 0.03f;
            aimLine.sortingOrder = 12;
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) aimLine.material = new Material(shader);
        }

        private void BuildHUDAndModals()
        {
            var canvas = UIFactory.CreateCanvas("Level2Canvas", 10);

            // Top HUD bar
            var topBar = UIFactory.CreatePanel(canvas.transform, "TopHUD", UIFactory.PanelDark, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -74), new Vector2(-16, -12));
            UIFactory.CreateFixedText(topBar, "LvlName", "NIVEL 2: ZONA DE FUEGO", 19, UIFactory.YellowAccent, new Vector2(280, 40), new Vector2(-460, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
            hudProgressText = UIFactory.CreateFixedText(topBar, "Prog", "Meta: 0/10", 20, UIFactory.GreenBright, new Vector2(150, 40), new Vector2(-225, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudAmmoText = UIFactory.CreateFixedText(topBar, "Ammo", "Raíces: 18", 20, UIFactory.YellowAccent, new Vector2(160, 40), new Vector2(-55, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudHealthText = UIFactory.CreateFixedText(topBar, "Health", "Hojas: ♥♥♥", 20, new Color(0.55f, 0.92f, 0.50f), new Vector2(165, 40), new Vector2(115, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudScoreText = UIFactory.CreateFixedText(topBar, "Score", "Pts: 0", 19, Color.white, new Vector2(120, 40), new Vector2(265, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            hudTimeText = UIFactory.CreateFixedText(topBar, "Time", "00:00", 18, new Color(0.82f, 0.88f, 0.85f), new Vector2(100, 40), new Vector2(375, 0), TextAnchor.MiddleCenter);

            UIFactory.CreateButton(topBar, "BtnPause", "Pausa [Esc]", new Vector2(135, 40), new Vector2(520, 0), UIFactory.GreyMuted, PauseGame, 16);

            // Bottom Ammo Selector Bar
            var bottomBar = UIFactory.CreatePanel(canvas.transform, "AmmoBar", UIFactory.PanelDark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-390, 14), new Vector2(390, 86));
            UIFactory.CreateFixedText(bottomBar, "Tip", "Elige raíz [1][2][3] · Dispara con Clic/Espacio · ¡NO dispares a SMOG ni PLAGA!", 14, new Color(0.86f, 0.90f, 0.88f), new Vector2(740, 22), new Vector2(0, 22));

            ammoButtonsBg[0] = CreateAmmoChoice(bottomBar, "[1] Raíz AGUA", new Vector2(-240, -12), ElementKind.Agua, UIFactory.BlueAccent);
            ammoButtonsBg[1] = CreateAmmoChoice(bottomBar, "[2] Raíz SOL", new Vector2(0, -12), ElementKind.Sol, UIFactory.YellowAccent);
            ammoButtonsBg[2] = CreateAmmoChoice(bottomBar, "[3] Raíz TIERRA", new Vector2(240, -12), ElementKind.Tierra, new Color(0.68f, 0.45f, 0.32f, 1f));

            // Educational Reload Overlay (hidden by default)
            var relBd = UIFactory.CreatePanel(canvas.transform, "ReloadBackdrop", new Color(0.06f, 0.08f, 0.11f, 0.70f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            reloadOverlay = relBd.gameObject;
            var relCard = UIFactory.CreateCenteredPanel(relBd, "ReloadCard", UIFactory.PanelCard, new Vector2(620, 280));
            UIFactory.CreateFixedText(relCard, "Title", "RECARGA EDUCATIVA (-50 pts)", 26, UIFactory.YellowAccent, new Vector2(560, 42), new Vector2(0, 96), TextAnchor.MiddleCenter, FontStyle.Bold);
            reloadMessageText = UIFactory.CreateFixedText(relCard, "Msg", "", 20, Color.white, new Vector2(550, 98), new Vector2(0, 14), TextAnchor.MiddleCenter);
            reloadCountdownText = UIFactory.CreateFixedText(relCard, "Timer", "", 15, new Color(0.76f, 0.84f, 0.80f), new Vector2(500, 26), new Vector2(0, -52));
            UIFactory.CreateButton(relCard, "BtnOk", "¡Entendido!", new Vector2(210, 44), new Vector2(0, -96), UIFactory.GreenPrimary, CloseEducationalReload, 19);
            reloadOverlay.SetActive(false);

            // Shared Modals
            var modalGo = new GameObject("LevelModals");
            modals = modalGo.AddComponent<LevelModalController>();
            modals.Initialize(canvas, 2, ResumeGame, () => SceneManager.LoadScene(SceneNames.Level2));
        }

        private Image CreateAmmoChoice(Transform parent, string label, Vector2 pos, ElementKind kind, Color baseColor)
        {
            var btn = UIFactory.CreateButton(parent, "Ammo_" + kind, label, new Vector2(215, 38), pos, baseColor, () => SelectAmmo(kind), 16);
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
                ammoButtonsBg[i].rectTransform.localScale = active ? Vector3.one * 1.07f : Vector3.one * 0.96f;
            }
        }

        private void UpdateAimAndShooting()
        {
            // Allow keyboard aim (A/D) or mouse aim seamlessly
            float h = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(h) > 0.1f)
            {
                keyboardAimAngle = Mathf.Clamp(keyboardAimAngle - h * 115f * Time.deltaTime, 22f, 158f);
                float rad = keyboardAimAngle * Mathf.Deg2Rad;
                aimDirection = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;
            }
            else if (mainCam != null)
            {
                Vector3 mouseWorld = mainCam.ScreenToWorldPoint(Input.mousePosition);
                mouseWorld.z = 0f;
                Vector2 dir = (mouseWorld - plantTransform.position);
                if (dir.y > 0.25f)
                {
                    aimDirection = dir.normalized;
                    keyboardAimAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                }
            }

            if (aimLine != null)
            {
                Vector3 start = plantTransform.position + Vector3.up * 0.35f;
                aimLine.SetPosition(0, start);
                aimLine.SetPosition(1, start + (Vector3)(aimDirection * 2.8f));
                Color c = BotanicalTarget.GetElementColor(selectedAmmo);
                aimLine.startColor = c;
                aimLine.endColor = new Color(c.r, c.g, c.b, 0.12f);
            }

            shootCooldown = Mathf.Max(0f, shootCooldown - Time.deltaTime);

            bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool fireClick = Input.GetMouseButtonDown(0) && !pointerOverUI;
            bool fireKey = Input.GetKeyDown(KeyCode.Space);

            if ((fireClick || fireKey) && shootCooldown <= 0f)
            {
                TryShoot();
            }
        }

        private void TryShoot()
        {
            if (ammoRemaining <= 0)
            {
                CheckOutOfAmmoDefeat();
                return;
            }

            ammoRemaining--;
            shootCooldown = 0.24f;
            activeProjectiles++;
            AudioManager.EnsureInstance().PlaySfx("sfx_shoot");

            var projGo = new GameObject("RootProjectile_" + selectedAmmo);
            projGo.transform.position = plantTransform.position + Vector3.up * 0.4f;
            projGo.transform.localScale = new Vector3(0.45f, 0.45f, 1f);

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
            proj.direction = aimDirection;
            proj.OnHitTarget = HandleProjectileHit;
            proj.OnExpired = HandleProjectileExpired;

            UpdateHUD();
        }

        private void UpdateSpawning()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;

            // Escalating difficulty: faster spawns and trickier behaviors as progress grows
            float difficulty = Mathf.Clamp01(hitsCorrect / (float)TargetHitsToWin);
            spawnTimer = Mathf.Lerp(1.85f, 1.15f, difficulty);

            if (activeTargets.Count >= 5) return;

            // 74% valid elements (Agua/Sol/Tierra), 26% distractors (Smog/Plaga)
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
                moveBeh = roll < 0.65f ? MovementBehavior.StraightFall : MovementBehavior.ZigZag;
            }
            else
            {
                if (roll < 0.28f) moveBeh = MovementBehavior.StraightFall;
                else if (roll < 0.68f) moveBeh = MovementBehavior.ZigZag;
                else moveBeh = MovementBehavior.PatrolDescend;
            }

            float speed = Mathf.Lerp(1.35f, 2.25f, difficulty) * (kind == ElementKind.DistractorPlaga ? 1.15f : 1f);

            var go = new GameObject("Target_" + kind);
            go.transform.position = new Vector3(Random.Range(-5.8f, 5.8f), 5.6f, 0f);
            go.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GameAssets.GetSprite(BotanicalTarget.GetSpriteName(kind));
            sr.sortingOrder = 18;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.58f;
            col.isTrigger = true;

            var target = go.AddComponent<BotanicalTarget>();
            target.Initialize(kind, moveBeh, speed);
            target.OnReachedBottom = HandleTargetMissed;
            activeTargets.Add(target);
        }

        private void HandleProjectileHit(RootProjectile proj, BotanicalTarget target)
        {
            activeProjectiles = Mathf.Max(0, activeProjectiles - 1);
            activeTargets.Remove(target);

            if (!target.IsDistractor && proj.ammoType == target.kind)
            {
                // Correct match!
                hitsCorrect++;
                score += 150;
                AudioManager.EnsureInstance().PlaySfx("sfx_hit_correct", 1f + hitsCorrect * 0.03f);
                GameAssets.SpawnBurst(target.transform.position, BotanicalTarget.GetElementColor(target.kind), 18, "leaf_particle", 4f);
                UpdateHUD();

                if (hitsCorrect >= TargetHitsToWin)
                {
                    TriggerVictory();
                    return;
                }
            }
            else
            {
                // Wrong element or shot a distractor -> penalty + educational reload
                score = Mathf.Max(0, score - 50);
                AudioManager.EnsureInstance().PlaySfx("sfx_hit_wrong");
                GameAssets.SpawnBurst(target.transform.position, UIFactory.RedDanger, 14, "circle_soft", 3.2f);
                UpdateHUD();
                OpenEducationalReload(BuildHintMessage(target, proj.ammoType));
            }

            CheckOutOfAmmoDefeat();
        }

        private void HandleProjectileExpired(RootProjectile proj)
        {
            activeProjectiles = Mathf.Max(0, activeProjectiles - 1);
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
                    TriggerGameOver("La planta se quedó sin hojas de vitalidad al perder demasiados elementos.");
                }
            }
        }

        private string BuildHintMessage(BotanicalTarget target, ElementKind usedAmmo)
        {
            if (target.kind == ElementKind.DistractorSmog)
                return "¡Cuidado! El SMOG contamina la planta y es un distractor.\nNo gastes raíces en él: déjalo pasar.";
            if (target.kind == ElementKind.DistractorPlaga)
                return "¡Atención! La PLAGA es un distractor dañino.\nEvita dispararle para conservar tus raíces.";

            switch (target.kind)
            {
                case ElementKind.Agua:
                    return "Usaste raíz " + usedAmmo.ToString().ToUpper() + ", pero el objetivo era AGUA.\nUsa la Raíz [1] AGUA (azul) para hidratar el brote.";
                case ElementKind.Sol:
                    return "Usaste raíz " + usedAmmo.ToString().ToUpper() + ", pero el objetivo era SOL.\nUsa la Raíz [2] SOL (amarilla) para captar energía lumínica.";
                default:
                    return "Usaste raíz " + usedAmmo.ToString().ToUpper() + ", pero el objetivo era TIERRA.\nUsa la Raíz [3] TIERRA (café) para absorber minerales del suelo.";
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
                TriggerGameOver("Te quedaste sin raíces antes de absorber los " + TargetHitsToWin + " elementos necesarios.");
            }
        }

        private void TriggerVictory()
        {
            state = GameState.LevelComplete;
            Time.timeScale = 0f;
            score += ammoRemaining * 25; // Efficiency bonus
            UpdateHUD();
            modals.ShowLevelComplete(
                score,
                elapsedSeconds,
                "¡El brote absorbió Agua, Sol y Tierra con éxito!\nAhora es fuerte y está listo para activar el flujo de savia y florecer."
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

        private void UpdateHUD()
        {
            if (hudScoreText != null) hudScoreText.text = "Pts: " + score;
            if (hudAmmoText != null)
            {
                hudAmmoText.text = "Raíces: " + ammoRemaining;
                hudAmmoText.color = ammoRemaining <= 4 ? UIFactory.RedDanger : UIFactory.YellowAccent;
            }
            if (hudProgressText != null) hudProgressText.text = string.Format("Meta: {0}/{1}", hitsCorrect, TargetHitsToWin);
            if (hudHealthText != null)
            {
                string hearts = new string('♥', Mathf.Max(0, health)) + new string('♡', Mathf.Max(0, MaxHealth - health));
                hudHealthText.text = "Hojas: " + hearts;
            }
        }
    }
}
