using UnityEngine;


[DisallowMultipleComponent]
public sealed class CameraMountAnimator : MonoBehaviour
{
    public enum CameraVisualState
    {
        Active,
        Disabled,
        Alert
    }

    [Header("Identity")]
    [SerializeField] private string cameraId = "CAM-01";
    [SerializeField] private string zoneName = "Lobby";
    [SerializeField] private bool isLobbyScanner;

    [Header("Rig references")]
    [SerializeField] private Transform gimbalYawPivot;
    [SerializeField] private Transform lensPivot;
    [SerializeField] private Renderer statusLedRenderer;

    [Header("Sweep animation")]
    [SerializeField, Range(5f, 90f)] private float sweepHalfAngle = 38f;
    [SerializeField, Min(0.05f)] private float sweepSpeed = 0.45f;
    [SerializeField] private float phaseOffset;
    [SerializeField] private CameraVisualState visualState = CameraVisualState.Active;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Quaternion baseLocalRotation;
    private MaterialPropertyBlock propertyBlock;
    private float sweepTime;

    public string CameraId => cameraId;
    public string ZoneName => zoneName;
    public bool IsLobbyScanner => isLobbyScanner;
    public Transform LensPivot => lensPivot != null ? lensPivot : gimbalYawPivot;
    public CameraVisualState VisualState => visualState;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
        if (gimbalYawPivot != null)
        {
            baseLocalRotation = gimbalYawPivot.localRotation;
        }

        sweepTime = phaseOffset;
        ApplyLedState();
    }

    public void Configure(
        string id,
        string zone,
        bool lobbyScanner,
        Transform yawPivot,
        Transform lens,
        Renderer led,
        float halfAngle,
        float speed,
        float phase)
    {
        cameraId = id;
        zoneName = zone;
        isLobbyScanner = lobbyScanner;
        gimbalYawPivot = yawPivot;
        lensPivot = lens;
        statusLedRenderer = led;
        sweepHalfAngle = halfAngle;
        sweepSpeed = speed;
        phaseOffset = phase;
    }

    public void SetVisualState(CameraVisualState state)
    {
        visualState = state;
        ApplyLedState();
    }

    private void Update()
    {
        if (visualState == CameraVisualState.Disabled || gimbalYawPivot == null)
        {
            return;
        }

        sweepTime += Time.deltaTime * sweepSpeed;
        float yawOffset = Mathf.Sin(sweepTime) * sweepHalfAngle;
        gimbalYawPivot.localRotation = baseLocalRotation * Quaternion.Euler(0f, yawOffset, 0f);
    }

    private void ApplyLedState()
    {
        if (statusLedRenderer == null)
        {
            return;
        }

        Color ledColor = visualState switch
        {
            CameraVisualState.Active => isLobbyScanner ? new Color(0.15f, 0.78f, 1f) : new Color(0.25f, 1f, 0.45f),
            CameraVisualState.Alert => new Color(1f, 0.12f, 0.12f),
            _ => new Color(0.2f, 0.2f, 0.22f)
        };

        float emission = visualState == CameraVisualState.Disabled ? 0.2f : 3.2f;
        propertyBlock ??= new MaterialPropertyBlock();
        statusLedRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(EmissionColorId, ledColor * emission);
        statusLedRenderer.SetPropertyBlock(propertyBlock);
    }

    private void OnDrawGizmosSelected()
    {
        Transform pivot = LensPivot;
        if (pivot == null)
        {
            return;
        }

        float range = isLobbyScanner ? 12f : 10f;
        float coneAngle = isLobbyScanner ? 52f : 36f;
        Gizmos.color = isLobbyScanner ? new Color(0.2f, 0.78f, 1f, 0.7f) : new Color(1f, 0.78f, 0.18f, 0.7f);

        Vector3 origin = pivot.position;
        Vector3 forward = pivot.forward;
        Vector3 left = Quaternion.AngleAxis(-coneAngle * 0.5f, pivot.up) * forward;
        Vector3 right = Quaternion.AngleAxis(coneAngle * 0.5f, pivot.up) * forward;

        Gizmos.DrawLine(origin, origin + forward * range);
        Gizmos.DrawLine(origin, origin + left * range);
        Gizmos.DrawLine(origin, origin + right * range);
        Gizmos.DrawLine(origin + left * range, origin + right * range);
    }
}
