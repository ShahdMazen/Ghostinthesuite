using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


[DisallowMultipleComponent]
public sealed class ZoneLightingController : MonoBehaviour
{
    public static ZoneLightingController Instance { get; private set; }

    [Header("Alarm colors")]
    [SerializeField] private Color alarmLightColor = new Color(1f, 0.14f, 0.12f, 1f);
    [SerializeField] private Color alarmAmbientColor = new Color(0.22f, 0.04f, 0.04f, 1f);
    [SerializeField, Min(0.5f)] private float alarmPulseSpeed = 3.2f;
    [SerializeField, Range(0.2f, 2f)] private float alarmIntensityMultiplier = 1.25f;
    [SerializeField, Min(0.5f)] private float transitionSpeed = 3.5f;

    [Header("Preview controls")]
    [SerializeField] private bool allowDebugHotkey = true;
    [SerializeField] private bool startInAlarmState;

    [Header("Tracked scene elements")]
    [SerializeField] private List<Light> zoneLights = new List<Light>();
    [SerializeField] private List<Renderer> accentEmissives = new List<Renderer>();
    [SerializeField] private List<AlarmBeacon> alarmBeacons = new List<AlarmBeacon>();
    [SerializeField] private List<FlickeringLight> flickeringLights = new List<FlickeringLight>();

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Color[] normalLightColors;
    private float[] normalLightIntensities;
    private Color[] normalEmissiveColors;
    private Color normalAmbientColor;
    private bool isAlarmActive;
    private float alarmBlend;
    private MaterialPropertyBlock propertyBlock;

    public bool IsAlarmActive => isAlarmActive;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        propertyBlock = new MaterialPropertyBlock();
        CacheNormalState();
        ApplyAlarmTargets(startInAlarmState, instant: true);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void CacheNormalState()
    {
        normalAmbientColor = RenderSettings.ambientLight;

        normalLightColors = new Color[zoneLights.Count];
        normalLightIntensities = new float[zoneLights.Count];
        for (int i = 0; i < zoneLights.Count; i++)
        {
            Light zoneLight = zoneLights[i];
            if (zoneLight != null)
            {
                normalLightColors[i] = zoneLight.color;
                normalLightIntensities[i] = zoneLight.intensity;
            }
        }

        normalEmissiveColors = new Color[accentEmissives.Count];
        for (int i = 0; i < accentEmissives.Count; i++)
        {
            Renderer accentRenderer = accentEmissives[i];
            if (accentRenderer != null && accentRenderer.sharedMaterial != null && accentRenderer.sharedMaterial.HasProperty(EmissionColorId))
            {
                normalEmissiveColors[i] = accentRenderer.sharedMaterial.GetColor(EmissionColorId);
            }
            else
            {
                normalEmissiveColors[i] = Color.white;
            }
        }
    }

    public void RegisterElements(
        List<Light> lights,
        List<Renderer> emissives,
        List<AlarmBeacon> beacons,
        List<FlickeringLight> flickers)
    {
        zoneLights = lights ?? new List<Light>();
        accentEmissives = emissives ?? new List<Renderer>();
        alarmBeacons = beacons ?? new List<AlarmBeacon>();
        flickeringLights = flickers ?? new List<FlickeringLight>();
    }

    [ContextMenu("Trigger Alarm State")]
    public void TriggerAlarm()
    {
        SetAlarmState(true);
    }

    [ContextMenu("Clear Alarm State")]
    public void ClearAlarm()
    {
        SetAlarmState(false);
    }

    public void ToggleAlarm()
    {
        SetAlarmState(!isAlarmActive);
    }

    public void SetAlarmState(bool active)
    {
        ApplyAlarmTargets(active, instant: false);
    }

    private void ApplyAlarmTargets(bool active, bool instant)
    {
        isAlarmActive = active;
        if (instant)
        {
            alarmBlend = active ? 1f : 0f;
        }

        for (int i = 0; i < alarmBeacons.Count; i++)
        {
            if (alarmBeacons[i] != null)
            {
                alarmBeacons[i].SetAlarmActive(active);
            }
        }

        for (int i = 0; i < flickeringLights.Count; i++)
        {
            if (flickeringLights[i] != null)
            {
                flickeringLights[i].SetAlarmSuppressed(active);
            }
        }

        if (instant)
        {
            ApplyLightingBlend(1f);
        }
    }

    private void Update()
    {
        if (allowDebugHotkey && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
        {
            ToggleAlarm();
        }

        float target = isAlarmActive ? 1f : 0f;
        if (!Mathf.Approximately(alarmBlend, target))
        {
            alarmBlend = Mathf.MoveTowards(alarmBlend, target, transitionSpeed * Time.deltaTime);
        }

        if (alarmBlend <= 0f && !isAlarmActive)
        {
            return;
        }

        float pulse = isAlarmActive
            ? Mathf.Lerp(0.55f, 1.35f, 0.5f + 0.5f * Mathf.Sin(Time.time * alarmPulseSpeed))
            : 1f;
        ApplyLightingBlend(pulse);
    }

    private void ApplyLightingBlend(float pulse)
    {
        if (normalLightColors == null)
        {
            return;
        }

        RenderSettings.ambientLight = Color.Lerp(normalAmbientColor, alarmAmbientColor * Mathf.Clamp(pulse, 0.6f, 1.2f), alarmBlend);

        for (int i = 0; i < zoneLights.Count; i++)
        {
            Light zoneLight = zoneLights[i];
            if (zoneLight == null)
            {
                continue;
            }

            zoneLight.color = Color.Lerp(normalLightColors[i], alarmLightColor, alarmBlend);
            if (alarmBlend > 0.01f)
            {
                float targetIntensity = normalLightIntensities[i] * alarmIntensityMultiplier * pulse;
                zoneLight.intensity = Mathf.Lerp(normalLightIntensities[i], targetIntensity, alarmBlend);
            }
            else
            {
                zoneLight.intensity = normalLightIntensities[i];
            }
        }

        for (int i = 0; i < accentEmissives.Count; i++)
        {
            Renderer accentRenderer = accentEmissives[i];
            if (accentRenderer == null)
            {
                continue;
            }

            accentRenderer.GetPropertyBlock(propertyBlock);
            Color targetColor = Color.Lerp(normalEmissiveColors[i], alarmLightColor * (3.2f * pulse), alarmBlend);
            propertyBlock.SetColor(EmissionColorId, targetColor);
            accentRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    /// <summary>Editor-only helper to capture a red-alarm screenshot without entering Play Mode.</summary>
    public void EditorApplyAlarmPreview(bool active)
    {
        propertyBlock ??= new MaterialPropertyBlock();
        CacheNormalState();
        ApplyAlarmTargets(active, instant: true);
    }
}
