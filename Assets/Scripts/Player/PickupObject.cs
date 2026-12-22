using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public sealed class PickupObject : MonoBehaviour
{
    private Rigidbody body;
    private Collider[] objectColliders;
    private bool[] originalColliderStates;
    private bool isHeld;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        objectColliders = GetComponentsInChildren<Collider>(true);
        originalColliderStates = new bool[objectColliders.Length];
        for (int i = 0; i < objectColliders.Length; i++)
        {
            originalColliderStates[i] = objectColliders[i].enabled;
        }
    }

    public void PickUp(Transform holdPoint)
    {
        if (isHeld || holdPoint == null)
        {
            return;
        }

        isHeld = true;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        body.useGravity = false;
        SetCollidersEnabled(false);

        transform.SetParent(holdPoint, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Drop(Vector3 position)
    {
        if (!isHeld)
        {
            return;
        }

        transform.SetParent(null, true);
        transform.position = position;
        isHeld = false;
        SetCollidersEnabled(true);
        body.isKinematic = false;
        body.useGravity = true;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private void SetCollidersEnabled(bool enabledState)
    {
        for (int i = 0; i < objectColliders.Length; i++)
        {
            objectColliders[i].enabled = enabledState && originalColliderStates[i];
        }
    }
}
