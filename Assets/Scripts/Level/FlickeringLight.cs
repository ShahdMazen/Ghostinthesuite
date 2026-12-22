using UnityEngine;

[DisallowMultipleComponent]
public sealed class FlickeringLight : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Light targetLight;
    [SerializeField] private Renderer emissiveFixture;

    [Header("Flicker profile")]
    [SerializeField, Min(0f)] private float baseIntensity = 2.2f;
    [SerializeField, Range(0f, 1f)] private float minMultiplier = 0.25f;
    [SerializeField, Range(0.5f, 30f)] private float flickerSpeed = 6.5f;
    [SerializeField, Range(0f, 1f)] private float dropoutChance = 0.08f;
    [SerializeField, Min(0.02f)] private float dropoutDuration = 0.14f;
    [SerializeField] private Color baseEmissionColor = new Color(0.85f, 0.92f, 1f, 1f);
    [SerializeField, Min(0f)] private float baseEmissionIntensity = 2.4f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propertyBlock;
    private float noiseSeed;
    private float dropoutTimer;
    private bool alarmSuppressed;

    private void Awake()
    {
        if (targetLight == null)
        {
            targetLight = GetComponent<Light>();
        }

        if (targetLight != null && baseIntensity <= 0f)
        {
            baseIntensity = targetLight.intensity;
        }

        noiseSeed = Random.Range(0f, 1000f);
        propertyBlock = new MaterialPropertyBlock();
    }

    public void SetAlarmSuppressed(bool suppressed)
    {
        alarmSuppressed = suppressed;
    }

    public void Configure(Light lightSource, Renderer fixture, float intensity, Color emissionColor, float speed)
    {
        targetLight = lightSource;
        emissiveFixture = fixture;
        baseIntensity = intensity;
        baseEmissionColor = emissionColor;
        flickerSpeed = speed;
    }

    private void Update()
    {
        if (alarmSuppressed)
        {
            return;
        }

        float multiplier;
        if (dropoutTimer > 0f)
        {
            dropoutTimer -= Time.deltaTime;
            multiplier = minMultiplier * 0.4f;
        }
        else
        {
            float noise = Mathf.PerlinNoise(noiseSeed, Time.time * flickerSpeed);
            float pulse = Mathf.Lerp(minMultiplier, 1f, noise);
            multiplier = noise < 0.28f ? pulse * 0.65f : pulse;

            if (Random.value < dropoutChance * Time.deltaTime * 4f)
            {
                dropoutTimer = dropoutDuration * Random.Range(0.5f, 1.5f);
            }
        }

        if (targetLight != null)
        {
            targetLight.intensity = baseIntensity * multiplier;
        }

        if (emissiveFixture != null)
        {
            emissiveFixture.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(EmissionColorId, baseEmissionColor * (baseEmissionIntensity * multiplier));
            emissiveFixture.SetPropertyBlock(propertyBlock);
        }
    }
}
