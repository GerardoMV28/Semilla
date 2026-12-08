using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;
using MisionBotanica.UI;

namespace MisionBotanica.Level3
{
    /// <summary>
    /// Level 3 - Puzzle (La Floración):
    /// Order the 5 biological growth phases (Semilla -> Raíz -> Tallo -> Hoja -> Flor)
    /// by swapping/dragging pieces AND rotating their sap pipes so energy flows from
    /// Point A (Suelo) to Point B (Flor).
    /// Reasoning-focused: no countdown timer pressure and non-punitive Game Over (justified in README).
    /// </summary>
    public class Level3Manager : MonoBehaviour
    {
        private GameState state = GameState.Playing;
        private LevelModalController modals;
        private Camera mainCam;

        private GrowthPhaseData[] orderedPhases;
        private readonly PuzzleSlotView[] slots = new PuzzleSlotView[5];
        private readonly Image[] bridgePipes = new Image[6]; // A->0, 0->1, 1->2, 2->3, 3->4, 4->B
        private Image pointAImage;
        private Image pointBImage;
        private Text feedbackText;
        private Text movesText;
        private Button validateButton;

        private PuzzleSlotView selectedSlot;
        private bool isValidating;
        private int moveCount;
        private int hintCount;
        private float elapsedSeconds; // Recorded only for informational stats on Level Complete

        private readonly Color skyGrey = new Color(0.24f, 0.28f, 0.32f, 1f);
        private readonly Color skyBloomed = new Color(0.32f, 0.64f, 0.56f, 1f);
        private Color targetSkyColor;

