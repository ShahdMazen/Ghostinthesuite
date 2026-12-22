using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExitSignAnimator : MonoBehaviour
{
    [SerializeField] private Renderer signPanelRenderer;
    [SerializeField] private Light haloLight;
    [SerializeField] private Color glowColor = new Color(0.18f, 1f, 0.48f, 1f);
    [SerializeField, Min(0f)] private float minEmission = 1.6f;
    [SerializeField, Min(0f)] private float maxEmission = 4.2f;
    [SerializeField, Min(0.1f)] private float pulseSpeed = 1.8f;
    [SerializeField, Min(0f)] private float minLightIntensity = 1.2f;
    [SerializeField, Min(0f)] private float maxLightIntensity = 3.0f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propertyBlock;
    private float phaseOffset;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    public void Configure(Renderer panel, Light glow)
    {
        signPanelRenderer = panel;
        haloLight = glow;
    }

    private void Update()
    {
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed + phaseOffset);
        float microJitter = 0.94f + 0.06f * Mathf.PerlinNoise(12.3f, Time.time * 14f);
        float glow = wave * microJitter;

        if (haloLight != null)
        {
            haloLight.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, glow);
            haloLight.color = glowColor;
        }

        if (signPanelRenderer != null)
        {
            float emission = Mathf.Lerp(minEmission, maxEmission, glow);
            signPanelRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(EmissionColorId, glowColor * emission);
            signPanelRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
