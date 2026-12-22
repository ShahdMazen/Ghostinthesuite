using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

[DisallowMultipleComponent]
public sealed class GameOverPrototypeUI : MonoBehaviour
{
    [SerializeField] private string title = "GAME OVER";

    private bool isVisible;
    private string reason = "The mission has ended.";
    private Texture2D overlayTexture;
    private Texture2D panelTexture;
    private Texture2D accentTexture;
    private Texture2D buttonTexture;
    private Texture2D buttonHoverTexture;
    private GUIStyle titleStyle;
    private GUIStyle reasonStyle;
    private GUIStyle detailStyle;
    private GUIStyle buttonStyle;

    public bool IsVisible => isVisible;

    public void ShowGameOver(string lossReason)
    {
        if (isVisible)
        {
            return;
        }

        reason = string.IsNullOrWhiteSpace(lossReason) ? "The mission has ended." : lossReason;
        isVisible = true;
        Time.timeScale = 0f;
    }

    private void OnGUI()
    {
        if (!isVisible)
        {
            return;
        }

        EnsureStyles();
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), overlayTexture);

        float panelWidth = Mathf.Min(560f, Screen.width - 32f);
        float panelHeight = 300f;
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);
        GUI.Box(panel, GUIContent.none, GUIStyle.none);
        GUI.DrawTexture(panel, panelTexture);
        GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 8f), accentTexture);

        GUI.Label(new Rect(panel.x + 24f, panel.y + 42f, panel.width - 48f, 58f), title, titleStyle);
        GUI.Label(new Rect(panel.x + 30f, panel.y + 122f, panel.width - 60f, 34f), reason, reasonStyle);
        GUI.Label(
            new Rect(panel.x + 30f, panel.y + 160f, panel.width - 60f, 30f),
            "Your infiltration attempt is over.",
            detailStyle);

        Rect button = new Rect(panel.x + panel.width * 0.25f, panel.y + 218f, panel.width * 0.5f, 52f);
        if (GUI.Button(button, "TRY AGAIN", buttonStyle))
        {
            RestartCurrentScene();
        }
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
        {
            return;
        }

        overlayTexture = CreateTexture(new Color(0.025f, 0.03f, 0.04f, 0.86f));
        panelTexture = CreateTexture(new Color(0.09f, 0.1f, 0.12f, 0.98f));
        accentTexture = CreateTexture(new Color(0.72f, 0.13f, 0.16f, 1f));
        buttonTexture = CreateTexture(new Color(0.65f, 0.11f, 0.14f, 1f));
        buttonHoverTexture = CreateTexture(new Color(0.84f, 0.16f, 0.19f, 1f));

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.height / 20, 26, 42),
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        reasonStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        reasonStyle.normal.textColor = new Color(1f, 0.82f, 0.82f, 1f);

        detailStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15
        };
        detailStyle.normal.textColor = new Color(0.78f, 0.8f, 0.83f, 1f);

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 17,
            fontStyle = FontStyle.Bold
        };
        buttonStyle.normal.background = buttonTexture;
        buttonStyle.hover.background = buttonHoverTexture;
        buttonStyle.active.background = buttonHoverTexture;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.active.textColor = Color.white;
    }

    private static Texture2D CreateTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    private void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(currentScene.path))
        {
            EditorSceneManager.LoadSceneInPlayMode(
                currentScene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        if (currentScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(currentScene.buildIndex);
        }
        else
        {
            Debug.LogWarning("Add this scene to Build Settings to use Try Again in a standalone build.", this);
        }
    }

    private void OnDisable()
    {
        if (isVisible)
        {
            Time.timeScale = 1f;
        }
    }

    private void OnDestroy()
    {
        DestroyTexture(overlayTexture);
        DestroyTexture(panelTexture);
        DestroyTexture(accentTexture);
        DestroyTexture(buttonTexture);
        DestroyTexture(buttonHoverTexture);
    }

    private static void DestroyTexture(Texture2D texture)
    {
        if (texture != null)
        {
            Destroy(texture);
        }
    }
}
