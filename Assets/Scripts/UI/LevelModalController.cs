using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;

namespace MisionBotanica.UI
{
    /// <summary>
    /// Shared modal UI controller for every level:
    /// Implements Paused (Reanudar, Reiniciar, Opciones, Salir al menú),
    /// Level Complete (puntaje, tiempo, siguiente nivel),
    /// Game Over (reintentar, volver al menú), and Options (volumen música y efectos).
    /// </summary>
    public class LevelModalController : MonoBehaviour
    {
        private GameObject backdrop;
        private GameObject pausePanel;
        private GameObject optionsPanel;
        private GameObject winPanel;
        private GameObject gameOverPanel;

        private Text winTitleText;
        private Text winStatsText;
        private Text winStoryText;
        private Button nextLevelButton;

        private Text gameOverReasonText;
        private Text gameOverScoreText;

        private Action onResumeCallback;
        private Action onRestartCallback;
        private int currentLevelIndex;

        public void Initialize(Canvas canvas, int levelIndex, Action onResume, Action onRestart)
        {
            currentLevelIndex = levelIndex;
            onResumeCallback = onResume;
            onRestartCallback = onRestart;

            var bdRt = UIFactory.CreatePanel(
                canvas.transform,
                "ModalBackdrop",
                new Color(0.05f, 0.08f, 0.10f, 0.78f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                rounded: false
            );
            backdrop = bdRt.gameObject;

            BuildPausePanel(bdRt);
            BuildOptionsPanel(bdRt);
            BuildWinPanel(bdRt);
            BuildGameOverPanel(bdRt);

            HideAll();
        }

        private void BuildPausePanel(Transform parent)
        {
            var card = UIFactory.CreateCenteredPanel(parent, "PausePanel", UIFactory.PanelCard, new Vector2(460, 440));
            pausePanel = card.gameObject;

            UIFactory.CreateFixedText(card, "Title", "JUEGO EN PAUSA", 32, UIFactory.YellowAccent, new Vector2(400, 50), new Vector2(0, 165), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.CreateFixedText(card, "Sub", "Nivel " + currentLevelIndex + " — Misión Botánica", 18, new Color(0.8f, 0.88f, 0.82f), new Vector2(400, 30), new Vector2(0, 125));

            UIFactory.CreateButton(card, "BtnResume", "Reanudar", new Vector2(300, 52), new Vector2(0, 55), UIFactory.GreenPrimary, () =>
            {
                HideAll();
                onResumeCallback?.Invoke();
            });

            UIFactory.CreateButton(card, "BtnRestart", "Reiniciar Nivel", new Vector2(300, 52), new Vector2(0, -10), UIFactory.BlueAccent, () =>
            {
                Time.timeScale = 1f;
                HideAll();
                if (onRestartCallback != null) onRestartCallback.Invoke();
                else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });

            UIFactory.CreateButton(card, "BtnOptions", "Opciones de Audio", new Vector2(300, 52), new Vector2(0, -75), UIFactory.GreyMuted, () =>
            {
                pausePanel.SetActive(false);
                optionsPanel.SetActive(true);
            });

            UIFactory.CreateButton(card, "BtnMenu", "Salir al Menú", new Vector2(300, 52), new Vector2(0, -140), UIFactory.RedDanger, () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneNames.MainMenu);
            });
        }

