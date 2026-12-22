using UnityEngine;
using UnityEngine.InputSystem;


[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerState))]
public sealed class ThirdPersonPlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Camera")]
    [SerializeField] private Transform cameraTarget;
    [SerializeField] private Transform cameraTransform;
    [SerializeField, Min(0.5f)] private float cameraDistance = 4.5f;
    [SerializeField, Min(0f)] private float cameraHeight = 1.6f;
    [SerializeField, Min(0.01f)] private float cameraCollisionRadius = 0.2f;
    [SerializeField, Min(0f)] private float cameraCollisionPadding = 0.1f;
    [SerializeField, Min(0.01f)] private float cameraReturnSmoothTime = 0.15f;
    [SerializeField] private LayerMask cameraCollisionLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Range(0.01f, 1f)] private float mouseSensitivity = 0.12f;
    [SerializeField, Min(1f)] private float gamepadLookSpeed = 180f;
    [SerializeField] private float minimumPitch = -25f;
    [SerializeField] private float maximumPitch = 65f;

    [Header("Movement")]
    [SerializeField, Min(0f)] private float walkSpeed = 4f;
    [SerializeField, Min(0f)] private float sprintSpeed = 8f;
    [SerializeField, Min(0f)] private float crouchSpeed = 2f;
    [SerializeField, Min(1f)] private float turnSpeed = 540f;
    [SerializeField] private float gravity = -20f;

    [Header("Crouch")]
    [SerializeField, Min(0.5f)] private float crouchedHeight = 1.2f;
    [SerializeField] private Transform visualBody;

    [Header("Noise radius (read by AI)")]
    [SerializeField, Min(0f)] private float idleNoiseRadius = 0f;
    [SerializeField, Min(0f)] private float walkNoiseRadius = 4f;
    [SerializeField, Min(0f)] private float sprintNoiseRadius = 8f;
    [SerializeField, Min(0f)] private float crouchNoiseRadius = 0f;

    [Header("Animation (optional)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string moveSpeedParameter = "MoveSpeed";
    [SerializeField] private string crouchingParameter = "IsCrouching";
    [SerializeField] private string sprintingParameter = "IsSprinting";
    [SerializeField] private string groundedParameter = "IsGrounded";

    private CharacterController characterController;
    private PlayerState playerState;
    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction sprintAction;
    private InputAction crouchAction;

    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 standingVisualScale;
    private Vector3 standingVisualLocalPosition;
    private Vector3 standingCameraTargetLocalPosition;
    private float verticalVelocity;
    private float yaw;
    private float pitch;
    private float currentCameraDistance;
    private float cameraDistanceSmoothVelocity;
    private int moveSpeedParameterHash;
    private int crouchingParameterHash;
    private int sprintingParameterHash;
    private int groundedParameterHash;
    private bool isCrouching;
    private readonly Collider[] overlapBuffer = new Collider[16];
    private readonly RaycastHit[] cameraHitBuffer = new RaycastHit[16];

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerState = GetComponent<PlayerState>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        moveSpeedParameterHash = Animator.StringToHash(moveSpeedParameter);
        crouchingParameterHash = Animator.StringToHash(crouchingParameter);
        sprintingParameterHash = Animator.StringToHash(sprintingParameter);
        groundedParameterHash = Animator.StringToHash(groundedParameter);

        standingHeight = characterController.height;
        standingCenter = characterController.center;
        currentCameraDistance = cameraDistance;
        if (visualBody == null)
        {
            Transform placeholderBody = transform.Find("Placeholder Body");
            if (placeholderBody != null)
            {
                visualBody = placeholderBody;
            }
        }
        if (visualBody != null)
        {
            standingVisualScale = visualBody.localScale;
            standingVisualLocalPosition = visualBody.localPosition;
        }
        if (cameraTarget != null)
        {
            standingCameraTargetLocalPosition = cameraTarget.localPosition;
        }
        crouchedHeight = Mathf.Clamp(crouchedHeight, characterController.radius * 2f, standingHeight);

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTarget == null)
        {
            yaw = transform.eulerAngles.y;
        }
        else
        {
            yaw = cameraTarget.eulerAngles.y;
        }
    }

    private void OnEnable()
    {
        if (inputActions == null)
        {
            Debug.LogError("ThirdPersonPlayerController needs the InputSystem_Actions asset assigned.", this);
            return;
        }

        playerMap = inputActions.FindActionMap("Player", false);
        if (playerMap == null)
        {
            Debug.LogError("The assigned Input Actions asset has no 'Player' action map.", this);
            return;
        }

        moveAction = playerMap.FindAction("Move", false);
        lookAction = playerMap.FindAction("Look", false);
        sprintAction = playerMap.FindAction("Sprint", false);
        crouchAction = playerMap.FindAction("Crouch", false);

        playerMap.Enable();
    }

    private void OnDisable()
    {
        if (playerMap != null)
        {
            playerMap.Disable();
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void Update()
    {
        if (playerState.isCaught)
        {
            playerState.noiseRadius = idleNoiseRadius;
            UpdateAnimation(0f, false, false);
            return;
        }

        ReadLookInput();

        if (playerState.isHidden)
        {
            playerState.noiseRadius = idleNoiseRadius;
            UpdateAnimation(0f, false, false);
            return;
        }

        ReadMovementInput();
    }

    private void ReadLookInput()
    {
        if (lookAction == null || cameraTransform == null)
        {
            return;
        }

        Vector2 look = lookAction.ReadValue<Vector2>();
        if (lookAction.activeControl != null && lookAction.activeControl.device is Mouse)
        {
            yaw += look.x * mouseSensitivity;
            pitch -= look.y * mouseSensitivity;
        }
        else
        {
            yaw += look.x * gamepadLookSpeed * Time.deltaTime;
            pitch -= look.y * gamepadLookSpeed * Time.deltaTime;
        }

        pitch = Mathf.Clamp(pitch, minimumPitch, maximumPitch);
    }

    private void ReadMovementInput()
    {
        Vector2 moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        isCrouching = crouchAction != null && crouchAction.IsPressed();

        if (!isCrouching && !CanStand())
        {
            isCrouching = true;
        }

        SetCrouch(isCrouching);

        bool hasMovement = moveInput.sqrMagnitude > 0.01f;
        bool isSprinting = !isCrouching &&
                           hasMovement &&
                           sprintAction != null &&
                           sprintAction.IsPressed();

        float speed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        Vector3 horizontal = forward * moveInput.y + right * moveInput.x;

        if (horizontal.sqrMagnitude > 1f)
        {
            horizontal.Normalize();
        }

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 velocity = horizontal * speed;
        velocity.y = verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);

        if (horizontal.sqrMagnitude > 0.01f)
        {
            Quaternion movementFacing = Quaternion.LookRotation(horizontal, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                movementFacing,
                turnSpeed * Time.deltaTime);
        }

        if (!hasMovement)
        {
            playerState.noiseRadius = idleNoiseRadius;
        }
        else if (isCrouching)
        {
            playerState.noiseRadius = crouchNoiseRadius;
        }
        else if (isSprinting)
        {
            playerState.noiseRadius = sprintNoiseRadius;
        }
        else
        {
            playerState.noiseRadius = walkNoiseRadius;
        }

        UpdateAnimation(horizontal.magnitude * speed, isCrouching, isSprinting);
    }

    private void SetCrouch(bool crouch)
    {
        float targetHeight = crouch ? crouchedHeight : standingHeight;
        float halfHeightDifference = (standingHeight - targetHeight) * 0.5f;

        characterController.height = targetHeight;
        characterController.center = standingCenter - Vector3.up * halfHeightDifference;
        if (visualBody != null)
        {
            Vector3 bodyScale = standingVisualScale;
            bodyScale.y *= targetHeight / standingHeight;
            visualBody.localScale = bodyScale;
            visualBody.localPosition = standingVisualLocalPosition - Vector3.up * halfHeightDifference;
        }
        if (cameraTarget != null)
        {
            cameraTarget.localPosition = standingCameraTargetLocalPosition - Vector3.up * halfHeightDifference;
        }
    }

    private void UpdateAnimation(float moveSpeed, bool crouching, bool sprinting)
    {
        if (animator == null || !animator.isActiveAndEnabled)
        {
            return;
        }

        animator.SetFloat(moveSpeedParameterHash, moveSpeed);
        animator.SetBool(crouchingParameterHash, crouching);
        animator.SetBool(sprintingParameterHash, sprinting);
        animator.SetBool(groundedParameterHash, characterController.isGrounded);
    }

    private bool CanStand()
    {
        float radius = Mathf.Max(0.05f, characterController.radius * 0.95f);
        Vector3 bottom = transform.position + standingCenter -
                         Vector3.up * (standingHeight * 0.5f) +
                         Vector3.up * radius;
        Vector3 top = bottom + Vector3.up * (standingHeight - radius * 2f);

        int overlapCount = Physics.OverlapCapsuleNonAlloc(
            bottom,
            top,
            radius,
            overlapBuffer,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < overlapCount; i++)
        {
            Collider hit = overlapBuffer[i];
            if (hit != null && hit != characterController && hit.bounds.max.y > transform.position.y + 0.05f && !hit.transform.IsChildOf(transform))
            {
                return false;
            }
        }

        return true;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
        {
            return;
        }

        Vector3 targetPosition = cameraTarget != null
            ? cameraTarget.position
            : transform.position + Vector3.up * cameraHeight;

        Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0f);
        float safeDistance = FindCameraDistance(targetPosition, cameraRotation);
        float smoothTime = safeDistance < currentCameraDistance ? 0.03f : cameraReturnSmoothTime;
        currentCameraDistance = Mathf.SmoothDamp(
            currentCameraDistance,
            safeDistance,
            ref cameraDistanceSmoothVelocity,
            smoothTime,
            Mathf.Infinity,
            Time.deltaTime);

        cameraTransform.position = targetPosition - cameraRotation * Vector3.forward * currentCameraDistance;
        cameraTransform.rotation = cameraRotation;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && isActiveAndEnabled)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private float FindCameraDistance(Vector3 origin, Quaternion cameraRotation)
    {
        Vector3 direction = -(cameraRotation * Vector3.forward);
        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            cameraCollisionRadius,
            direction,
            cameraHitBuffer,
            cameraDistance,
            cameraCollisionLayers,
            QueryTriggerInteraction.Ignore);

        float nearestDistance = cameraDistance;
        bool foundBlockingCollider = false;
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = cameraHitBuffer[i].collider;
            if (hitCollider == null || hitCollider == characterController || hitCollider.transform == transform || hitCollider.transform.IsChildOf(transform))
            {
                continue;
            }

            nearestDistance = Mathf.Min(nearestDistance, cameraHitBuffer[i].distance);
            foundBlockingCollider = true;
        }

        if (!foundBlockingCollider)
        {
            return cameraDistance;
        }

        return Mathf.Clamp(nearestDistance - cameraCollisionPadding, 0.15f, cameraDistance);
    }
}

