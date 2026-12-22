using System.Collections.Generic;
using UnityEngine;


[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class HidingSpot : MonoBehaviour
{
    private static readonly List<HidingSpot> ActiveSpots = new List<HidingSpot>();

    [SerializeField] private Transform interactionPoint;
    [SerializeField] private Transform hidePoint;
    [SerializeField] private Transform exitPoint;
    [SerializeField, Min(0.5f)] private float interactionDistance = 1f;

    public Vector3 HidePosition => hidePoint != null ? hidePoint.position : transform.position;
    public Quaternion HideRotation => hidePoint != null ? hidePoint.rotation : transform.rotation;
    public Vector3 ExitPosition => exitPoint != null ? exitPoint.position : transform.position - transform.forward * 2.5f;
    public Quaternion ExitRotation => exitPoint != null ? exitPoint.rotation : transform.rotation;

    private void Awake()
    {
        Collider spotCollider = GetComponent<Collider>();
        spotCollider.isTrigger = true;
    }

    private void OnEnable()
    {
        if (!ActiveSpots.Contains(this))
        {
            ActiveSpots.Add(this);
        }
    }

    private void OnDisable()
    {
        ActiveSpots.Remove(this);
    }

    public static HidingSpot FindNearest(Vector3 position)
    {
        HidingSpot nearest = null;
        float nearestDistanceSquared = float.PositiveInfinity;

        for (int i = ActiveSpots.Count - 1; i >= 0; i--)
        {
            HidingSpot spot = ActiveSpots[i];
            if (spot == null || !spot.isActiveAndEnabled)
            {
                ActiveSpots.RemoveAt(i);
                continue;
            }

            Vector3 point = spot.interactionPoint != null
                ? spot.interactionPoint.position
                : spot.transform.position;
            float distanceSquared = (point - position).sqrMagnitude;

            if (distanceSquared <= spot.interactionDistance * spot.interactionDistance &&
                distanceSquared < nearestDistanceSquared)
            {
                nearest = spot;
                nearestDistanceSquared = distanceSquared;
            }
        }

        return nearest;
    }
}

