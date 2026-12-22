using System;
using UnityEngine;
using UnityEngine.AI;


[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class GuardAI : MonoBehaviour
{
    public enum GuardState
    {
        Patrol,
        Investigate,
        Chase,
        Return
    }

    [Serializable]
    private sealed class PatrolPoint
    {
        public GuardPatrolWaypoint waypoint;
    }

    [Header("References")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerState player;
    [SerializeField] private SecurityDetectionMeter detectionMeter;
    [SerializeField] private DistractionThrower distractionSource;
    [SerializeField] private PatrolPoint[] patrolPoints = Array.Empty<PatrolPoint>();

    [Header("View cone")]
    [SerializeField, Min(0.1f)] private float normalSightRadius = 8f;
    [SerializeField, Min(0.1f)] private float alertSightRadius = 10f;
    [SerializeField, Range(1f, 360f)] private float fieldOfView = 90f;
    [SerializeField, Min(0f)] private float eyeHeight = 1.6f;
    [SerializeField, Min(0.1f)] private float playerTargetHeight = 1.1f;
    [SerializeField] private LayerMask lineOfSightLayers = Physics.DefaultRaycastLayers;

    [Header("State timings")]
    [SerializeField, Min(0f)] private float continuousSightToChase = 1f;
    [SerializeField, Min(0f)] private float loseSightToReturn = 5f;
    [SerializeField, Min(0f)] private float investigateWait = 8f;
    [SerializeField, Min(0f)] private float hidingSpotCatchDistance = 2f;
    [SerializeField, Min(0f)] private float chaseCatchDistance = 1f;
    [SerializeField, Min(0.05f)] private float destinationRefreshInterval = 0.2f;

    [Header("Animation parameters")]
    [SerializeField] private string moveSpeedParameter = "MoveSpeed";
    [SerializeField] private string investigateParameter = "IsInvestigating";
    [SerializeField] private string chaseParameter = "IsChasing";

    private GuardState state = GuardState.Patrol;
    private int patrolIndex;
    private int returnIndex;
    private float lastSeenTime = float.NegativeInfinity;
    private float continuousSightTime;
    private float nextDestinationRefresh;
    private float nextPlayerNoiseCheck;
    private float investigateWaitUntil;
    private Vector3 lastKnownPlayerPosition;
    private int moveSpeedParameterHash;
    private int investigateParameterHash;
    private int chaseParameterHash;
    private bool hasStarted;

    public GuardState CurrentState => state;
    public event Action<GuardState> StateChanged;

    private void Awake()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        moveSpeedParameterHash = Animator.StringToHash(moveSpeedParameter);
        investigateParameterHash = Animator.StringToHash(investigateParameter);
        chaseParameterHash = Animator.StringToHash(chaseParameter);
    }

    private void Start()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerState>();
        }
        detectionMeter = SecurityDetectionMeter.GetOrCreate(player);
        if (distractionSource == null)
        {
            distractionSource = FindAnyObjectByType<DistractionThrower>();
        }

        hasStarted = true;
        SubscribeToWorldEvents();

        ApplyStateSpeed();
        GoToWaypoint(patrolIndex);
        UpdateAnimator();
    }

    private void OnEnable()
    {
        if (hasStarted)
        {
            SubscribeToWorldEvents();
        }
    }

    private void OnDisable()
    {
        if (distractionSource != null)
        {
            distractionSource.NoiseLanded -= HandleDistractionNoise;
        }
    }

    private void SubscribeToWorldEvents()
    {
        if (distractionSource != null)
        {
            distractionSource.NoiseLanded -= HandleDistractionNoise;
            distractionSource.NoiseLanded += HandleDistractionNoise;
        }
    }

    public float IgnorePlayerUntil { get; set; }

    private void Update()
    {
        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        if (player == null)
        {
            player = FindAnyObjectByType<PlayerState>();
        }
        if (player == null)
        {
            UpdateAnimator();
            return;
        }

        if (player.isCaught || Time.time < IgnorePlayerUntil)
        {
            if (state != GuardState.Return)
            {
                BeginReturn();
            }
            UpdateReturn();
            UpdateAnimator();
            return;
        }

        if (CheckCompromisedHidingSpot())
        {
            UpdateAnimator();
            return;
        }

        bool canSeePlayer = CanSeePlayer();
        if (canSeePlayer)
        {
            lastSeenTime = Time.time;
            lastKnownPlayerPosition = player.transform.position;
            continuousSightTime += Time.deltaTime;
            detectionMeter.ReportDetection(40f);
            if (state == GuardState.Investigate)
            {
                investigateWaitUntil = 0f;
            }

            if (state == GuardState.Chase)
            {
                RefreshDestination(lastKnownPlayerPosition, true);
                if (Vector3.Distance(transform.position, player.transform.position) <= chaseCatchDistance)
                {
                    detectionMeter.TriggerCaught();
                }
            }
            else if (continuousSightTime >= continuousSightToChase)
            {
                SetState(GuardState.Chase);
                RefreshDestination(lastKnownPlayerPosition, true);
            }
        }
        else
        {
            continuousSightTime = 0f;
            if (state == GuardState.Chase && Time.time - lastSeenTime >= loseSightToReturn)
            {
                // Check the last sighting before returning to the route
                investigateWaitUntil = 0f;
                SetState(GuardState.Investigate);
                RefreshDestination(lastKnownPlayerPosition, true);
            }
        }

        if (state != GuardState.Chase)
        {
            CheckPlayerNoise();
        }

        switch (state)
        {
            case GuardState.Patrol:
                UpdatePatrol();
                break;
            case GuardState.Investigate:
                UpdateInvestigation();
                break;
            case GuardState.Return:
                UpdateReturn();
                break;
        }

        UpdateAnimator();
    }

    public void Configure(
        GuardPatrolWaypoint[] route,
        PlayerState target,
        SecurityDetectionMeter meter,
        DistractionThrower noiseSource,
        Animator guardAnimator = null)
    {
        patrolPoints = new PatrolPoint[route != null ? route.Length : 0];
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            patrolPoints[i] = new PatrolPoint { waypoint = route[i] };
        }
        player = target;
        detectionMeter = meter;
        distractionSource = noiseSource;
        if (guardAnimator != null)
        {
            animator = guardAnimator;
        }
    }

    public void SetAnimator(Animator guardAnimator)
    {
        animator = guardAnimator;
    }

    public static void InvestigateNearest(PlayerState target)
    {
        if (target == null)
        {
            return;
        }

        GuardAI[] guards = FindObjectsByType<GuardAI>();
        GuardAI nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (GuardAI guard in guards)
        {
            if (guard.state == GuardState.Chase || guard.agent == null || !guard.agent.isOnNavMesh)
            {
                continue;
            }

            float distance = (guard.transform.position - target.transform.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = guard;
            }
        }

        if (nearest != null)
        {
            nearest.lastKnownPlayerPosition = target.transform.position;
            nearest.BeginInvestigation(target.transform.position);
        }
    }

    public static void ReturnAllToPatrol()
    {
        foreach (GuardAI guard in FindObjectsByType<GuardAI>())
        {
            guard.BeginReturn();
        }
    }

    private bool CanSeePlayer()
    {
        if (player == null || player.isHidden || player.isCaught)
        {
            return false;
        }

        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Collider targetCollider = player.GetComponent<Collider>();
        if (targetCollider == null)
        {
            targetCollider = player.GetComponentInChildren<Collider>(true);
        }

        Vector3 target = targetCollider != null
            ? targetCollider.bounds.center
            : player.transform.position + Vector3.up * playerTargetHeight;
        Vector3 toTarget = target - eyePosition;
        float distance = toTarget.magnitude;
        float sightRadius = detectionMeter != null && detectionMeter.Value >= 70f
            ? alertSightRadius
            : normalSightRadius;

        if (distance > sightRadius || distance <= 0.001f ||
            Vector3.Angle(transform.forward, toTarget) > fieldOfView * 0.5f)
        {
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(
            eyePosition,
            toTarget / distance,
            distance,
            lineOfSightLayers,
            QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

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

    private bool CheckCompromisedHidingSpot()
    {
        if (player == null || !player.isHidden ||
            (state != GuardState.Investigate && state != GuardState.Chase))
        {
            return false;
        }

        HidingSpot[] hidingSpots = FindObjectsByType<HidingSpot>();
        foreach (HidingSpot spot in hidingSpots)
        {
            if (Vector3.Distance(player.transform.position, spot.HidePosition) <= 0.5f &&
                Vector3.Distance(transform.position, spot.HidePosition) <= hidingSpotCatchDistance)
            {
                detectionMeter.TriggerCaught();
                return true;
            }
        }

        return false;
    }

    private void CheckPlayerNoise()
    {
        if (player == null || player.isHidden || player.noiseRadius <= 0f || Time.time < nextPlayerNoiseCheck)
        {
            return;
        }

        nextPlayerNoiseCheck = Time.time + 0.25f;
        float radius = player.noiseRadius;
        if ((player.transform.position - transform.position).sqrMagnitude <= radius * radius)
        {
            lastKnownPlayerPosition = player.transform.position;
            BeginInvestigation(lastKnownPlayerPosition);
        }
    }

    private void HandleDistractionNoise(Vector3 position, float radius)
    {
        if (state == GuardState.Chase || radius <= 0f ||
            (position - transform.position).sqrMagnitude > radius * radius)
        {
            return;
        }

        BeginInvestigation(position);
    }

    private void BeginInvestigation(Vector3 position)
    {
        if (agent == null || !agent.isOnNavMesh || state == GuardState.Chase)
        {
            return;
        }

        lastKnownPlayerPosition = position;
        investigateWaitUntil = 0f;
        SetState(GuardState.Investigate);
        RefreshDestination(position, true);
    }

    private void BeginReturn()
    {
        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        SetState(GuardState.Return);
        returnIndex = FindNearestPatrolPoint();
        GoToWaypoint(returnIndex);
    }

    private void UpdatePatrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0 || patrolPoints[patrolIndex]?.waypoint == null)
        {
            agent.isStopped = true;
            return;
        }

        if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.1f)
        {
            return;
        }

        GuardPatrolWaypoint waypoint = patrolPoints[patrolIndex].waypoint;
        if (investigateWaitUntil <= 0f)
        {
            investigateWaitUntil = Time.time + waypoint.WaitTime;
            return;
        }

        if (Time.time >= investigateWaitUntil)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            investigateWaitUntil = 0f;
            GoToWaypoint(patrolIndex);
        }
    }

    private void UpdateInvestigation()
    {
        if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.1f)
        {
            return;
        }

        if (investigateWaitUntil <= 0f)
        {
            investigateWaitUntil = Time.time + investigateWait;
            return;
        }

        if (Time.time >= investigateWaitUntil)
        {
            BeginReturn();
        }
    }

    private void UpdateReturn()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            SetState(GuardState.Patrol);
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            patrolIndex = returnIndex;
            investigateWaitUntil = 0f;
            SetState(GuardState.Patrol);
            GoToWaypoint(patrolIndex);
        }
    }

    private int FindNearestPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            return 0;
        }

        int nearestIndex = 0;
        float nearestDistance = float.PositiveInfinity;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            GuardPatrolWaypoint waypoint = patrolPoints[i]?.waypoint;
            if (waypoint == null)
            {
                continue;
            }

            float distance = (waypoint.transform.position - transform.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestIndex = i;
            }
        }

        return nearestIndex;
    }

    private void GoToWaypoint(int index)
    {
        if (patrolPoints == null || index < 0 || index >= patrolPoints.Length ||
            patrolPoints[index]?.waypoint == null)
        {
            return;
        }

        RefreshDestination(patrolPoints[index].waypoint.transform.position, true);
    }

    private void RefreshDestination(Vector3 position, bool immediate = false)
    {
        if (agent == null || !agent.isOnNavMesh || (!immediate && Time.time < nextDestinationRefresh))
        {
            return;
        }

        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, agent.areaMask))
        {
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            nextDestinationRefresh = Time.time + destinationRefreshInterval;
        }
    }

    private void SetState(GuardState nextState)
    {
        if (state == nextState)
        {
            return;
        }

        state = nextState;
        ApplyStateSpeed();
        StateChanged?.Invoke(state);
    }

    private void ApplyStateSpeed()
    {
        if (agent == null)
        {
            return;
        }

        agent.speed = state switch
        {
            GuardState.Patrol => 3f,
            GuardState.Investigate => 4f,
            GuardState.Chase => 6f,
            GuardState.Return => 3f,
            _ => 3f
        };
    }

    private void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        animator.SetFloat(moveSpeedParameterHash, agent != null ? agent.velocity.magnitude : 0f);
        animator.SetBool(investigateParameterHash, state == GuardState.Investigate);
        animator.SetBool(chaseParameterHash, state == GuardState.Chase);
    }

    private void OnDrawGizmosSelected()
    {
        float radius = detectionMeter != null && detectionMeter.Value >= 70f ? alertSightRadius : normalSightRadius;
        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Gizmos.color = new Color(1f, 0.75f, 0f, 0.8f);
        Gizmos.DrawWireSphere(origin, radius);
        Vector3 left = Quaternion.Euler(0f, -fieldOfView * 0.5f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, fieldOfView * 0.5f, 0f) * transform.forward;
        Gizmos.DrawLine(origin, origin + left * radius);
        Gizmos.DrawLine(origin, origin + right * radius);
    }
}
