using UnityEngine;


[DisallowMultipleComponent]
public sealed class DoorInteractable : MonoBehaviour
{
    [SerializeField, Min(1f)] private float turnSpeed = 240f;
    [SerializeField] private float openAngle = 95f;

    private Quaternion closedLocalRotation;
    private bool isOpen;
    private float targetOpenAngle;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        closedLocalRotation = transform.localRotation;
    }

    public void Toggle(Transform interactingPlayer)
    {
        var door = GetComponentInParent<LevelDoorMetadata>();
        if (door && door.CurrentLockType != LevelDoorMetadata.DoorLockType.Unlocked) return;
        isOpen = !isOpen;
        if (isOpen)
        {
            float playerSide = interactingPlayer != null
                ? Vector3.Dot(interactingPlayer.position - transform.position, transform.forward)
                : -1f;

            // Positive Y turns the leaf toward local -Z Select the direction
            // that swings the door away from the side the player approaches from
            targetOpenAngle = playerSide >= 0f ? Mathf.Abs(openAngle) : -Mathf.Abs(openAngle);
        }
    }

    private void Update()
    {
        Quaternion target = closedLocalRotation * Quaternion.Euler(0f, isOpen ? targetOpenAngle : 0f, 0f);
        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            target,
            turnSpeed * Time.deltaTime);
    }
}
