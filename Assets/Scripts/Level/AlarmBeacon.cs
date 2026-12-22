using UnityEngine;

[DisallowMultipleComponent]
public sealed class AlarmBeacon : MonoBehaviour
{
    [SerializeField] private Transform spinner;
    [SerializeField] private Light[] beaconLights;
    [SerializeField] private Renderer domeRenderer;
    [SerializeField, Min(30f)] private float spinSpeed = 240f;
    [SerializeField, Min(0f)] private float activeLightIntensity = 6f;
    [SerializeField] private Color alarmColor = new Color(1f, 0.1f, 0.08f, 1f);
    [SerializeField] private Color idleColor = new Color(0.28f, 0.06f, 0.06f, 1f);

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propertyBlock;
    private bool isActive;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
        SetAlarmActive(false);
    }

    public void Configure(Transform spinnerTransform, Light[] lights, Renderer dome)
    {
        spinner = spinnerTransform;
        beaconLights = lights;
        domeRenderer = dome;
    }

    public void SetAlarmActive(bool active)
    {
        isActive = active;
        if (beaconLights != null)
        {
            for (int i = 0; i < beaconLights.Length; i++)
            {
                if (beaconLights[i] != null)
                {
                    beaconLights[i].enabled = active;
                    beaconLights[i].intensity = active ? activeLightIntensity : 0f;
                    beaconLights[i].color = alarmColor;
                }
            }
        }

        if (domeRenderer != null)
        {
            propertyBlock ??= new MaterialPropertyBlock();
            domeRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(EmissionColorId, active ? alarmColor * 4f : idleColor * 0.4f);
            domeRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    private void Update()
    {
        if (!isActive || spinner == null)
        {
            return;
        }

        spinner.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
    }
}