        private void Start()
        {
            Time.timeScale = 1f;
            SaveSystem.MarkGameStarted();
            AudioManager.EnsureInstance().PlayMusic("bgm_level3");

            targetSkyColor = skyGrey;
            SetupCamera();
            InitPhaseData();
            BuildUI();
            ScrambleBoard();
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

                if (Input.GetKeyDown(KeyCode.R) && selectedSlot != null && !isValidating)
                {
                    RotateSlot(selectedSlot);
                }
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

        private void InitPhaseData()
        {
            orderedPhases = new[]
            {
                new GrowthPhaseData
                {
                    orderIndex = 0,
                    title = "SEMILLA",
                    roleDesc = "Origen de la vida en el suelo",
                    spriteName = "puzzle_semilla",
                    causeEffectHint = "Todo ciclo vegetal inicia con la SEMILLA en contacto con el suelo húmedo (Punto A)."
                },
                new GrowthPhaseData
                {
                    orderIndex = 1,
                    title = "RAÍZ",
                    roleDesc = "Absorbe agua y minerales",
                    spriteName = "puzzle_raiz",
                    causeEffectHint = "Después de la Semilla debe brotar la RAÍZ para absorber el agua y fijarse al suelo."
                },
                new GrowthPhaseData
                {
                    orderIndex = 2,
                    title = "TALLO",
                    roleDesc = "Sube la savia a la planta",
                    spriteName = "puzzle_tallo",
                    causeEffectHint = "La Raíz se conecta al TALLO, que conduce la savia hacia la parte superior."
                },
                new GrowthPhaseData
                {
                    orderIndex = 3,
                    title = "HOJA",
                    roleDesc = "Capta luz y hace fotosíntesis",
                    spriteName = "puzzle_hoja",
                    causeEffectHint = "A partir del Tallo nacen las HOJAS para realizar la fotosíntesis con la luz solar."
                },
                new GrowthPhaseData
                {
                    orderIndex = 4,
                    title = "FLOR",
                    roleDesc = "Florece y renueva el planeta",
                    spriteName = "puzzle_flor",
                    causeEffectHint = "Al final, con la energía de las Hojas, abre la FLOR conectada al Punto B."
                }
            };
        }

        private void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("Level3Canvas", 10);

            // Top HUD bar (NO countdown timer - purely reasoning-based!)
            var topBar = UIFactory.CreatePanel(canvas.transform, "TopHUD", UIFactory.PanelDark, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -74), new Vector2(-16, -12));
            UIFactory.CreateFixedText(topBar, "LvlName", "NIVEL 3: PUZZLE DE SAVIA", 20, UIFactory.GreenBright, new Vector2(310, 40), new Vector2(-445, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
            movesText = UIFactory.CreateFixedText(topBar, "Moves", "Movimientos: 0", 19, UIFactory.YellowAccent, new Vector2(200, 40), new Vector2(-80, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.CreateFixedText(topBar, "Mode", "Modo Razonamiento (Sin límite de tiempo)", 16, new Color(0.82f, 0.90f, 0.85f), new Vector2(330, 36), new Vector2(215, 0), TextAnchor.MiddleCenter);
            UIFactory.CreateButton(topBar, "BtnPause", "Pausa [Esc]", new Vector2(135, 40), new Vector2(520, 0), UIFactory.GreyMuted, PauseGame, 16);

            // Instructions header
            var instrPanel = UIFactory.CreatePanel(canvas.transform, "Instructions", UIFactory.PanelDark, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-560, -148), new Vector2(560, -86));
            UIFactory.CreateText(
                instrPanel,
                "InstrTxt",
                "Ordena las fases de crecimiento de izquierda (A) a derecha (B) para que fluya la savia.\n" +
                "• Arrastra o haz Clic Izquierdo en dos piezas para intercambiarlas   • Clic Derecho o tecla [R] para rotar el conducto.",
                16,
                new Color(0.92f, 0.96f, 0.93f),
                TextAnchor.MiddleCenter
            );

            // Circuit Board Center Area
            var board = UIFactory.CreateCenteredPanel(canvas.transform, "CircuitBoard", new Color(0.14f, 0.18f, 0.21f, 0.78f), new Vector2(1210, 310), new Vector2(0, 12));

            // Point A (Source) on far left
            var nodeA = UIFactory.CreateCenteredPanel(board, "PointA", UIFactory.BlueAccent, new Vector2(118, 175), new Vector2(-530, 0));
            pointAImage = nodeA.GetComponent<Image>();
            UIFactory.CreateImage(nodeA, "IconA", "water_drop", new Vector2(54, 54), new Vector2(0, 32));
            UIFactory.CreateFixedText(nodeA, "LblA", "PUNTO A\nSuelo y\nSavia", 15, Color.white, new Vector2(108, 72), new Vector2(0, -34), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Point B (Destination) on far right
            var nodeB = UIFactory.CreateCenteredPanel(board, "PointB", UIFactory.GreyMuted, new Vector2(118, 175), new Vector2(530, 0));
            pointBImage = nodeB.GetComponent<Image>();
            UIFactory.CreateImage(nodeB, "IconB", "sun_ray", new Vector2(54, 54), new Vector2(0, 32));
            UIFactory.CreateFixedText(nodeB, "LblB", "PUNTO B\nPlaneta\nVivo", 15, Color.white, new Vector2(108, 72), new Vector2(0, -34), TextAnchor.MiddleCenter, FontStyle.Bold);

            // 6 connecting bridges between A -> 0 -> 1 -> 2 -> 3 -> 4 -> B
            float[] slotXs = { -352f, -176f, 0f, 176f, 352f };
            float[] bridgeXs = { -446f, -264f, -88f, 88f, 264f, 446f };
            for (int b = 0; b < 6; b++)
            {
                var br = UIFactory.CreateCenteredPanel(board, "Bridge_" + b, new Color(0.32f, 0.37f, 0.42f, 1f), new Vector2(36, 16), new Vector2(bridgeXs[b], 14));
                bridgePipes[b] = br.GetComponent<Image>();
            }

            // 5 interactive puzzle slots
            for (int i = 0; i < 5; i++)
            {
                var slotRt = UIFactory.CreateCenteredPanel(board, "Slot_" + i, UIFactory.GreyMuted, new Vector2(162, 240), new Vector2(slotXs[i], 0));
                var slot = slotRt.gameObject.AddComponent<PuzzleSlotView>();
                slot.BuildVisuals(i, slotRt);
                slot.OnLeftClicked = HandleSlotLeftClick;
                slot.OnRightClicked = HandleSlotRightClick;
                slot.OnDraggedOnto = HandleSlotSwap;
                slots[i] = slot;
            }

            // Bottom Action & Feedback Panel
            var bottomPanel = UIFactory.CreatePanel(canvas.transform, "BottomPanel", UIFactory.PanelDark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-590, 16), new Vector2(590, 168));

            feedbackText = UIFactory.CreateFixedText(
                bottomPanel,
                "Feedback",
                "Conecta las 5 fases en orden lógico y alinea todos los conductos (↔), luego presiona «Probar Flujo de Savia».",
                18,
                UIFactory.YellowAccent,
                new Vector2(1120, 62),
                new Vector2(0, 34),
                TextAnchor.MiddleCenter,
                FontStyle.Bold
            );

            validateButton = UIFactory.CreateButton(bottomPanel, "BtnValidate", "▶ Probar Flujo de Savia", new Vector2(310, 50), new Vector2(-240, -34), UIFactory.GreenPrimary, () =>
            {
                if (!isValidating && state == GameState.Playing)
                    StartCoroutine(ValidateFlowCoroutine());
            }, 20);

            UIFactory.CreateButton(bottomPanel, "BtnHint", "Pedir Pista", new Vector2(180, 48), new Vector2(45, -34), UIFactory.BlueAccent, GiveNextHint, 18);

            UIFactory.CreateButton(bottomPanel, "BtnRotate", "Rotar Seleccionada [R]", new Vector2(220, 48), new Vector2(265, -34), new Color(0.58f, 0.48f, 0.20f, 1f), () =>
            {
                if (selectedSlot != null && !isValidating) RotateSlot(selectedSlot);
                else SetFeedback("Selecciona una pieza con clic izquierdo o haz clic derecho directamente sobre ella para rotarla.", UIFactory.YellowAccent);
            }, 16);

            UIFactory.CreateButton(bottomPanel, "BtnReset", "Reiniciar Circuito", new Vector2(185, 48), new Vector2(485, -34), UIFactory.GreyMuted, () =>
            {
                if (!isValidating && state == GameState.Playing) ScrambleBoard();
            }, 16);

            // Shared Modals
            var modalGo = new GameObject("LevelModals");
            modals = modalGo.AddComponent<LevelModalController>();
            modals.Initialize(canvas, 3, ResumeGame, () => SceneManager.LoadScene(SceneNames.Level3));
        }

        private void ScrambleBoard()
        {
            // Guaranteed non-trivial scrambled order (never starts solved)
            int[] perm = { 2, 4, 0, 3, 1 };
            // Fisher-Yates shuffle then ensure not identity
            for (int i = perm.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = perm[i];
                perm[i] = perm[j];
                perm[j] = tmp;
            }
            if (perm[0] == 0 && perm[1] == 1 && perm[2] == 2)
            {
                int tmp = perm[0];
                perm[0] = perm[3];
                perm[3] = tmp;
            }

            // Guarantee at least 2 rotated pipes to engage rotation mechanic
            int[] rots = { 1, 0, 1, 0, 1 };
            for (int i = 0; i < 5; i++)
            {
                slots[i].SetContent(orderedPhases[perm[i]], rots[i]);
                slots[i].SetSelected(false);
                slots[i].SetFlowState(0);
            }

            selectedSlot = null;
            moveCount = 0;
            ResetBridgeVisuals();
            UpdateMovesText();
            SetFeedback("Piezas mezcladas. Ordena el ciclo de vida y alinea los conductos (↔) para activar la savia.", UIFactory.YellowAccent);
        }

        private void HandleSlotLeftClick(PuzzleSlotView clicked)
        {
            if (state != GameState.Playing || isValidating) return;

            AudioManager.EnsureInstance().PlaySfx("sfx_ui_click");
            ResetFlowHighlights();

            if (selectedSlot == null)
            {
                selectedSlot = clicked;
                selectedSlot.SetSelected(true);
                SetFeedback("Pieza «" + clicked.phaseData.title + "» seleccionada. Haz clic en otra pieza para intercambiarla, o presiona [R] para rotarla.", Color.white);
            }
            else if (selectedSlot == clicked)
            {
                selectedSlot.SetSelected(false);
                selectedSlot = null;
            }
            else
            {
                SwapSlots(selectedSlot, clicked);
                selectedSlot.SetSelected(false);
                selectedSlot = null;
            }
        }

        private void HandleSlotRightClick(PuzzleSlotView clicked)
        {
            if (state != GameState.Playing || isValidating) return;
            RotateSlot(clicked);
        }

        private void HandleSlotSwap(PuzzleSlotView a, PuzzleSlotView b)
        {
            if (state != GameState.Playing || isValidating) return;
            if (selectedSlot != null)
            {
                selectedSlot.SetSelected(false);
                selectedSlot = null;
            }
            SwapSlots(a, b);
        }

        private void SwapSlots(PuzzleSlotView a, PuzzleSlotView b)
        {
            GrowthPhaseData tmpData = a.phaseData;
            int tmpRot = a.rotationSteps;

            a.SetContent(b.phaseData, b.rotationSteps);
            b.SetContent(tmpData, tmpRot);

            moveCount++;
            UpdateMovesText();
            ResetFlowHighlights();
            AudioManager.EnsureInstance().PlaySfx("sfx_collect_water", 1.1f);
            SetFeedback("Intercambiaste «" + b.phaseData.title + "» y «" + a.phaseData.title + "». ¡Prueba el flujo de savia cuando estés listo!", Color.white);
        }

        private void RotateSlot(PuzzleSlotView slot)
        {
            slot.RotatePipe();
            moveCount++;
            UpdateMovesText();
            ResetFlowHighlights();
            AudioManager.EnsureInstance().PlaySfx("sfx_ui_click", 1.25f);
            SetFeedback(
                slot.IsAligned
                    ? "Conducto de «" + slot.phaseData.title + "» alineado horizontalmente (↔)."
                    : "Conducto de «" + slot.phaseData.title + "» girado verticalmente (↕).",
                slot.IsAligned ? UIFactory.GreenBright : UIFactory.YellowAccent
            );
        }

        private void GiveNextHint()
        {
            if (state != GameState.Playing || isValidating) return;
            hintCount++;
            for (int i = 0; i < 5; i++)
            {
                if (slots[i].phaseData.orderIndex != i)
                {
                    SetFeedback("Pista (Paso " + (i + 1) + "): " + orderedPhases[i].causeEffectHint, UIFactory.YellowAccent);
                    return;
                }
                if (!slots[i].IsAligned)
                {
                    SetFeedback("Pista (Paso " + (i + 1) + "): «" + slots[i].phaseData.title + "» está bien ubicada, solo haz clic derecho o presiona [R] para alinear su conducto (↔).", UIFactory.YellowAccent);
                    return;
                }
            }
            SetFeedback("¡Todo el circuito se ve correcto! Presiona «Probar Flujo de Savia» para activar la floración.", UIFactory.GreenBright);
        }

        private IEnumerator ValidateFlowCoroutine()
        {
            isValidating = true;
            if (validateButton != null) validateButton.interactable = false;
            if (selectedSlot != null)
            {
                selectedSlot.SetSelected(false);
                selectedSlot = null;
            }
            ResetFlowHighlights();

            SetFeedback("Iniciando flujo de savia desde el Punto A...", UIFactory.BlueAccent);
            bridgePipes[0].color = UIFactory.GreenBright;
            yield return new WaitForSeconds(0.28f);

            for (int i = 0; i < 5; i++)
            {
                bool orderCorrect = slots[i].phaseData.orderIndex == i;
                bool pipeAligned = slots[i].IsAligned;

                if (orderCorrect && pipeAligned)
                {
                    slots[i].SetFlowState(1);
                    bridgePipes[i + 1].color = UIFactory.GreenBright;
                    AudioManager.EnsureInstance().PlaySfx("sfx_sap_step", 0.9f + i * 0.14f);
                    SetFeedback("✓ Paso " + (i + 1) + " («" + slots[i].phaseData.title + "»): ¡La savia fluye con fuerza!", UIFactory.GreenBright);
                    yield return new WaitForSeconds(0.40f);
                }
                else
                {
                    slots[i].SetFlowState(2);
                    AudioManager.EnsureInstance().PlaySfx("sfx_hit_wrong");
                    if (!orderCorrect)
                    {
                        SetFeedback(
                            "✗ Flujo detenido en Paso " + (i + 1) + ": colocaste «" + slots[i].phaseData.title + "». " + orderedPhases[i].causeEffectHint,
                            new Color(1f, 0.72f, 0.45f)
                        );
                    }
                    else
                    {
                        SetFeedback(
                            "✗ Flujo bloqueado en Paso " + (i + 1) + ": «" + slots[i].phaseData.title + "» está en orden correcto, pero su conducto está girado (↕). Haz clic derecho para rotarlo.",
                            UIFactory.YellowAccent
                        );
                    }

                    isValidating = false;
                    if (validateButton != null) validateButton.interactable = true;
                    yield break;
                }
            }

            // Entire circuit valid -> Sap reaches Point B!
            pointBImage.color = UIFactory.GreenBright;
            targetSkyColor = skyBloomed;
            GameAssets.SpawnBurst(Vector3.zero, UIFactory.GreenBright, 36, "leaf_particle", 5.2f);
            GameAssets.SpawnBurst(Vector3.zero, UIFactory.YellowAccent, 28, "circle_soft", 4.6f);
            SetFeedback("¡CIRCUITO COMPLETO! La savia llegó a la Flor y devolvió la vida al planeta.", UIFactory.GreenBright);
            yield return new WaitForSeconds(0.95f);

            state = GameState.LevelComplete;
            int finalScore = Mathf.Max(400, 1200 - moveCount * 15 - hintCount * 40);
            modals.ShowLevelComplete(
                finalScore,
                elapsedSeconds,
                "¡Lo lograste! Ordenaste el ciclo completo de crecimiento y la savia iluminó el planeta.\nGracias a ti, la vida volvió a florecer."
            );

            isValidating = false;
        }

        private void ResetFlowHighlights()
        {
            for (int i = 0; i < 5; i++)
                slots[i].SetFlowState(0);
            ResetBridgeVisuals();
        }

        private void ResetBridgeVisuals()
        {
            for (int b = 0; b < 6; b++)
            {
                if (bridgePipes[b] != null)
                    bridgePipes[b].color = new Color(0.32f, 0.37f, 0.42f, 1f);
            }
            if (pointBImage != null) pointBImage.color = UIFactory.GreyMuted;
        }

        private void UpdateMovesText()
        {
            if (movesText != null)
                movesText.text = "Movimientos: " + moveCount;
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
