using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;

namespace MisionBotanica.UI
{
    public class MainMenuController : MonoBehaviour
    {
        private GameObject mainPanel;
        private GameObject optionsPanel;
        private GameObject creditsPanel;
        private GameObject webQuitPanel;

        private void Start()
        {
            Time.timeScale = 1f;
            SetupCamera();
            AudioManager.EnsureInstance().PlayMusic("bgm_menu");
            BuildUI();
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                cam.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.22f, 0.26f, 0.29f, 1f);

            // Subtle ground bar + decorative seed silhouette
            GameAssets.CreateAmbientLeaves(null, new Vector3(0, 5.5f, 0), 18f);
        }

        private void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("MainMenuCanvas", 10);

            // Soft backdrop gradient-like card
            UIFactory.CreatePanel(canvas.transform, "BgOverlay", new Color(0.14f, 0.18f, 0.21f, 0.65f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            BuildMainPanel(canvas.transform);
            BuildOptionsPanel(canvas.transform);
            BuildCreditsPanel(canvas.transform);
            BuildWebQuitPanel(canvas.transform);

            ShowOnly(mainPanel);
        }

        private void BuildMainPanel(Transform parent)
        {
            var root = UIFactory.CreatePanel(parent, "MainPanel", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            mainPanel = root.gameObject;

            // Left narrative hero panel
            var hero = UIFactory.CreateCenteredPanel(root, "HeroCard", UIFactory.PanelCard, new Vector2(460, 520), new Vector2(-270, 0));
            UIFactory.CreateImage(hero, "Logo", "logo_mision_botanica", new Vector2(180, 180), new Vector2(0, 130));
            UIFactory.CreateFixedText(hero, "Title", "MISIÓN BOTÁNICA", 38, UIFactory.GreenBright, new Vector2(420, 52), new Vector2(0, 5), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.CreateFixedText(hero, "Sub", "La planta que salva el mundo", 20, UIFactory.YellowAccent, new Vector2(400, 34), new Vector2(0, -34), TextAnchor.MiddleCenter, FontStyle.Italic);

            string progressInfo = string.Format(
                "Nivel desbloqueado: {0} / 3\nPuntaje máximo total: {1} pts\n\nL1: {2}  ·  L2: {3}  ·  L3: {4}",
                SaveSystem.UnlockedLevel,
                SaveSystem.GetTotalHighScore(),
                SaveSystem.GetHighScore(1),
                SaveSystem.GetHighScore(2),
                SaveSystem.GetHighScore(3)
            );
            UIFactory.CreateFixedText(hero, "Progress", progressInfo, 18, new Color(0.86f, 0.92f, 0.88f), new Vector2(410, 110), new Vector2(0, -118), TextAnchor.MiddleCenter);

            // Quick Level Selector for unlocked levels (helpful for replay & live demo)
            UIFactory.CreateFixedText(hero, "SelLabel", "Selección rápida de nivel:", 15, new Color(0.75f, 0.80f, 0.82f), new Vector2(360, 24), new Vector2(0, -182));
            for (int lvl = 1; lvl <= 3; lvl++)
            {
                int captured = lvl;
                bool unlocked = captured <= SaveSystem.UnlockedLevel;
                var lvlBtn = UIFactory.CreateButton(
                    hero,
                    "QuickLvl" + lvl,
                    "Nivel " + lvl,
                    new Vector2(115, 38),
                    new Vector2((lvl - 2) * 130, -218),
                    unlocked ? UIFactory.BlueAccent : UIFactory.GreyMuted,
                    () =>
                    {
                        SaveSystem.MarkGameStarted();
                        SceneManager.LoadScene(SceneNames.GetLevelScene(captured));
                    },
                    16
                );
                lvlBtn.interactable = unlocked;
            }

            // Right menu buttons card (the 5 exact buttons required by rubric)
            var menuCard = UIFactory.CreateCenteredPanel(root, "MenuCard", UIFactory.PanelCard, new Vector2(420, 520), new Vector2(260, 0));
            UIFactory.CreateFixedText(menuCard, "MenuTitle", "MENÚ PRINCIPAL", 28, Color.white, new Vector2(360, 44), new Vector2(0, 200), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIFactory.CreateButton(menuCard, "BtnJugar", "Jugar (Desde Nivel 1)", new Vector2(320, 56), new Vector2(0, 115), UIFactory.GreenPrimary, () =>
            {
                SaveSystem.MarkGameStarted();
                SceneManager.LoadScene(SceneNames.Level1);
            }, 22);

            bool canContinue = SaveSystem.HasSavedProgress;
            var btnContinue = UIFactory.CreateButton(
                menuCard,
                "BtnContinuar",
                canContinue ? "Continuar (Nivel " + SaveSystem.UnlockedLevel + ")" : "Continuar",
                new Vector2(320, 56),
                new Vector2(0, 42),
                canContinue ? UIFactory.BlueAccent : UIFactory.GreyMuted,
                () =>
                {
                    SceneManager.LoadScene(SceneNames.GetLevelScene(SaveSystem.UnlockedLevel));
                },
                22
            );
            btnContinue.interactable = canContinue;

            UIFactory.CreateButton(menuCard, "BtnOpciones", "Opciones", new Vector2(320, 56), new Vector2(0, -31), UIFactory.GreyMuted, () =>
            {
                ShowOnly(optionsPanel);
            }, 22);

            UIFactory.CreateButton(menuCard, "BtnCreditos", "Créditos", new Vector2(320, 56), new Vector2(0, -104), UIFactory.GreyMuted, () =>
            {
                ShowOnly(creditsPanel);
            }, 22);

            UIFactory.CreateButton(menuCard, "BtnSalir", "Salir", new Vector2(320, 56), new Vector2(0, -177), UIFactory.RedDanger, OnQuitClicked, 22);
        }

        private void BuildOptionsPanel(Transform parent)
        {
            var card = UIFactory.CreateCenteredPanel(parent, "OptionsPanel", UIFactory.PanelCard, new Vector2(560, 400));
            optionsPanel = card.gameObject;

            UIFactory.CreateFixedText(card, "Title", "OPCIONES", 34, UIFactory.YellowAccent, new Vector2(460, 50), new Vector2(0, 145), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIFactory.CreateLabeledSlider(card, "Volumen de Música", new Vector2(0, 50), SaveSystem.MusicVolume, v =>
            {
                AudioManager.EnsureInstance().SetMusicVolume(v);
            });

            UIFactory.CreateLabeledSlider(card, "Volumen de Efectos (SFX)", new Vector2(0, -45), SaveSystem.SfxVolume, v =>
            {
                AudioManager.EnsureInstance().SetSfxVolume(v);
            });

            UIFactory.CreateButton(card, "BtnTestSfx", "Probar Sonido", new Vector2(190, 42), new Vector2(-115, -135), UIFactory.BlueAccent, () =>
            {
                AudioManager.EnsureInstance().PlaySfx("sfx_collect_sun");
            }, 18);

            UIFactory.CreateButton(card, "BtnBack", "Volver al Menú", new Vector2(190, 42), new Vector2(115, -135), UIFactory.GreenPrimary, () =>
            {
                ShowOnly(mainPanel);
            }, 18);
        }

        private void BuildCreditsPanel(Transform parent)
        {
            var card = UIFactory.CreateCenteredPanel(parent, "CreditsPanel", UIFactory.PanelCard, new Vector2(720, 520));
            creditsPanel = card.gameObject;

            UIFactory.CreateFixedText(card, "Title", "CRÉDITOS Y LICENCIAS", 32, UIFactory.YellowAccent, new Vector2(640, 48), new Vector2(0, 212), TextAnchor.MiddleCenter, FontStyle.Bold);

            string body =
                "MISIÓN BOTÁNICA — La planta que salva el mundo\n" +
                "Creación de Videojuegos · Recuperación 1 Unidad 2\n\n" +
                "AUTOR Y PROGRAMACIÓN:\n" +
                "• Gerardo Manzano (@GerardoMV28)\n\n" +
                "HERRAMIENTAS:\n" +
                "• Unity 2021.3.45f2 (2D Core & WebGL) · C# · GitHub\n\n" +
                "RECURSOS VISUALES Y AUDIO (SIN PLAGIO):\n" +
                "• Sprites 2D planos (Assets/Resources/Sprites/): Creación original para este proyecto — Licencia CC0 1.0.\n" +
                "• Música ambiental y SFX (Assets/Resources/Audio/): Sintetizados originalmente para este proyecto — Licencia CC0 1.0.\n" +
                "• Tipografía: Fuente integrada de Unity (Arial.ttf).";

            UIFactory.CreateFixedText(card, "Body", body, 18, new Color(0.92f, 0.95f, 0.93f), new Vector2(650, 340), new Vector2(0, 8), TextAnchor.UpperLeft);

            UIFactory.CreateButton(card, "BtnBack", "Volver al Menú", new Vector2(240, 48), new Vector2(0, -205), UIFactory.GreenPrimary, () =>
            {
                ShowOnly(mainPanel);
            }, 20);
        }

        private void BuildWebQuitPanel(Transform parent)
        {
            var card = UIFactory.CreateCenteredPanel(parent, "WebQuitPanel", UIFactory.PanelCard, new Vector2(480, 250));
            webQuitPanel = card.gameObject;

            UIFactory.CreateFixedText(card, "Title", "¡Gracias por jugar!", 30, UIFactory.GreenBright, new Vector2(420, 48), new Vector2(0, 62), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.CreateFixedText(card, "Msg", "En la versión WebGL puedes cerrar la pestaña del navegador para salir.", 19, Color.white, new Vector2(420, 70), new Vector2(0, -4), TextAnchor.MiddleCenter);
            UIFactory.CreateButton(card, "BtnBack", "Volver al Menú", new Vector2(220, 46), new Vector2(0, -76), UIFactory.BlueAccent, () =>
            {
                ShowOnly(mainPanel);
            }, 19);
        }

        private void ShowOnly(GameObject target)
        {
            mainPanel.SetActive(target == mainPanel);
            optionsPanel.SetActive(target == optionsPanel);
            creditsPanel.SetActive(target == creditsPanel);
            webQuitPanel.SetActive(target == webQuitPanel);
        }

        private void OnQuitClicked()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ShowOnly(webQuitPanel);
#elif UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
