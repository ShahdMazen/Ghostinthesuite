using UnityEngine;

[DisallowMultipleComponent]
public sealed class SearchableSpotMarker : MonoBehaviour
{
    public enum AnchorCategory
    {
        SearchableSpot,
        Safe,
        SecurityPanel,
        TargetFile,
        ExtractionZone
    }

    [SerializeField] private string spotId = "SEARCH-01";
    [SerializeField] private string zoneName = "Office Wing";
    [SerializeField] private AnchorCategory category = AnchorCategory.SearchableSpot;
    [SerializeField] private Transform interactionPoint;

    public string SpotId => spotId;
    public string ZoneName => zoneName;
    public AnchorCategory Category => category;
    public Transform InteractionPoint => interactionPoint != null ? interactionPoint : transform;

    public void Configure(string id, string zone, AnchorCategory anchorCategory, Transform point)
    {
        spotId = id;
        zoneName = zone;
        category = anchorCategory;
        interactionPoint = point;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = category switch
        {
            AnchorCategory.Safe => new Color(1f, 0.82f, 0.15f, 0.9f),
            AnchorCategory.SecurityPanel => new Color(0.2f, 0.8f, 1f, 0.9f),
            AnchorCategory.TargetFile => new Color(1f, 0.35f, 0.2f, 0.9f),
            AnchorCategory.ExtractionZone => new Color(0.2f, 1f, 0.5f, 0.9f),
            _ => new Color(0.75f, 0.9f, 1f, 0.85f)
        };

        Gizmos.DrawWireSphere(InteractionPoint.position + Vector3.up * 0.5f, 0.45f);
    }
}
