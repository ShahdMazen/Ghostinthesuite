using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ghost
{
    public class SceneTransitioner : MonoBehaviour
    {
        public static SceneTransitioner Instance { get; private set; }

        CanvasGroup curtainGroup;
        TMP_Text statusLabel;
        bool transitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (Instance != null) return;
            var transitionObject = new GameObject("SceneTransitioner");
            transitionObject.AddComponent<SceneTransitioner>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildOverlay();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildOverlay()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var panel = new GameObject("Curtain");
            panel.transform.SetParent(transform, false);
            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var curtainImage = panel.AddComponent<Image>();
            curtainImage.color = UITheme.BgVoid;
            curtainImage.raycastTarget = false;

            curtainGroup = panel.AddComponent<CanvasGroup>();
            curtainGroup.alpha = 0f;
            curtainGroup.interactable = false;
            curtainGroup.blocksRaycasts = false;
            panel.SetActive(false);

            var textGo = new GameObject("StatusText");
            textGo.transform.SetParent(panel.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(820f, 64f);

            statusLabel = textGo.AddComponent<TextMeshProUGUI>();
            statusLabel.alignment = TextAlignmentOptions.Center;
            statusLabel.fontSize = 24f;
            statusLabel.characterSpacing = 5f;
            statusLabel.color = UITheme.AccentCyan;
            statusLabel.raycastTarget = false;
            statusLabel.text = "";
        }

        public void LoadScene(string sceneName, string statusMessage = "LOADING...")
        {
            if (transitioning) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[Ghost] Scene '{sceneName}' is not in EditorBuildSettings.");
                return;
            }
            StartCoroutine(LoadRoutine(sceneName, statusMessage));
        }

        IEnumerator LoadRoutine(string sceneName, string statusMessage)
        {
            transitioning = true;
            curtainGroup.gameObject.SetActive(true);
            curtainGroup.blocksRaycasts = true;
            if (statusLabel != null) statusLabel.text = statusMessage;

            float fadeOut = 0.22f;
            float t = 0f;
            while (t < fadeOut)
            {
                t += Time.unscaledDeltaTime;
                curtainGroup.alpha = Mathf.Clamp01(t / fadeOut);
                yield return null;
            }
            curtainGroup.alpha = 1f;

            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op != null)
            {
                while (!op.isDone) yield return null;
            }

            yield return null;

            float fadeIn = 0.24f;
            t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                curtainGroup.alpha = 1f - Mathf.Clamp01(t / fadeIn);
                yield return null;
            }

            curtainGroup.alpha = 0f;
            curtainGroup.blocksRaycasts = false;
            curtainGroup.gameObject.SetActive(false);
            transitioning = false;
        }
    }
}
