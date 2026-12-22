using UnityEngine;

public class DoorLock : MonoBehaviour
{
    [Header("Access")]
    [SerializeField] private MissionInventory inventory;
    [SerializeField] private ItemDefinition requiredKeycard;

    [Header("Lock States")]
    [SerializeField] private bool lockdownLocked;
    [SerializeField] private bool emergencyLocked;

    [Header("Door Animation")]
    [SerializeField] private Animator doorAnimator;
    [SerializeField] private string openTrigger = "Open";

    private bool isOpen;

    public bool TryOpen()
    {
        if (isOpen)
        {
            Debug.Log("The door is already open.", this);
            return true;
        }

        if (emergencyLocked)
        {
            Debug.Log("The door is emergency-locked.", this);
            return false;
        }

        if (lockdownLocked)
        {
            Debug.Log("The door is locked down.", this);
            return false;
        }

        if (requiredKeycard != null)
        {
            if (inventory == null)
            {
                Debug.LogError("Assign a MissionInventory to this door.", this);
                return false;
            }

            if (!inventory.HasItem(requiredKeycard))
            {
                Debug.Log("Keycard required.", this);
                return false;
            }
        }

        isOpen = true;

        if (doorAnimator != null)
            doorAnimator.SetTrigger(openTrigger);

        Debug.Log("Door unlocked and opened.", this);
        return true;
    }

    public void SetLockdown(bool locked)
    {
        lockdownLocked = locked;
    }

    public void SetEmergencyLock(bool locked)
    {
        emergencyLocked = locked;
    }

    [ContextMenu("Test: Try Open")]
    private void TestTryOpen()
    {
        TryOpen();
    }
}