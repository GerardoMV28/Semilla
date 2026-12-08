using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;
using MisionBotanica.UI;

namespace MisionBotanica.Level3
{
    /// <summary>
    /// Level 3 - Puzzle (Rompecabezas de 30 piezas + Flujo de Savia A->B + Animación de Floración):
    /// 6x5 = 30-piece botanical jigsaw showing the Seed in the soil, Roots, Stem, Leaves, Bud, and Sun.
    /// Players drag/drop or click-swap pieces with zero time pressure, receive cause-effect hints,
    /// fill the sap flow meter from Point A (Soil/Seed) to Point B (Flower/Sun), and watch an
    /// animated blooming finale when the 30 pieces connect!
    /// </summary>
    public class Level3Manager : MonoBehaviour
    {
        private const int Cols = 6;
        private const int Rows = 5;
        private const int TotalPieces = Cols * Rows; // 30 pieces

        private GameState state = GameState.Playing;
        private LevelModalController modals;
        private Camera mainCam;

        private Sprite fullArtworkSprite;
        private readonly Sprite[] pieceSprites = new Sprite[TotalPieces];
        private readonly JigsawTileUI[] tiles = new JigsawTileUI[TotalPieces];

        // UI references
        private RectTransform boardRoot;
        private Image seamlessArtworkOverlay;
        private RectTransform bloomFlowerRect;
        private Image bloomFlowerImage;
        private RectTransform sunShimmerRect;
        private Image sunShimmerImage;

        private Image sapMeterFill;
        private readonly Image[] rowLamps = new Image[Rows];
        private GameObject referenceCard;
        private Text progressText;
        private Text movesText;
        private Text feedbackText;

        private JigsawTileUI selectedTile;
        private bool isAnimatingWin;
        private int moveCount;
        private int hintCount;
        private float elapsedSeconds; // Informational only — no countdown pressure

        private readonly Color skyGrey = new Color(0.22f, 0.26f, 0.30f, 1f);
        private readonly Color skyBloomed = new Color(0.29f, 0.62f, 0.56f, 1f);
        private Color targetSkyColor;

        private static readonly string[] RowLayerHints =
        {
            "Sol y Flor (Fila superior · Punto B): La luz del sol impulsa la apertura de la flor.",
            "Hojas superiores (Fila 2): Las hojas captan luz solar para hacer fotosíntesis.",
            "Tallo y hojas medias (Fila 3): El tallo transporta la savia desde el suelo hacia arriba.",
            "Superficie y pasto (Fila 4): El tallo emerge de la tierra fértil hacia la luz.",
            "Semilla y Raíces en la tierra (Fila inferior · Punto A): Todo inicia cuando la semilla absorbe agua."
        };

        private void Start()
        {
            Time.timeScale = 1f;
            SaveSystem.MarkGameStarted();
            AudioManager.EnsureInstance().PlayMusic("bgm_level3");

            targetSkyColor = skyGrey;
            SetupCamera();
            SliceArtworkInto30Pieces();
            BuildUI();
            ScrambleBoard();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (state == GameState.Playing && !isAnimatingWin) PauseGame();
                else if (state == GameState.Paused) ResumeGame();
            }

            if (state == GameState.Playing && !isAnimatingWin)
            {
                elapsedSeconds += Time.deltaTime;
            }

            if (mainCam != null)
            {
                mainCam.backgroundColor = Color.Lerp(mainCam.backgroundColor, targetSkyColor, Time.deltaTime * 2.5f);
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
            mainCam.backgroundColor = skyGrey;
            GameAssets.CreateAmbientLeaves(null, new Vector3(0, 6f, 0), 18f);
        }

