using UnityEngine;


[DisallowMultipleComponent]
public sealed class SecurityCamera : MonoBehaviour
{
    public enum CameraKind
    {
        SecurityCamera,
        LobbyScanner
    }

    [Header("Mode")]
    [SerializeField] private CameraKind kind = CameraKind.SecurityCamera;
    [SerializeField] private bool startsEnabled = true;
    [SerializeField] private Transform sweepPivot;
    [SerializeField] private PlayerState player;
    [SerializeField] private SecurityDetectionMeter detectionMeter;
    [SerializeField] private Renderer stateIndicatorRenderer;
    [SerializeField, Min(0)] private int stateIndicatorMaterialIndex;
    [SerializeField] private Material enabledIndicatorMaterial;
    [SerializeField] private Material disabledIndicatorMaterial;

    [Header("View cone")]
    [SerializeField, Min(0.1f)] private float viewRange = 12f;
    [SerializeField, Range(1f, 360f)] private float viewAngle = 60f;
    [SerializeField, Min(0.1f)] private float sweepPeriod = 6f;
    [SerializeField, Range(0f, 120f)] private float sweepHalfAngle = 45f;
    [SerializeField, Min(0f)] private float targetHeight = 1.1f;
    [SerializeField] private LayerMask lineOfSightLayers = Physics.DefaultRaycastLayers;

    private Quaternion homeRotation;
    private float panelDisabledUntil;
    private bool initialRotationCaptured;
    private bool lastVisualEnabled;
    private bool hasVisualState;

    public CameraKind Kind => kind;
    public bool IsEnabled => startsEnabled && Time.time >= panelDisabledUntil;
    public bool IsLinkedToSecurityPanel => kind == CameraKind.SecurityCamera;
    public float ViewRange => viewRange;
    public float ViewAngle => viewAngle;
    public float SweepPeriod => sweepPeriod;

    private void Awake()
    {
        if (sweepPivot == null)
        {
            sweepPivot = transform;
        }

        ApplyModeDefaults();
        CaptureHomeRotation();
    }

