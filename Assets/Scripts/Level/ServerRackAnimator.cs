using UnityEngine;

[DisallowMultipleComponent]
public sealed class ServerRackAnimator : MonoBehaviour
{
    [SerializeField] private Renderer[] ledRenderers;
    [SerializeField] private Color activeColor = new Color(0.18f, 0.92f, 0.78f, 1f);
    [SerializeField] private Color busyColor = new Color(1f, 0.72f, 0.2f, 1f);
    [SerializeField, Min(0.5f)] private float blinkSpeed = 3.2f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propertyBlock;
    private float[] seeds;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
        int count = ledRenderers != null ? ledRenderers.Length : 0;
        seeds = new float[count];
        for (int i = 0; i < count; i++)
        {
            seeds[i] = Random.Range(0f, 100f);
        }
    }

    public void Configure(Renderer[] renderers)
    {
        ledRenderers = renderers;
    }

    private void Update()
    {
        if (ledRenderers == null || seeds == null)
        {
            return;
        }

        for (int i = 0; i < ledRenderers.Length; i++)
        {
            Renderer led = ledRenderers[i];
            if (led == null)
            {
                continue;
            }

            float sample = Mathf.PerlinNoise(seeds[i], Time.time * blinkSpeed);
            Color baseCol = sample > 0.76f ? busyColor : activeColor;
            float emission = sample < 0.22f ? 0.35f : Mathf.Lerp(1.2f, 3.2f, sample);

            led.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(EmissionColorId, baseCol * emission);
            led.SetPropertyBlock(propertyBlock);
        }
    }
}
