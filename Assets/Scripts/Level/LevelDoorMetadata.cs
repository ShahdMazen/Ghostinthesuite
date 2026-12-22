using UnityEngine;

[DisallowMultipleComponent]
public sealed class LevelDoorMetadata : MonoBehaviour
{
    public enum DoorLockType
    {
        Unlocked,
        KeycardLocked,
        LockdownLocked,
        EmergencyLocked
    }

    [SerializeField] private string doorId = "DOOR-01";
    [SerializeField] private string zoneName = "Lobby";
    [SerializeField] private DoorLockType initialLockType = DoorLockType.Unlocked;
    [SerializeField] private Renderer[] statusLedRenderers;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propertyBlock;
    private DoorLockType currentLockType;

    public string DoorId => doorId;
    public string ZoneName => zoneName;
    public DoorLockType CurrentLockType => currentLockType;

    private void Awake()
    {
        currentLockType = initialLockType;
        ApplyLedColor();
    }

    public void Configure(string id, string zone, DoorLockType lockType, Renderer[] leds)
    {
        doorId = id;
        zoneName = zone;
        initialLockType = lockType;
        currentLockType = lockType;
        statusLedRenderers = leds;
        ApplyLedColor();
    }

    public void SetLockType(DoorLockType lockType)
    {
        currentLockType = lockType;
        ApplyLedColor();
    }

    private void ApplyLedColor()
    {
        if (statusLedRenderers == null || statusLedRenderers.Length == 0)
        {
            return;
        }

        Color ledColor = currentLockType switch
        {
            DoorLockType.Unlocked => new Color(0.18f, 0.95f, 0.45f),
            DoorLockType.KeycardLocked => new Color(0.2f, 0.65f, 1f),
            DoorLockType.LockdownLocked => new Color(1f, 0.16f, 0.14f),
            DoorLockType.EmergencyLocked => new Color(1f, 0.68f, 0.12f),
            _ => Color.white
        };

        propertyBlock ??= new MaterialPropertyBlock();
        for (int i = 0; i < statusLedRenderers.Length; i++)
        {
            Renderer indicator = statusLedRenderers[i];
            if (indicator == null)
            {
                continue;
            }

            indicator.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(EmissionColorId, ledColor * 3.0f);
            indicator.SetPropertyBlock(propertyBlock);
        }
    }
}
