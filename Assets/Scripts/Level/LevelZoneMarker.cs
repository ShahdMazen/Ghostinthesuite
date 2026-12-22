using UnityEngine;

[DisallowMultipleComponent]
public sealed class LevelZoneMarker : MonoBehaviour
{
    public enum ZoneType
    {
        Lobby,
        Corridors,
        OfficeWing,
        RestrictedFloor,
        FinalCorridor,
        Exit
    }

    [SerializeField] private ZoneType zoneType;
    [SerializeField] private string displayName;
    [SerializeField] private Bounds zoneBounds;

    public ZoneType Zone => zoneType;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? zoneType.ToString() : displayName;
    public Bounds ZoneBounds => zoneBounds;

    public void Configure(ZoneType type, string name, Bounds bounds)
    {
        zoneType = type;
        displayName = name;
        zoneBounds = bounds;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.25f, 0.85f, 1f, 0.55f);
        Gizmos.DrawWireCube(zoneBounds.center, zoneBounds.size);
    }
}
