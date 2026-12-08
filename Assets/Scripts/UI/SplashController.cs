using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MisionBotanica.Core;

namespace MisionBotanica.UI
{
    public class SplashController : MonoBehaviour
    {
        [SerializeField] private float displayDuration = 2.8f;

        private RectTransform logoRect;
        private Image progressFill;
        private CanvasGroup fadeGroup;
        private bool loadingNext;

        private void Start()
        {
            Time.timeScale = 1f;
            SetupCamera();
            AudioManager.EnsureInstance().PlayMusic("bgm_menu");
            BuildUI();
            StartCoroutine(SplashSequence());
        }

        private void Update()
        {
            if (logoRect != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 3.2f) * 0.045f;
                logoRect.localScale = new Vector3(s, s, 1f);
            }

            if (!loadingNext && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)))
            {
                loadingNext = true;
                SceneManager.LoadScene(SceneNames.MainMenu);
            }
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
            cam.backgroundColor = new Color(0.16f, 0.20f, 0.23f, 1f);
            GameAssets.CreateAmbientLeaves(null, new Vector3(0, 6f, 0), 16f);
        }

        private void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("SplashCanvas", 10);
            var root = UIFactory.CreatePanel(canvas.transform, "Root", new Color(0.14f, 0.18f, 0.21f, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            fadeGroup = root.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;

            var logoImg = UIFactory.CreateImage(root, "Logo", "logo_mision_botanica", new Vector2(210, 210), new Vector2(0, 95));
            logoRect = logoImg.rectTransform;

            UIFactory.CreateFixedText(root, "Title", "MISIÓN BOTÁNICA", 54, UIFactory.GreenBright, new Vector2(780, 72), new Vector2(0, -52), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.CreateFixedText(root, "Subtitle", "La planta que salva el mundo", 26, UIFactory.YellowAccent, new Vector2(650, 42), new Vector2(0, -102), TextAnchor.MiddleCenter, FontStyle.Italic);

            // Loading bar
            var barBg = UIFactory.CreateCenteredPanel(root, "BarBg", new Color(0.08f, 0.11f, 0.13f, 1f), new Vector2(380, 18), new Vector2(0, -172));
            var fillRt = UIFactory.CreatePanel(barBg, "BarFill", UIFactory.GreenBright, Vector2.zero, new Vector2(0f, 1f), new Vector2(3, 3), new Vector2(-3, -3), true);
            progressFill = fillRt.GetComponent<Image>();

            UIFactory.CreateFixedText(root, "Hint", "Haz clic o presiona Espacio para continuar", 16, new Color(0.75f, 0.80f, 0.82f, 0.85f), new Vector2(520, 30), new Vector2(0, -218));
        }

        private IEnumerator SplashSequence()
        {
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                fadeGroup.alpha = Mathf.Clamp01(t / 0.5f);
                yield return null;
            }

            float elapsed = 0f;
            while (elapsed < displayDuration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / displayDuration);
                if (progressFill != null)
                {
                    progressFill.rectTransform.anchorMax = new Vector2(p, 1f);
                }
                yield return null;
            }

            if (!loadingNext)
            {
                loadingNext = true;
                SceneManager.LoadScene(SceneNames.MainMenu);
            }
        }
    }
}