    private void Start()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerState>();
        }
        detectionMeter = SecurityDetectionMeter.GetOrCreate(player);
    }

    private void Update()
    {
        if (sweepPivot == null)
        {
            sweepPivot = transform;
            CaptureHomeRotation();
        }

        float sweepPhase = sweepPeriod <= 0.01f ? 0f : Time.time * (Mathf.PI * 2f / sweepPeriod);
        float yawOffset = Mathf.Sin(sweepPhase) * sweepHalfAngle;
        sweepPivot.localRotation = homeRotation * Quaternion.Euler(0f, yawOffset, 0f);
        UpdateEnabledIndicator();

        if (!IsEnabled || player == null || player.isHidden || player.isCaught)
        {
            return;
        }

        if (CanSeePlayer())
        {
            detectionMeter.ReportDetection(15f);
        }
    }

    public void ConfigureForTest(CameraKind cameraKind, PlayerState target, SecurityDetectionMeter meter)
    {
        kind = cameraKind;
        player = target;
        detectionMeter = meter;
        ApplyModeDefaults();
        CaptureHomeRotation();
    }

    public void SetEnabled(bool shouldBeEnabled)
    {
        startsEnabled = shouldBeEnabled;
        UpdateEnabledIndicator(true);
    }

    public void ConfigureVisuals(
        Transform pivot,
        Renderer indicatorRenderer,
        int materialIndex,
        Material enabledMaterial,
        Material disabledMaterial)
    {
        sweepPivot = pivot != null ? pivot : transform;
        initialRotationCaptured = false;
        CaptureHomeRotation();

        stateIndicatorRenderer = indicatorRenderer;
        stateIndicatorMaterialIndex = Mathf.Max(0, materialIndex);
        enabledIndicatorMaterial = enabledMaterial;
        disabledIndicatorMaterial = disabledMaterial;
        hasVisualState = false;
        UpdateEnabledIndicator(true);
    }

    public bool DisableFromSecurityPanel(float durationSeconds)
    {
        if (!IsLinkedToSecurityPanel || durationSeconds <= 0f)
        {
            return false;
        }

        panelDisabledUntil = Mathf.Max(panelDisabledUntil, Time.time + durationSeconds);
        UpdateEnabledIndicator(true);
        return true;
    }

    private void ApplyModeDefaults()
    {
        if (kind == CameraKind.LobbyScanner)
        {
            viewRange = 6f;
            viewAngle = 45f;
            sweepPeriod = 4f;
        }
        else
        {
            viewRange = 12f;
            viewAngle = 60f;
            sweepPeriod = 6f;
        }
    }

    private void CaptureHomeRotation()
    {
        if (sweepPivot == null || initialRotationCaptured)
        {
            return;
        }

        homeRotation = sweepPivot.localRotation;
        initialRotationCaptured = true;
    }

    private void UpdateEnabledIndicator(bool force = false)
    {
        if (stateIndicatorRenderer == null || enabledIndicatorMaterial == null || disabledIndicatorMaterial == null)
        {
            return;
        }

        bool currentlyEnabled = IsEnabled;
        if (!force && hasVisualState && lastVisualEnabled == currentlyEnabled)
        {
            return;
        }

        Material[] materials = stateIndicatorRenderer.sharedMaterials;
        if (stateIndicatorMaterialIndex >= materials.Length)
        {
            return;
        }

        materials[stateIndicatorMaterialIndex] = currentlyEnabled ? enabledIndicatorMaterial : disabledIndicatorMaterial;
        stateIndicatorRenderer.sharedMaterials = materials;
        lastVisualEnabled = currentlyEnabled;
        hasVisualState = true;
    }

    private bool CanSeePlayer()
    {
        if (player == null || sweepPivot == null)
        {
            return false;
        }

        Vector3 origin = sweepPivot.position;
        Collider targetCollider = player.GetComponent<Collider>();
        if (targetCollider == null)
        {
            targetCollider = player.GetComponentInChildren<Collider>(true);
        }

        Vector3 target = targetCollider != null
            ? targetCollider.bounds.center
            : player.transform.position + Vector3.up * targetHeight;
        Vector3 toTarget = target - origin;
        float distance = toTarget.magnitude;
        if (distance > viewRange || distance <= 0.001f ||
            Vector3.Angle(sweepPivot.forward, toTarget) > viewAngle * 0.5f)
        {
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            toTarget / distance,
            distance,
            lineOfSightLayers,
            QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                continue;
            }

            return hit.transform == player.transform ||
                   hit.transform.IsChildOf(player.transform) ||
                   hit.collider.GetComponentInParent<PlayerState>() == player;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Transform pivot = sweepPivot != null ? sweepPivot : transform;
        float range = kind == CameraKind.LobbyScanner ? 6f : viewRange;
        float angle = kind == CameraKind.LobbyScanner ? 45f : viewAngle;
        Vector3 origin = pivot.position;
        Gizmos.color = kind == CameraKind.LobbyScanner
            ? new Color(0.2f, 0.85f, 1f, 0.85f)
            : new Color(1f, 0.2f, 0.2f, 0.85f);
        Gizmos.DrawWireSphere(origin, range);

        Quaternion leftSweep = pivot.rotation * Quaternion.Euler(0f, -sweepHalfAngle, 0f);
        Quaternion rightSweep = pivot.rotation * Quaternion.Euler(0f, sweepHalfAngle, 0f);
        Vector3 left = leftSweep * Quaternion.Euler(0f, -angle * 0.5f, 0f) * Vector3.forward;
        Vector3 right = rightSweep * Quaternion.Euler(0f, angle * 0.5f, 0f) * Vector3.forward;
        Gizmos.DrawLine(origin, origin + left * range);
        Gizmos.DrawLine(origin, origin + right * range);
    }
}