        private void BuildOptionsPanel(Transform parent)
        {
            var card = UIFactory.CreateCenteredPanel(parent, "OptionsPanel", UIFactory.PanelCard, new Vector2(520, 360));
            optionsPanel = card.gameObject;

            UIFactory.CreateFixedText(card, "Title", "OPCIONES DE AUDIO", 30, UIFactory.YellowAccent, new Vector2(460, 48), new Vector2(0, 130), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIFactory.CreateLabeledSlider(card, "Volumen de Música", new Vector2(0, 42), SaveSystem.MusicVolume, v =>
            {
                AudioManager.EnsureInstance().SetMusicVolume(v);
            });

            UIFactory.CreateLabeledSlider(card, "Volumen de Efectos (SFX)", new Vector2(0, -48), SaveSystem.SfxVolume, v =>
            {
                AudioManager.EnsureInstance().SetSfxVolume(v);
            });

            UIFactory.CreateButton(card, "BtnBack", "Volver", new Vector2(220, 48), new Vector2(0, -130), UIFactory.GreenPrimary, () =>
            {
                optionsPanel.SetActive(false);
                pausePanel.SetActive(true);
            });
        }

        private void BuildWinPanel(Transform parent)
        {
            var card = UIFactory.CreateCenteredPanel(parent, "WinPanel", UIFactory.PanelCard, new Vector2(560, 440));
            winPanel = card.gameObject;

            winTitleText = UIFactory.CreateFixedText(card, "Title", "¡NIVEL COMPLETADO!", 34, UIFactory.GreenBright, new Vector2(500, 52), new Vector2(0, 165), TextAnchor.MiddleCenter, FontStyle.Bold);
            winStoryText = UIFactory.CreateFixedText(card, "Story", "", 19, Color.white, new Vector2(490, 80), new Vector2(0, 92), TextAnchor.MiddleCenter);
            winStatsText = UIFactory.CreateFixedText(card, "Stats", "", 22, UIFactory.YellowAccent, new Vector2(480, 95), new Vector2(0, -5), TextAnchor.MiddleCenter, FontStyle.Bold);

            string nextLabel = currentLevelIndex < 3 ? "Siguiente Nivel →" : "¡Volver al Menú!";
            nextLevelButton = UIFactory.CreateButton(card, "BtnNext", nextLabel, new Vector2(320, 54), new Vector2(0, -100), UIFactory.GreenPrimary, () =>
            {
                Time.timeScale = 1f;
                string target = currentLevelIndex < 3
                    ? SceneNames.GetLevelScene(currentLevelIndex + 1)
                    : SceneNames.MainMenu;
                SceneManager.LoadScene(target);
            });

            UIFactory.CreateButton(card, "BtnReplay", "Jugar de Nuevo", new Vector2(190, 44), new Vector2(-105, -168), UIFactory.BlueAccent, () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }, 18);

            UIFactory.CreateButton(card, "BtnMenu", "Menú Principal", new Vector2(190, 44), new Vector2(105, -168), UIFactory.GreyMuted, () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneNames.MainMenu);
            }, 18);
        }

        private void BuildGameOverPanel(Transform parent)
        {
            var card = UIFactory.CreateCenteredPanel(parent, "GameOverPanel", UIFactory.PanelCard, new Vector2(520, 380));
            gameOverPanel = card.gameObject;

            UIFactory.CreateFixedText(card, "Title", "GAME OVER", 36, UIFactory.RedDanger, new Vector2(460, 52), new Vector2(0, 130), TextAnchor.MiddleCenter, FontStyle.Bold);
            gameOverReasonText = UIFactory.CreateFixedText(card, "Reason", "La planta se quedó sin energía.", 20, Color.white, new Vector2(460, 75), new Vector2(0, 55), TextAnchor.MiddleCenter);
            gameOverScoreText = UIFactory.CreateFixedText(card, "Score", "Puntaje: 0", 22, UIFactory.YellowAccent, new Vector2(420, 40), new Vector2(0, -12), TextAnchor.MiddleCenter, FontStyle.Bold);

            UIFactory.CreateButton(card, "BtnRetry", "Reintentar", new Vector2(280, 52), new Vector2(0, -78), UIFactory.GreenPrimary, () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });

            UIFactory.CreateButton(card, "BtnMenu", "Volver al Menú", new Vector2(280, 48), new Vector2(0, -142), UIFactory.GreyMuted, () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneNames.MainMenu);
            }, 20);
        }

        public void HideAll()
        {
            if (backdrop != null) backdrop.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }

        public void ShowPause()
        {
            HideAll();
            backdrop.SetActive(true);
            pausePanel.SetActive(true);
        }

        public void ShowLevelComplete(int score, float elapsedSeconds, string storyMessage)
        {
            SaveSystem.RecordLevelCompletion(currentLevelIndex, score);
            int best = SaveSystem.GetHighScore(currentLevelIndex);

            HideAll();
            backdrop.SetActive(true);
            winPanel.SetActive(true);

            winTitleText.text = currentLevelIndex < 3
                ? "¡NIVEL " + currentLevelIndex + " COMPLETADO!"
                : "¡EL PLANETA HA FLORECIDO!";
            winStoryText.text = storyMessage;
            winStatsText.text = string.Format(
                "Puntaje: {0}   |   Mejor: {1}\nTiempo: {2}",
                score,
                best,
                UIFactory.FormatTime(elapsedSeconds)
            );
            AudioManager.EnsureInstance().PlaySfx("sfx_win");
        }

        public void ShowGameOver(int score, string reason)
        {
            HideAll();
            backdrop.SetActive(true);
            gameOverPanel.SetActive(true);
            gameOverReasonText.text = reason;
            gameOverScoreText.text = "Puntaje alcanzado: " + score;
            AudioManager.EnsureInstance().PlaySfx("sfx_gameover");
        }
    }
}
