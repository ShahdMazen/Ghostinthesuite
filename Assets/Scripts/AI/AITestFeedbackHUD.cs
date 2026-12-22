using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class AITestFeedbackHUD : MonoBehaviour
{
    [SerializeField] private SecurityDetectionMeter detectionMeter;
    [SerializeField] private SecurityCamera[] linkedCameras;

    private bool camerasForcedOff;

    public void Configure(SecurityDetectionMeter meter)
    {
        detectionMeter = meter;
        CacheLinkedCameras();
    }

    private void Start()
    {
        if (detectionMeter == null)
        {
            detectionMeter = SecurityDetectionMeter.GetOrCreate();
        }

        CacheLinkedCameras();
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f8Key.wasPressedThisFrame || IsGameOverVisible())
        {
            return;
        }

        camerasForcedOff = !camerasForcedOff;
        foreach (SecurityCamera camera in linkedCameras)
        {
            if (camera != null)
            {
                camera.SetEnabled(!camerasForcedOff);
            }
        }
    }

    private void OnGUI()
    {
        if (detectionMeter == null || IsGameOverVisible())
        {
            return;
        }

        const float x = 18f;
        const float y = 72f;
        const float width = 258f;
        GUI.Box(new Rect(x, y, width, 73f), GUIContent.none);
        Color oldContentColor = GUI.contentColor;
        GUI.contentColor = Color.white;

        float value = Mathf.Clamp01(detectionMeter.Value / 100f);
        GUI.Label(new Rect(x + 12f, y + 5f, width - 24f, 22f), $"DETECTION  {Mathf.RoundToInt(value * 100f)}%");

        Rect meterRect = new Rect(x + 12f, y + 30f, width - 24f, 15f);
        Color oldColor = GUI.color;
        GUI.color = new Color(0.08f, 0.09f, 0.1f, 1f);
        GUI.DrawTexture(meterRect, Texture2D.whiteTexture);

        GUI.color = value < 0.4f
            ? new Color(0.2f, 0.75f, 0.38f, 1f)
            : value < 0.7f
                ? new Color(0.95f, 0.68f, 0.12f, 1f)
                : new Color(0.85f, 0.16f, 0.18f, 1f);
        GUI.DrawTexture(new Rect(meterRect.x, meterRect.y, meterRect.width * value, meterRect.height), Texture2D.whiteTexture);
        GUI.color = oldColor;

        GUI.Label(new Rect(x + 12f, y + 48f, width - 24f, 20f),
            $"F8: Security Cameras {(camerasForcedOff ? "OFF" : "ON")}");
        GUI.contentColor = oldContentColor;
    }

    private void CacheLinkedCameras()
    {
        SecurityCamera[] allCameras = FindObjectsByType<SecurityCamera>();
        int count = 0;
        foreach (SecurityCamera camera in allCameras)
        {
            if (camera != null && camera.IsLinkedToSecurityPanel)
            {
                count++;
            }
        }

        linkedCameras = new SecurityCamera[count];
        int index = 0;
        foreach (SecurityCamera camera in allCameras)
        {
            if (camera != null && camera.IsLinkedToSecurityPanel)
            {
                linkedCameras[index++] = camera;
            }
        }
    }

    private static bool IsGameOverVisible()
    {
        GameOverPrototypeUI gameOverUI = FindAnyObjectByType<GameOverPrototypeUI>();
        return gameOverUI != null && gameOverUI.IsVisible;
    }
}