        private void SliceArtworkInto30Pieces()
        {
            fullArtworkSprite = GameAssets.GetSprite("puzzle_scene_base");
            if (fullArtworkSprite == null || fullArtworkSprite.texture == null)
            {
                Debug.LogError("[Misión Botánica] No se encontró Assets/Resources/Sprites/puzzle_scene_base.png");
                return;
            }

            Texture2D tex = fullArtworkSprite.texture;
            float tileW = tex.width / (float)Cols;
            float tileH = tex.height / (float)Rows;

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    int idx = r * Cols + c;
                    // Unity Texture2D y=0 is bottom, while grid row=0 is top
                    float px = c * tileW;
                    float py = (Rows - 1 - r) * tileH;
                    pieceSprites[idx] = Sprite.Create(
                        tex,
                        new Rect(px, py, tileW, tileH),
                        new Vector2(0.5f, 0.5f),
                        100f
                    );
                }
            }
        }

        private void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("Level3Canvas", 10);

            // Top HUD Bar (No countdown timer — purely reasoning-based!)
            var topBar = UIFactory.CreatePanel(canvas.transform, "TopHUD", UIFactory.PanelDark, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -70), new Vector2(-16, -12));
            UIFactory.CreateFixedText(topBar, "LvlName", "NIVEL 3: ROMPECABEZAS (30 PIEZAS)", 19, UIFactory.GreenBright, new Vector2(390, 38), new Vector2(-405, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
            progressText = UIFactory.CreateFixedText(topBar, "Prog", "Conectadas: 0/30", 19, UIFactory.YellowAccent, new Vector2(210, 38), new Vector2(-70, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            movesText = UIFactory.CreateFixedText(topBar, "Moves", "Movimientos: 0", 18, Color.white, new Vector2(180, 38), new Vector2(130, 0), TextAnchor.MiddleCenter);
            UIFactory.CreateFixedText(topBar, "Mode", "Sin límite de tiempo", 15, new Color(0.78f, 0.88f, 0.82f), new Vector2(180, 34), new Vector2(330, 0), TextAnchor.MiddleCenter);
            UIFactory.CreateButton(topBar, "BtnPause", "Pausa [Esc]", new Vector2(135, 38), new Vector2(520, 0), UIFactory.GreyMuted, PauseGame, 16);

            // --- LEFT PANEL: Sap Flow Energy Gauge (Punto A -> Punto B) ---
            var leftPanel = UIFactory.CreateCenteredPanel(canvas.transform, "SapFlowPanel", UIFactory.PanelDark, new Vector2(228, 504), new Vector2(-490, 4));
            UIFactory.CreateFixedText(leftPanel, "Title", "FLUJO DE SAVIA", 17, UIFactory.GreenBright, new Vector2(204, 28), new Vector2(0, 224), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Point B badge (top)
            var badgeB = UIFactory.CreateCenteredPanel(leftPanel, "PointB", UIFactory.YellowAccent, new Vector2(194, 48), new Vector2(0, 174));
            UIFactory.CreateText(badgeB, "LblB", "PUNTO B: Flor y Sol", 14, new Color(0.14f, 0.16f, 0.18f), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Vertical sap tube
            var tubeBg = UIFactory.CreateCenteredPanel(leftPanel, "TubeBg", new Color(0.10f, 0.13f, 0.16f, 1f), new Vector2(26, 270), new Vector2(-56, 0));
            var fillRt = UIFactory.CreatePanel(tubeBg, "TubeFill", UIFactory.GreenBright, Vector2.zero, new Vector2(1f, 0f), new Vector2(3, 3), new Vector2(-3, -3), true);
            sapMeterFill = fillRt.GetComponent<Image>();

            // 5 row stage indicators (from top row 0 to bottom row 4)
            string[] stageNames = { "5. Sol y Flor", "4. Hojas", "3. Tallo", "2. Brote", "1. Semilla" };
            for (int r = 0; r < Rows; r++)
            {
                float y = 104f - r * 52f;
                var lampRt = UIFactory.CreateCenteredPanel(leftPanel, "Lamp_" + r, UIFactory.GreyMuted, new Vector2(118, 36), new Vector2(32, y));
                rowLamps[r] = lampRt.GetComponent<Image>();
                UIFactory.CreateText(lampRt, "Lbl", stageNames[r], 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            }

            // Point A badge (bottom)
            var badgeA = UIFactory.CreateCenteredPanel(leftPanel, "PointA", UIFactory.BlueAccent, new Vector2(194, 48), new Vector2(0, -174));
            UIFactory.CreateText(badgeA, "LblA", "PUNTO A: Semilla", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

            UIFactory.CreateFixedText(leftPanel, "TipA", "Arrastra o haz clic en 2 piezas para unir la planta.", 13, new Color(0.82f, 0.88f, 0.85f), new Vector2(204, 44), new Vector2(0, -222), TextAnchor.MiddleCenter);

            // --- CENTER BOARD: 6x5 = 30 Pieces (600 x 500 px) ---
            boardRoot = UIFactory.CreateCenteredPanel(canvas.transform, "PuzzleBoard", new Color(0.12f, 0.15f, 0.18f, 0.96f), new Vector2(616, 516), new Vector2(-40, 4));

            float tileSize = 100f;
            float startX = -((Cols - 1) * tileSize) * 0.5f;
            float startY = ((Rows - 1) * tileSize) * 0.5f;

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    int idx = r * Cols + c;
                    Vector2 pos = new Vector2(startX + c * tileSize, startY - r * tileSize);
                    var tileRt = UIFactory.CreateCenteredPanel(boardRoot, "Tile_" + idx, UIFactory.GreyMuted, new Vector2(tileSize, tileSize), pos);
                    var tile = tileRt.gameObject.AddComponent<JigsawTileUI>();
                    tile.Initialize(idx, tileRt);
                    tile.OnTileClicked = HandleTileClicked;
                    tile.OnTileDraggedOnto = HandleTileSwap;
                    tiles[idx] = tile;
                }
            }

            // Seamless full artwork overlay + Blooming flower animation layer (hidden until solved!)
            var fullGo = new GameObject("SeamlessArtworkOverlay");
            fullGo.transform.SetParent(boardRoot, false);
            var fullRt = fullGo.AddComponent<RectTransform>();
            fullRt.anchorMin = new Vector2(0.5f, 0.5f);
            fullRt.anchorMax = new Vector2(0.5f, 0.5f);
            fullRt.sizeDelta = new Vector2(600f, 500f);
            fullRt.anchoredPosition = Vector2.zero;
            seamlessArtworkOverlay = fullGo.AddComponent<Image>();
            seamlessArtworkOverlay.sprite = fullArtworkSprite;
            seamlessArtworkOverlay.color = new Color(1f, 1f, 1f, 0f);
            seamlessArtworkOverlay.raycastTarget = false;

            // Sun shimmer over the sun in top-right (normX=735/900 -> +190px, normY=1-130/750 -> +163px)
            sunShimmerImage = UIFactory.CreateImage(boardRoot, "SunShimmer", "circle_soft", new Vector2(210, 210), new Vector2(190f, 163f), new Color(1f, 0.94f, 0.45f, 0f));
            sunShimmerImage.raycastTarget = false;
            sunShimmerRect = sunShimmerImage.rectTransform;

            // Radiant blooming flower right over the bud (normX=435/900 -> -10px, normY=1-168/750 -> +138px)
            bloomFlowerImage = UIFactory.CreateImage(boardRoot, "BloomFlowerAnim", "puzzle_flower_bloom", new Vector2(175, 175), new Vector2(-10f, 138f), new Color(1f, 1f, 1f, 0f));
            bloomFlowerImage.raycastTarget = false;
            bloomFlowerRect = bloomFlowerImage.rectTransform;
            bloomFlowerRect.localScale = Vector3.zero;

            // --- RIGHT PANEL: Reference Guide & Controls ---
            var rightPanel = UIFactory.CreateCenteredPanel(canvas.transform, "ControlsPanel", UIFactory.PanelDark, new Vector2(290, 504), new Vector2(445, 4));
            UIFactory.CreateFixedText(rightPanel, "RTitle", "IMAGEN GUÍA", 17, UIFactory.YellowAccent, new Vector2(260, 26), new Vector2(0, 224), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Preview card (toggleable)
            var refRt = UIFactory.CreateCenteredPanel(rightPanel, "ReferencePreview", new Color(0.10f, 0.13f, 0.16f, 1f), new Vector2(252, 210), new Vector2(0, 96));
            referenceCard = refRt.gameObject;
            var refImg = UIFactory.CreateImage(refRt, "RefArt", "puzzle_scene_base", new Vector2(240, 200), Vector2.zero);
            refImg.raycastTarget = false;

            UIFactory.CreateButton(rightPanel, "BtnToggleRef", "Ocultar / Ver Guía", new Vector2(244, 42), new Vector2(0, -34), UIFactory.GreyMuted, () =>
            {
                if (referenceCard != null)
                    referenceCard.SetActive(!referenceCard.activeSelf);
            }, 16);

            UIFactory.CreateButton(rightPanel, "BtnHint", "Pedir Pista Educativa", new Vector2(244, 44), new Vector2(0, -88), UIFactory.BlueAccent, ShowEducationalHint, 16);

            UIFactory.CreateButton(rightPanel, "BtnCheck", "Validar Conexiones", new Vector2(244, 44), new Vector2(0, -142), UIFactory.GreenPrimary, ValidateCurrentConnections, 16);

            UIFactory.CreateButton(rightPanel, "BtnReset", "Mezclar / Reiniciar", new Vector2(244, 42), new Vector2(0, -196), new Color(0.55f, 0.38f, 0.28f, 1f), () =>
            {
                if (!isAnimatingWin && state == GameState.Playing)
                    ScrambleBoard();
            }, 16);

            // --- BOTTOM FEEDBACK BANNER ---
            var bottomBar = UIFactory.CreatePanel(canvas.transform, "FeedbackBar", UIFactory.PanelDark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-600, 12), new Vector2(600, 74));
            feedbackText = UIFactory.CreateText(
                bottomBar,
                "FeedbackTxt",
                "Arma el rompecabezas de 30 piezas (semilla, tierra, planta y sol). Las piezas en su lugar correcto se fijan con savia verde.",
                17,
                UIFactory.YellowAccent,
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );

            // Shared Modals (Pause, Options, Level Complete)
            var modalGo = new GameObject("LevelModals");
            modals = modalGo.AddComponent<LevelModalController>();
            modals.Initialize(canvas, 3, ResumeGame, () => SceneManager.LoadScene(SceneNames.Level3));
        }

        private void ScrambleBoard()
        {
            // Reset bloom visuals
            seamlessArtworkOverlay.color = new Color(1f, 1f, 1f, 0f);
            bloomFlowerImage.color = new Color(1f, 1f, 1f, 0f);
            bloomFlowerRect.localScale = Vector3.zero;
            sunShimmerImage.color = new Color(1f, 0.94f, 0.45f, 0f);
            targetSkyColor = skyGrey;

            int[] order = new int[TotalPieces];
            for (int i = 0; i < TotalPieces; i++) order[i] = i;

            // Fisher-Yates shuffle ensuring no piece starts already in its solved slot (pure scramble!)
            for (int i = TotalPieces - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = order[i];
                order[i] = order[j];
                order[j] = tmp;
            }
            // Fix any accidental fixed points so all 30 pieces are genuinely ready to place
            for (int i = 0; i < TotalPieces; i++)
            {
                if (order[i] == i)
                {
                    int swapWith = (i + 1) % TotalPieces;
                    int tmp = order[i];
                    order[i] = order[swapWith];
                    order[swapWith] = tmp;
                }
            }

            for (int i = 0; i < TotalPieces; i++)
            {
                tiles[i].SetPiece(order[i], pieceSprites[order[i]], lockIfCorrect: false);
                tiles[i].SetSapWaveLit(false);
            }

            selectedTile = null;
            moveCount = 0;
            UpdateProgressUI();
            SetFeedback("¡Rompecabezas de 30 piezas listo! Arrastra o haz clic en dos piezas para conectar la semilla, la planta y el sol.", UIFactory.YellowAccent);
        }

        private void HandleTileClicked(JigsawTileUI clicked)
        {
            if (state != GameState.Playing || isAnimatingWin) return;
            if (clicked.isLocked)
            {
                SetFeedback("Esa pieza ya está conectada con savia verde (✓). Elige una pieza desordenada.", UIFactory.GreenBright);
                return;
            }

            ClearAllHints();
            AudioManager.EnsureInstance().PlaySfx("sfx_ui_click");

            if (selectedTile == null)
            {
                selectedTile = clicked;
                selectedTile.SetSelected(true);
            }
            else if (selectedTile == clicked)
            {
                selectedTile.SetSelected(false);
                selectedTile = null;
            }
            else
            {
                SwapTiles(selectedTile, clicked);
                selectedTile = null;
            }
        }

        private void HandleTileSwap(JigsawTileUI a, JigsawTileUI b)
        {
            if (state != GameState.Playing || isAnimatingWin) return;
            if (a.isLocked || b.isLocked) return;

            if (selectedTile != null)
            {
                selectedTile.SetSelected(false);
                selectedTile = null;
            }
            ClearAllHints();
            SwapTiles(a, b);
        }

        private void SwapTiles(JigsawTileUI a, JigsawTileUI b)
        {
            int idA = a.pieceId;
            int idB = b.pieceId;

            a.SetPiece(idB, pieceSprites[idB], lockIfCorrect: true);
            b.SetPiece(idA, pieceSprites[idA], lockIfCorrect: true);

            moveCount++;

            bool lockedAny = a.isLocked || b.isLocked;
            if (a.isLocked) a.TriggerFlash(UIFactory.GreenBright, 0.5f);
            if (b.isLocked) b.TriggerFlash(UIFactory.GreenBright, 0.5f);

            int correctCount = CountCorrectPieces();
            UpdateProgressUI();

            if (lockedAny)
            {
                float pitch = 0.88f + (correctCount / (float)TotalPieces) * 0.55f;
                AudioManager.EnsureInstance().PlaySfx("sfx_sap_step", pitch);
                SetFeedback("¡Pieza conectada! (" + correctCount + "/30) La savia avanza hacia la flor.", UIFactory.GreenBright);
            }
            else
            {
                AudioManager.EnsureInstance().PlaySfx("sfx_collect_water", 1.05f);
                SetFeedback("Piezas intercambiadas. Observa los colores del suelo, las hojas y el sol para ubicarlas.", Color.white);
            }

            if (correctCount >= TotalPieces)
            {
                StartCoroutine(PlayBloomCelebrationCoroutine());
            }
        }

        private void ValidateCurrentConnections()
        {
            if (state != GameState.Playing || isAnimatingWin) return;
            ClearAllHints();

            int correct = 0;
            for (int i = 0; i < TotalPieces; i++)
            {
                if (tiles[i].pieceId == i)
                {
                    tiles[i].isLocked = true;
                    tiles[i].RefreshVisual();
                    tiles[i].TriggerFlash(UIFactory.GreenBright, 0.45f);
                    correct++;
                }
                else
                {
                    tiles[i].TriggerFlash(UIFactory.RedDanger, 0.45f);
                }
            }

            UpdateProgressUI();
            if (correct >= TotalPieces)
            {
                StartCoroutine(PlayBloomCelebrationCoroutine());
            }
            else
            {
                AudioManager.EnsureInstance().PlaySfx("sfx_ui_click", 0.9f);
                SetFeedback("Validación: " + correct + "/30 piezas en su lugar correcto (verde). Faltan " + (TotalPieces - correct) + " piezas (destello rojo).", UIFactory.YellowAccent);
            }
        }

        private void ShowEducationalHint()
        {
            if (state != GameState.Playing || isAnimatingWin) return;
            ClearAllHints();
            if (selectedTile != null)
            {
                selectedTile.SetSelected(false);
                selectedTile = null;
            }

            // Prioritize bottom-up biological order (Row 4 Seed/Soil -> Row 3 -> Row 2 -> Row 1 -> Row 0 Sun/Flower)
            int targetSlot = -1;
            for (int r = Rows - 1; r >= 0; r--)
            {
                for (int c = 0; c < Cols; c++)
                {
                    int idx = r * Cols + c;
                    if (tiles[idx].pieceId != idx)
                    {
                        targetSlot = idx;
                        break;
                    }
                }
                if (targetSlot != -1) break;
            }

            if (targetSlot == -1) return;

            int sourceSlot = -1;
            for (int i = 0; i < TotalPieces; i++)
            {
                if (tiles[i].pieceId == targetSlot)
                {
                    sourceSlot = i;
                    break;
                }
            }

            if (sourceSlot == -1) return;

            hintCount++;
            tiles[sourceSlot].SetHint(asSource: true, asTarget: false);
            tiles[targetSlot].SetHint(asSource: false, asTarget: true);
            AudioManager.EnsureInstance().PlaySfx("sfx_collect_sun", 1.0f);

            int targetRow = targetSlot / Cols;
            SetFeedback("Pista (AZUL → DORADO): " + RowLayerHints[targetRow], UIFactory.YellowAccent);
        }

        private void ClearAllHints()
        {
            for (int i = 0; i < TotalPieces; i++)
                tiles[i].ClearHints();
        }

        private int CountCorrectPieces()
        {
            int count = 0;
            for (int i = 0; i < TotalPieces; i++)
            {
                if (tiles[i].pieceId == i) count++;
            }
            return count;
        }

        private void UpdateProgressUI()
        {
            int correct = CountCorrectPieces();
            float ratio = correct / (float)TotalPieces;

            if (progressText != null) progressText.text = string.Format("Conectadas: {0}/{1}", correct, TotalPieces);
            if (movesText != null) movesText.text = "Movimientos: " + moveCount;

            if (sapMeterFill != null)
                sapMeterFill.rectTransform.anchorMax = new Vector2(1f, ratio);

            // Light up each biological layer lamp as its row of 6 pieces is completed
            for (int r = 0; r < Rows; r++)
            {
                bool rowDone = true;
                for (int c = 0; c < Cols; c++)
                {
                    int idx = r * Cols + c;
                    if (tiles[idx].pieceId != idx) { rowDone = false; break; }
                }
                if (rowLamps[r] != null)
                    rowLamps[r].color = rowDone ? UIFactory.GreenPrimary : UIFactory.GreyMuted;
            }

            // World background gently warms as puzzle gets solved
            targetSkyColor = Color.Lerp(skyGrey, skyBloomed, ratio * 0.7f);
        }

        private IEnumerator PlayBloomCelebrationCoroutine()
        {
            isAnimatingWin = true;
            ClearAllHints();
            if (selectedTile != null)
            {
                selectedTile.SetSelected(false);
                selectedTile = null;
            }

            // Phase 1: Luminous sap wave rises row-by-row from Point A (Row 4: Seed) to Point B (Row 0: Flower & Sun)
            SetFeedback("¡30/30 PIEZAS COMPLETAS! La savia fluye desde la semilla en la tierra hasta la flor...", UIFactory.GreenBright);
            for (int r = Rows - 1; r >= 0; r--)
            {
                for (int c = 0; c < Cols; c++)
                {
                    tiles[r * Cols + c].SetSapWaveLit(true);
                }
                int step = (Rows - 1) - r;
                AudioManager.EnsureInstance().PlaySfx("sfx_sap_step", 0.90f + step * 0.16f);
                yield return new WaitForSeconds(0.28f);
            }

            // Phase 2: Dissolve tile grid lines into seamless illustration + brighten sky
            targetSkyColor = skyBloomed;
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / 0.45f);
                seamlessArtworkOverlay.color = new Color(1f, 1f, 1f, p);
                yield return null;
            }

            // Phase 3: Animated blooming flower opening + sunbeams + petal/leaf particles!
            SetFeedback("¡LA PLANTA ESTÁ FLORECIENDO! La vida regresa al planeta entero.", UIFactory.YellowAccent);
            AudioManager.EnsureInstance().PlaySfx("sfx_collect_sun", 1.15f);
            GameAssets.SpawnBurst(new Vector3(-0.2f, 1.8f, 0f), UIFactory.YellowAccent, 28, "circle_soft", 4.8f);
            GameAssets.SpawnBurst(new Vector3(-0.2f, 1.2f, 0f), UIFactory.GreenBright, 26, "leaf_particle", 4.5f);

            float bloomDur = 1.9f;
            float bt = 0f;
            while (bt < bloomDur)
            {
                bt += Time.deltaTime;
                float u = Mathf.Clamp01(bt / bloomDur);

                // Elastic ease-out scale for blooming petals
                float overshoot = 1f + Mathf.Sin(u * Mathf.PI) * 0.22f * (1f - u * 0.5f);
                float scale = Mathf.SmoothStep(0.05f, 1.08f, Mathf.Min(1f, u * 1.45f)) * overshoot;
                bloomFlowerRect.localScale = Vector3.one * scale;
                bloomFlowerRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-55f, 0f, Mathf.SmoothStep(0f, 1f, u)) + Mathf.Sin(bt * 4f) * 3.5f);
                bloomFlowerImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(u * 2.5f));

                // Sun radiant pulse
                float sunPulse = 0.85f + Mathf.Sin(bt * 6f) * 0.18f;
                sunShimmerRect.localScale = Vector3.one * sunPulse;
                sunShimmerImage.color = new Color(1f, 0.94f, 0.45f, 0.45f * Mathf.Clamp01(u * 2f));

                yield return null;
            }

            // Extra joyous leaf & pollen celebration burst
            GameAssets.SpawnBurst(new Vector3(0f, 0.5f, 0f), UIFactory.GreenBright, 36, "leaf_particle", 5.5f);
            GameAssets.SpawnBurst(new Vector3(1.5f, 2.2f, 0f), UIFactory.YellowAccent, 26, "circle_soft", 4.6f);
            yield return new WaitForSeconds(0.55f);

            // Phase 4: Level Complete Modal
            state = GameState.LevelComplete;
            int finalScore = Mathf.Max(600, 1800 - moveCount * 10 - hintCount * 35);
            modals.ShowLevelComplete(
                finalScore,
                elapsedSeconds,
                "¡Armaste las 30 piezas del ciclo botánico!\nLa semilla echó raíces, la savia subió por el tallo y la flor abrió sus pétalos bajo el sol."
            );
            isAnimatingWin = false;
        }

        private void SetFeedback(string msg, Color color)
        {
            if (feedbackText == null) return;
            feedbackText.text = msg;
            feedbackText.color = color;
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
    }
}
