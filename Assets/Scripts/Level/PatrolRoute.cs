using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PatrolRoute : MonoBehaviour
{
    [SerializeField] private string routeId = "PATROL-01";
    [SerializeField] private string zoneName = "Lobby";
    [SerializeField] private bool loop = true;
    [SerializeField] private float defaultWaitSeconds = 2.0f;
    [SerializeField] private List<Transform> waypoints = new List<Transform>();

    public string RouteId => routeId;
    public string ZoneName => zoneName;
    public bool Loop => loop;
    public float DefaultWaitSeconds => defaultWaitSeconds;
    public IReadOnlyList<Transform> Waypoints => waypoints;

    public void Configure(string id, string zone, bool isLoop, float waitSeconds, List<Transform> points)
    {
        routeId = id;
        zoneName = zone;
        loop = isLoop;
        defaultWaitSeconds = waitSeconds;
        waypoints = points ?? new List<Transform>();
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Count == 0)
        {
            return;
        }

        Gizmos.color = new Color(1f, 0.58f, 0.14f, 0.85f);
        for (int i = 0; i < waypoints.Count; i++)
        {
            Transform current = waypoints[i];
            if (current == null)
            {
                continue;
            }

            Gizmos.DrawSphere(current.position + Vector3.up * 0.25f, 0.22f);

            int nextIndex = i + 1;
            if (nextIndex >= waypoints.Count)
            {
                if (!loop)
                {
                    break;
                }
                nextIndex = 0;
            }

            Transform nextWaypoint = waypoints[nextIndex];
            if (nextWaypoint != null)
            {
                Gizmos.DrawLine(current.position + Vector3.up * 0.25f, nextWaypoint.position + Vector3.up * 0.25f);
            }
        }
    }
}
