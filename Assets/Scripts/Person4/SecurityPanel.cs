using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class SecurityPanel : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float holdDuration = 4f;
    [SerializeField] private float cameraOffDuration = 40f;
    [SerializeField] private float cooldownDuration = 90f;

    [Header("Feedback")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private UnityEvent<bool> camerasEnabledChanged =
        new UnityEvent<bool>();

    [SerializeField] private Light indicatorLight;
    [SerializeField] private Color readyColor = Color.green;
    [SerializeField] private Color camerasOffColor = Color.red;
    [SerializeField] private Color cooldownColor = new Color(1f, 0.5f, 0f);

    private float holdTimer;
    private float effectTimer;
    private float cooldownTimer;
    private bool isHolding;
    private bool camerasAreOff;

    public void BeginUse()
    {
        if (camerasAreOff || cooldownTimer > 0f || isHolding)
            return;

        isHolding = true;
        holdTimer = 0f;
        Debug.Log("Using security panel...");
    }

    public void CancelUse()
    {
        if (!isHolding)
            return;

        isHolding = false;
        holdTimer = 0f;
        Debug.Log("Panel use cancelled.");
    }

    private void Update()
    {
        if (isHolding)
        {
            holdTimer += Time.deltaTime;

            if (holdTimer >= holdDuration)
                DisableCameras();
        }

        if (camerasAreOff)
        {
            effectTimer -= Time.deltaTime;

            if (effectTimer <= 0f)
                RestoreCameras();
        }
        else if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        UpdateStatus();
    }

    private void DisableCameras()
    {
        isHolding = false;
        camerasAreOff = true;
        effectTimer = cameraOffDuration;

        camerasEnabledChanged.Invoke(false);
        Debug.Log($"Cameras disabled for {cameraOffDuration:0} seconds.");
        UpdateStatus();
    }

    private void RestoreCameras()
    {
        camerasAreOff = false;
        effectTimer = 0f;
        cooldownTimer = cooldownDuration;

        camerasEnabledChanged.Invoke(true);
        Debug.Log($"Cameras restored. Panel cooldown: {cooldownDuration:0} seconds.");
        UpdateStatus();
    }

    private void UpdateStatus()
{
    if (statusText != null)
    {
        if (camerasAreOff)
            statusText.text = $"Cameras disabled: {Mathf.CeilToInt(effectTimer)}s";
        else if (cooldownTimer > 0f)
            statusText.text = $"Panel cooldown: {Mathf.CeilToInt(cooldownTimer)}s";
        else if (isHolding)
            statusText.text =
                $"Using panel: {Mathf.Clamp01(holdTimer / holdDuration) * 100f:0}%";
        else
            statusText.text = "Security panel ready";
    }

    if (indicatorLight == null)
        return;

    if (camerasAreOff)
    {
        indicatorLight.color = camerasOffColor;
        indicatorLight.intensity = 1f + Mathf.PingPong(Time.time * 2f, 1f);
    }
    else if (cooldownTimer > 0f)
    {
        indicatorLight.color = cooldownColor;
        indicatorLight.intensity = 1f;
    }
    else
    {
        indicatorLight.color = readyColor;
        indicatorLight.intensity = 0.6f;
    }
}

    private void OnDisable()
    {
        if (camerasAreOff)
            camerasEnabledChanged.Invoke(true);
    }

    [ContextMenu("Test: Begin 4 Second Hold")]
    private void TestBeginUse()
    {
        BeginUse();
    }
}