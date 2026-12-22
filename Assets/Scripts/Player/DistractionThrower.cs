using System;
using UnityEngine;
using UnityEngine.InputSystem;


[DisallowMultipleComponent]
public sealed class DistractionThrower : MonoBehaviour
{
    [Header("Prototype input")]
    [SerializeField] private string throwBinding = "<Keyboard>/g";
    [SerializeField, Min(0)] private int charges = 3;

    [Header("Ground aim")]
    [SerializeField, Min(0.5f)] private float minimumAimDistance = 1.5f;
    [SerializeField, Min(1f)] private float maximumAimDistance = 10f;
    [SerializeField, Min(0.1f)] private float aimDistanceStep = 0.5f;
    [SerializeField] private LayerMask aimCollisionLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.1f)] private float markerDiameter = 0.55f;
    [SerializeField] private Color markerColor = new Color(1f, 0.82f, 0.12f, 1f);

    [Header("Throw settings")]
    [SerializeField, Min(0.1f)] private float throwSpeed = 7f;
    [SerializeField, Min(0.1f)] private float minimumFlightTime = 0.65f;
    [SerializeField, Min(0.1f)] private float maximumFlightTime = 2f;
    [SerializeField, Min(0f)] private float noiseRadius = 8f;
    [SerializeField, Min(0f)] private float spawnHeight = 1.1f;
    [SerializeField, Min(0f)] private float spawnForwardOffset = 0.8f;

    private InputAction throwAction;
    private float aimDistance = 5f;
    private Vector3 aimTargetPoint;
    private GameObject runtimeAimMarker;
    private Renderer aimMarkerRenderer;
    private MaterialPropertyBlock markerProperties;
    private readonly RaycastHit[] aimHitBuffer = new RaycastHit[32];

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public int RemainingCharges => charges;

  
    public event Action<Vector3, float> NoiseLanded;

    private void Awake()
    {
        aimDistance = Mathf.Clamp(aimDistance, minimumAimDistance, maximumAimDistance);

        throwAction = new InputAction("Throw Distraction", InputActionType.Button, throwBinding);
        throwAction.AddBinding("<Gamepad>/rightShoulder");

        CreateAimMarker();
        UpdateAimTarget();
    }

    private void OnEnable()
    {
        if (throwAction != null)
        {
            throwAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (throwAction != null)
        {
            throwAction.Disable();
        }
    }

    private void OnDestroy()
    {
        if (throwAction != null)
        {
            throwAction.Dispose();
        }

        if (runtimeAimMarker != null)
        {
            Destroy(runtimeAimMarker);
        }
    }

    private void Update()
    {
        UpdateAimDistance();
        UpdateAimTarget();

        if (throwAction != null && throwAction.WasPressedThisFrame())
        {
            TryThrow();
        }
    }

    public bool TryThrow()
    {
        if (charges <= 0)
        {
            return false;
        }

        UpdateAimTarget();

        Vector3 origin = transform.position +
                         Vector3.up * spawnHeight +
                         transform.forward * spawnForwardOffset;
        Vector3 displacement = aimTargetPoint - origin;
        Vector3 horizontalDisplacement = new Vector3(displacement.x, 0f, displacement.z);
        float horizontalDistance = horizontalDisplacement.magnitude;
        float flightTime = Mathf.Clamp(
            horizontalDistance / throwSpeed,
            minimumFlightTime,
            maximumFlightTime);

        float gravityY = Physics.gravity.y;
        float verticalVelocity = (displacement.y - 0.5f * gravityY * flightTime * flightTime) / flightTime;
        Vector3 launchVelocity = horizontalDisplacement / flightTime + Vector3.up * verticalVelocity;

        GameObject projectileObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectileObject.name = "Distraction";
        projectileObject.transform.position = origin;
        projectileObject.transform.localScale = Vector3.one * 0.2f;

        Rigidbody body = projectileObject.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.linearVelocity = launchVelocity;

        DistractionProjectile projectile = projectileObject.AddComponent<DistractionProjectile>();
        projectile.Initialize(noiseRadius);
        projectile.Landed += HandleProjectileLanded;

        charges--;
        if (runtimeAimMarker != null)
        {
            runtimeAimMarker.SetActive(charges > 0);
        }

        return true;
    }

    private void UpdateAimDistance()
    {
        if (Mouse.current == null)
        {
            return;
        }

        float scrollDelta = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scrollDelta) < 0.01f)
        {
            return;
        }

        aimDistance = Mathf.Clamp(
            aimDistance + Mathf.Sign(scrollDelta) * aimDistanceStep,
            minimumAimDistance,
            maximumAimDistance);
    }

    private void UpdateAimTarget()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (flatForward.sqrMagnitude < 0.001f)
        {
            flatForward = Vector3.forward;
        }

        float targetDistance = aimDistance;
        Vector3 obstacleRayOrigin = transform.position + Vector3.up * 0.5f;
        int hitCount = Physics.RaycastNonAlloc(
            obstacleRayOrigin,
            flatForward,
            aimHitBuffer,
            aimDistance,
            aimCollisionLayers,
            QueryTriggerInteraction.Ignore);

        float nearestObstacle = aimDistance;
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = aimHitBuffer[i];
            Collider hitCollider = hit.collider;
            if (hitCollider == null ||
                hitCollider.transform == transform ||
                hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }

            nearestObstacle = Mathf.Min(nearestObstacle, hit.distance);
        }

        if (nearestObstacle < aimDistance)
        {
            targetDistance = Mathf.Max(0.25f, nearestObstacle - 0.25f);
        }

        Vector3 horizontalTarget = transform.position + flatForward * targetDistance;
        Vector3 groundRayOrigin = horizontalTarget + Vector3.up * 3f;

        if (Physics.Raycast(
                groundRayOrigin,
                Vector3.down,
                out RaycastHit groundHit,
                8f,
                aimCollisionLayers,
                QueryTriggerInteraction.Ignore) &&
            groundHit.normal.y > 0.5f)
        {
            aimTargetPoint = groundHit.point;
        }
        else
        {
            aimTargetPoint = new Vector3(horizontalTarget.x, transform.position.y, horizontalTarget.z);
        }

        if (runtimeAimMarker != null)
        {
            runtimeAimMarker.transform.position = aimTargetPoint + Vector3.up * 0.035f;
            runtimeAimMarker.SetActive(charges > 0);
        }
    }

    private void CreateAimMarker()
    {
        runtimeAimMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        runtimeAimMarker.name = "Distraction Ground Aim";
        Collider markerCollider = runtimeAimMarker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            Destroy(markerCollider);
        }

        runtimeAimMarker.transform.localScale = new Vector3(markerDiameter, 0.015f, markerDiameter);
        aimMarkerRenderer = runtimeAimMarker.GetComponent<Renderer>();
        markerProperties = new MaterialPropertyBlock();

        if (aimMarkerRenderer != null)
        {
            aimMarkerRenderer.GetPropertyBlock(markerProperties);
            markerProperties.SetColor(BaseColorId, markerColor);
            markerProperties.SetColor(ColorId, markerColor);
            aimMarkerRenderer.SetPropertyBlock(markerProperties);
        }
    }

    private void HandleProjectileLanded(Vector3 position, float radius)
    {
        NoiseLanded?.Invoke(position, radius);
    }
}

