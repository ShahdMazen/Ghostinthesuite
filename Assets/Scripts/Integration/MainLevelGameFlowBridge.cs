using System.Collections;
using System.Collections.Generic;
using Ghost;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;


[DisallowMultipleComponent]
[RequireComponent(typeof(LevelPresent))]
public sealed class MainLevelGameFlowBridge : MonoBehaviour
{
    private const string MainLevelSceneName = "MainLevel";
    private const string UiOverlaySceneName = "Mission";

    [Header("Interaction settings")]
    [SerializeField, Min(1f)] private float interactRange = 2.6f;
    [SerializeField, Min(0.5f)] private float searchHoldSeconds = 2.0f;
    [SerializeField, Min(1f)] private float panelHoldSeconds = 4.0f;
    [SerializeField, Min(5f)] private float panelDisableSeconds = 40.0f;
    private Vector3 entry;
    private Quaternion entryRotation;
    private float noise;
    private SecurityCamera reserveCamera;

    [Header("Runtime state (read-only)")]
    [SerializeField] private string keycardSpotId;
    [SerializeField] private string clueASpotId;
    [SerializeField] private string clueBSpotId;
    [SerializeField] private string fileIntelSpotId;

    private PlayerHider hider;
    private PlayerInteractionController interactions;
    private PlayerState player;
    private ThirdPersonPlayerController playerController;
    private DistractionThrower distractionThrower;
    private SecurityDetectionMeter detectionMeter;
    private ZoneLightingController lightingController;

    private readonly List<SecurityCamera> spawnedCameras = new List<SecurityCamera>();
    private readonly List<CameraMountAnimator> cameraMounts = new List<CameraMountAnimator>();
    private readonly List<GuardAI> spawnedGuards = new List<GuardAI>();
    private readonly List<LevelDoorMetadata> doors = new List<LevelDoorMetadata>();
    private readonly List<SearchableSpotMarker> searchableSpots = new List<SearchableSpotMarker>();
    private readonly HashSet<string> searchedSpotIds = new HashSet<string>();

    private SearchableSpotMarker safeAnchor;
    private SearchableSpotMarker panelAnchor;
    private SearchableSpotMarker targetFileAnchor;
    private SearchableSpotMarker extractionAnchor;

    private SearchableSpotMarker activeHoldSpot;
    private float holdProgress;
    private float panelCooldownUntil;
    private float panelDisabledUntil;
    private float abilityFreezeUntil;
    private float lastToastUntil;
    private string lastToastText;
    private bool caughtRespawnPending;
    private bool lastAlarmState;
    private bool lastModalOpen;
    private bool uiSceneRequested;
    private float lastMeterValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterAutoBootstrap()
    {
        SceneManager.sceneLoaded -= OnAnySceneLoaded;
        SceneManager.sceneLoaded += OnAnySceneLoaded;

        if (SceneManager.GetActiveScene().name == MainLevelSceneName)
        {
            EnsureBridgeExists();
        }
    }

    private static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MainLevelSceneName)
        {
            EnsureBridgeExists();
        }
    }

    private static void EnsureBridgeExists()
    {
        if (FindAnyObjectByType<MainLevelGameFlowBridge>() != null)
        {
            return;
        }

        GameObject bridgeObject = new GameObject("MainLevel_GameFlowBridge");
        bridgeObject.AddComponent<LevelPresent>();
        bridgeObject.AddComponent<MainLevelGameFlowBridge>();
    }

    private void Awake()
    {
        if (GetComponent<LevelPresent>() == null)
        {
            gameObject.AddComponent<LevelPresent>();
        }

        // Starting in MainLevel skips the loadout screen so supply a default for Play Mode
        if (MissionSession.Loadout == null || MissionSession.Ended)
        {
            MissionSession.Begin(Ghost.BundleGenerator.PreviewMedium());
        }

        MissionHooks.ClaimAuthority();
        MissionHooks.ClaimAbilityInput();
        EnsureUiOverlayLoaded();
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerState>();
        if (player != null)
        {
            hider = player.GetComponent<PlayerHider>();
            if (!hider) hider = player.gameObject.AddComponent<PlayerHider>();
            interactions = player.GetComponent<PlayerInteractionController>();
            entry = player.transform.position;
            entryRotation = player.transform.rotation;
            playerController = player.GetComponent<ThirdPersonPlayerController>();
            distractionThrower = player.GetComponent<DistractionThrower>();
        }

        detectionMeter = SecurityDetectionMeter.GetOrCreate(player);
        if (detectionMeter != null)
        {
            detectionMeter.Caught -= OnPlayerCaughtByAI;
            detectionMeter.Caught += OnPlayerCaughtByAI;
        }

        lightingController = ZoneLightingController.Instance != null
            ? ZoneLightingController.Instance
            : FindAnyObjectByType<ZoneLightingController>();

        CacheLevelMarkers();
        AssignRandomizedObjectives();
        SpawnCamerasFromMounts();
        SpawnGuardsFromPatrolRoutes();
        SyncDoorLockVisuals();

        SetCursorForGameplay();
        ShowStatusToast("Infiltrate AETHER CORP: Search for the Keycard & Safe Code.");
    }

    private void OnDestroy()
    {
        if (detectionMeter != null)
        {
            detectionMeter.Caught -= OnPlayerCaughtByAI;
        }
        SceneManager.sceneLoaded -= OnUiOverlayLoaded;
    }

    private void EnsureUiOverlayLoaded()
    {
        if (FindAnyObjectByType<MissionSessionController>() != null || uiSceneRequested)
        {
            return;
        }

        Scene existing = SceneManager.GetSceneByName(UiOverlaySceneName);
        if (existing.isLoaded)
        {
            CleanupAdditiveUiScene(existing);
            return;
        }

        uiSceneRequested = true;
        SceneManager.sceneLoaded += OnUiOverlayLoaded;
        SceneManager.LoadSceneAsync(UiOverlaySceneName, LoadSceneMode.Additive);
    }

    private void OnUiOverlayLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != UiOverlaySceneName)
        {
            return;
        }

        SceneManager.sceneLoaded -= OnUiOverlayLoaded;
        CleanupAdditiveUiScene(scene);
        SetCursorForGameplay();
    }

    private static void CleanupAdditiveUiScene(Scene uiScene)
    {
        if (!uiScene.IsValid() || !uiScene.isLoaded)
        {
            return;
        }

        int mainLevelEventSystems = 0;
        EventSystem[] allEventSystems = FindObjectsByType<EventSystem>();
        foreach (EventSystem es in allEventSystems)
        {
            if (es.gameObject.scene != uiScene)
            {
                mainLevelEventSystems++;
            }
        }

        foreach (GameObject root in uiScene.GetRootGameObjects())
        {
            foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
            {
                cam.enabled = false;
                cam.gameObject.SetActive(false);
            }

            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
            {
                listener.enabled = false;
            }

            if (mainLevelEventSystems > 0)
            {
                foreach (EventSystem es in root.GetComponentsInChildren<EventSystem>(true))
                {
                    es.gameObject.SetActive(false);
                }
            }
        }
    }

    private void CacheLevelMarkers()
    {
        doors.Clear();
        doors.AddRange(FindObjectsByType<LevelDoorMetadata>());

        searchableSpots.Clear();
        SearchableSpotMarker[] markers = FindObjectsByType<SearchableSpotMarker>();
        foreach (SearchableSpotMarker marker in markers)
        {
            switch (marker.Category)
            {
                case SearchableSpotMarker.AnchorCategory.SearchableSpot:
                    searchableSpots.Add(marker);
                    break;
                case SearchableSpotMarker.AnchorCategory.Safe:
                    safeAnchor = marker;
                    break;
                case SearchableSpotMarker.AnchorCategory.SecurityPanel:
                    panelAnchor = marker;
                    break;
                case SearchableSpotMarker.AnchorCategory.TargetFile:
                    targetFileAnchor = marker;
                    break;
                case SearchableSpotMarker.AnchorCategory.ExtractionZone:
                    extractionAnchor = marker;
                    break;
            }
        }
    }

    private void AssignRandomizedObjectives()
    {
        if (searchableSpots.Count == 0)
        {
            return;
        }

        List<SearchableSpotMarker> shuffled = searchableSpots.FindAll(s => s.SpotId.StartsWith("SEARCH-OFF") || s.SpotId.StartsWith("SEARCH-CORR"));
        if (shuffled.Count < 4) shuffled = new List<SearchableSpotMarker>(searchableSpots);
        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        keycardSpotId = shuffled.Count > 0 ? shuffled[0].SpotId : string.Empty;
        clueASpotId = shuffled.Count > 1 ? shuffled[1].SpotId : string.Empty;
        clueBSpotId = shuffled.Count > 2 ? shuffled[2].SpotId : string.Empty;
        fileIntelSpotId = shuffled.Count > 3 ? shuffled[3].SpotId : string.Empty;
    }

    private void SpawnCamerasFromMounts()
    {
        cameraMounts.Clear();
        spawnedCameras.Clear();

        CameraMountAnimator[] mounts = FindObjectsByType<CameraMountAnimator>();
        foreach (CameraMountAnimator mount in mounts)
        {
            cameraMounts.Add(mount);
            Transform pivot = mount.LensPivot != null ? mount.LensPivot : mount.transform;

            SecurityCamera securityCamera = mount.GetComponent<SecurityCamera>();
            if (securityCamera == null)
            {
                securityCamera = mount.gameObject.AddComponent<SecurityCamera>();
            }

            mount.enabled = false;

            SecurityCamera.CameraKind kind = mount.IsLobbyScanner
                ? SecurityCamera.CameraKind.LobbyScanner
                : SecurityCamera.CameraKind.SecurityCamera;

            securityCamera.ConfigureForTest(kind, player, detectionMeter);
            securityCamera.ConfigureVisuals(pivot, null, 0, null, null);
            spawnedCameras.Add(securityCamera);
            if (securityCamera.IsLinkedToSecurityPanel) reserveCamera = securityCamera;
        }
    }

    private void SpawnGuardsFromPatrolRoutes()
    {
        spawnedGuards.Clear();

        PatrolRoute[] routes = FindObjectsByType<PatrolRoute>();
        Transform guardsRoot = new GameObject("Runtime_Guards").transform;
        guardsRoot.SetParent(transform, false);

        for (int i = 0; i < routes.Length; i++)
        {
            PatrolRoute route = routes[i];
            if (route.Waypoints == null || route.Waypoints.Count == 0)
            {
                continue;
            }

            GuardPatrolWaypoint[] guardWaypoints = new GuardPatrolWaypoint[route.Waypoints.Count];
            for (int w = 0; w < route.Waypoints.Count; w++)
            {
                Transform waypointTransform = route.Waypoints[w];
                GuardPatrolWaypoint waypoint = waypointTransform.GetComponent<GuardPatrolWaypoint>();
                if (waypoint == null)
                {
                    waypoint = waypointTransform.gameObject.AddComponent<GuardPatrolWaypoint>();
                }
                waypoint.SetWaitTime(route.DefaultWaitSeconds);
                guardWaypoints[w] = waypoint;
            }

            Vector3 spawnPos = route.Waypoints[0].position;
            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                spawnPos = hit.position;
            }

            GameObject guardGo = new GameObject($"Guard_{route.RouteId}");
            guardGo.transform.SetParent(guardsRoot, false);
            guardGo.transform.position = spawnPos;

            CapsuleCollider collider = guardGo.AddComponent<CapsuleCollider>();
            collider.height = 1.9f;
            collider.radius = 0.35f;
            collider.center = new Vector3(0f, 0.95f, 0f);

            NavMeshAgent agent = guardGo.AddComponent<NavMeshAgent>();
            agent.radius = 0.38f;
            agent.height = 1.9f;
            agent.speed = 2.0f;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;

            AttachGuardVisual(guardGo.transform, i);

            GuardAI guardAI = guardGo.AddComponent<GuardAI>();
            guardAI.Configure(guardWaypoints, player, detectionMeter, distractionThrower);
            spawnedGuards.Add(guardAI);
            if (route.RouteId.Contains("OFFICE")) guardGo.SetActive(false);
        }
    }

    private static void AttachGuardVisual(Transform guardRoot, int index)
    {
        int variant = (index % 4) + 1;
        GameObject modelPrefab = Resources.Load<GameObject>($"SuiteGuard{variant}");
        if (modelPrefab != null)
        {
            GameObject visual = Object.Instantiate(modelPrefab, guardRoot);
            visual.name = "BodyGuard_Model";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            return;
        }
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Guard_Body";
        body.transform.SetParent(guardRoot, false);
        body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        body.transform.localScale = new Vector3(0.65f, 0.95f, 0.65f);
        Destroy(body.GetComponent<Collider>());

        Renderer bodyRenderer = body.GetComponent<Renderer>();
        if (bodyRenderer != null)
        {
            bodyRenderer.material.color = new Color(0.18f, 0.22f, 0.30f);
        }
    }

    private void Update()
    {
        if (MissionSession.Ended)
        {
            SetModalInputState(true);
            return;
        }

        SyncModalCursorAndPlayerInput();
        if (MissionSession.IsPaused || player == null) return;
        if (player.transform.position.z > 16f) MissionSession.CompleteObjective(0);
        if (player.transform.position.z > 18f) MissionSession.CompleteObjective(1);
        if (player.transform.position.z > 38f) MissionSession.CompleteObjective(3);
        if (player.transform.position.z > 56f && MissionSession.HasFile) MissionSession.CompleteObjective(8);
        if (distractionThrower && distractionThrower.RemainingCharges != MissionSession.Distractions)
            MissionSession.SetDistractions(distractionThrower.RemainingCharges);
        SyncDetectionAndAlarm();
        SyncCameraVisualsAndPanel();
        SyncDoorLockVisuals();
        UpdateAbilityInput();
        UpdateObjectiveInteractions();
        UpdateExtractionCheck();
    }

    private void SyncModalCursorAndPlayerInput()
    {
        SafePanelUIController safePanel = FindAnyObjectByType<SafePanelUIController>();
        ObjectivesScreenController objScreen = FindAnyObjectByType<ObjectivesScreenController>();
        bool modalOpen = MissionSession.IsPaused ||
                         (safePanel != null && safePanel.IsOpen) ||
                         (objScreen != null && objScreen.IsOpen);

        if (modalOpen != lastModalOpen)
        {
            lastModalOpen = modalOpen;
            SetModalInputState(modalOpen);
        }
    }

    private void SetModalInputState(bool modalOpen)
    {
        if (playerController != null)
        {
            playerController.enabled = !modalOpen;
        }

        if (distractionThrower != null)
        {
            distractionThrower.enabled = !modalOpen;
        }

        if (hider) hider.enabled = !modalOpen;
        if (interactions) interactions.enabled = !modalOpen;
        Cursor.lockState = modalOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = modalOpen;
    }

    private void SetCursorForGameplay()
    {
        lastModalOpen = false;
        SetModalInputState(false);
    }

    private void SyncDetectionAndAlarm()
    {
        if (detectionMeter != null && !caughtRespawnPending)
        {
            float meterNow = detectionMeter.Value;
            float hudNow = MissionHooks.Detection;

            if (hudNow > lastMeterValue + 1.5f && Mathf.Abs(meterNow - lastMeterValue) <= 0.2f)
            {
                detectionMeter.AddInstantDetection(hudNow - lastMeterValue);
                meterNow = detectionMeter.Value;
            }
            else if (Mathf.Abs(meterNow - lastMeterValue) > 0.05f && meterNow < 100f)
            {
                MissionHooks.SetDetection(meterNow);
            }

            lastMeterValue = meterNow;
        }

        bool alarmActive = MissionHooks.AlarmActive;
        if (alarmActive != lastAlarmState)
        {
            lastAlarmState = alarmActive;
            if (lightingController != null)
            {
                lightingController.SetAlarmState(alarmActive);
            }
        }
    }

    private void OnPlayerCaughtByAI(PlayerState caughtPlayer)
    {
        if (caughtRespawnPending || MissionSession.Ended)
        {
            return;
        }

        MissionHooks.NotifyCaught();
        foreach (var guard in spawnedGuards)
            if (!guard.gameObject.activeSelf) { guard.gameObject.SetActive(true); break; }
        if (lightingController != null)
        {
            lightingController.SetAlarmState(true);
        }

        if (MissionHooks.Chances > 0)
        {
            StartCoroutine(RespawnAfterCatchRoutine());
        }
    }

    private IEnumerator RespawnAfterCatchRoutine()
    {
        caughtRespawnPending = true;
        ShowStatusToast($"Spotted! {MissionHooks.Chances} chance(s) left. Alarm active!");
        yield return new WaitForSeconds(1.2f);

        Vector3 respawnPos = entry;
        Quaternion respawnRot = entryRotation;
        if (detectionMeter != null)
        {
            detectionMeter.CompleteCaughtRespawn(respawnPos, respawnRot);
        }

        caughtRespawnPending = false;
    }

    private void SyncCameraVisualsAndPanel()
    {
        bool abilityFreeze = Time.time < abilityFreezeUntil;
        bool panelDisabled = Time.time < panelDisabledUntil;

        if (panelDisabled != MissionSession.CamerasDisabled)
            MissionSession.SetCamerasDisabled(panelDisabled);
        if (panelDisabled && Time.time >= lastToastUntil)
        {
            float remaining = Mathf.Max(0f, panelDisabledUntil - Time.time);
            MissionHooks.SetPanelStatus($"Cameras disabled ({Mathf.CeilToInt(remaining)}s)");
        }
        else if (!panelDisabled && Time.time >= lastToastUntil)
        {
            MissionHooks.SetPanelStatus(MissionSession.HasFile ? "Exit north / F opens doors" :
                !MissionSession.HasKeycard || MissionSession.ClueCount() < 3 ? "Search offices and corridors / F opens doors" :
                !MissionSession.SafeOpen ? "Upstairs east: safe" : "Upstairs west: security panel");
            lastToastText = null;
        }

        for (int i = 0; i < spawnedCameras.Count; i++)
        {
            SecurityCamera securityCamera = spawnedCameras[i];
            if (securityCamera == null) continue;

            bool reserve = securityCamera == reserveCamera && MissionSession.Chances == RuleNumbers.StartingChances;
            if ((abilityFreeze || reserve) && securityCamera.IsEnabled)
            {
                securityCamera.SetEnabled(false);
            }
            else if (!abilityFreeze && !reserve && !securityCamera.IsEnabled && (!securityCamera.IsLinkedToSecurityPanel || !panelDisabled))
            {
                securityCamera.SetEnabled(true);
            }

            if (i < cameraMounts.Count && cameraMounts[i] != null)
            {
                CameraMountAnimator.CameraVisualState state = !securityCamera.IsEnabled
                    ? CameraMountAnimator.CameraVisualState.Disabled
                    : (MissionHooks.AlarmActive
                        ? CameraMountAnimator.CameraVisualState.Alert
                        : CameraMountAnimator.CameraVisualState.Active);
                cameraMounts[i].SetVisualState(state);
            }
        }
    }

    private void SyncDoorLockVisuals()
    {
        for (int i = 0; i < doors.Count; i++)
        {
            LevelDoorMetadata door = doors[i];
            if (door == null) continue;

            if (door.DoorId == "DOOR-SAFE-ROOM" && MissionHooks.HasKeycard &&
                door.CurrentLockType != LevelDoorMetadata.DoorLockType.Unlocked)
            {
                door.SetLockType(LevelDoorMetadata.DoorLockType.Unlocked);
            }
            else if ((door.DoorId == "DOOR-FINAL-ENTRY" || door.DoorId == "DOOR-EXIT") &&
                     MissionHooks.HasFile &&
                     door.CurrentLockType != LevelDoorMetadata.DoorLockType.Unlocked)
            {
                door.SetLockType(LevelDoorMetadata.DoorLockType.Unlocked);
            }
        }
    }

    private void UpdateAbilityInput()
    {
        if (lastModalOpen || player.isCaught || player.isHidden || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.qKey.wasPressedThisFrame)
        {
            if (MissionHooks.TryUseAbility())
            {
                var ability = MissionSession.Loadout.Ability;
                float duration = ability == AbilityId.Disguise ? 12f : ability == AbilityId.Hack ? 20f : 6f;
                if (ability != AbilityId.Disguise) abilityFreezeUntil = Time.time + duration;
                if (ability != AbilityId.Hack)
                    foreach (var guard in spawnedGuards) guard.IgnorePlayerUntil = Time.time + duration;
                detectionMeter.ClearDetection();
                lastMeterValue = 0f;
                AudioDirector.Instance?.PlayUi(UiSound.Confirm);
                ShowStatusToast($"{ability} active for {duration}s. Alert cleared.");
            }
            else
            {
                ShowStatusToast("Ability already used this mission.");
            }
        }
    }

    private void UpdateObjectiveInteractions()
    {
        if (player && player.isHidden && !lastModalOpen)
        {
            ResetHold();
            MissionHooks.SetInteractPrompt(true, "[ E ] Leave locker");
            return;
        }
        if (player == null || lastModalOpen || player.isCaught)
        {
            ResetHold();
            MissionHooks.SetInteractPrompt(false);
            return;
        }

        // A locker takes priority when two interactions share the E key
        if (HidingSpot.FindNearest(player.transform.position) != null)
        {
            ResetHold();
            MissionHooks.SetInteractPrompt(true, "[ E ] Hide / Exit Locker");
            return;
        }

        SearchableSpotMarker nearest = FindNearestObjectiveAnchor(out float dist);
        if (nearest == null || dist > interactRange)
        {
            ResetHold();
            MissionHooks.SetInteractPrompt(false);
            return;
        }

        bool ePressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool eHeld = Keyboard.current != null && Keyboard.current.eKey.isPressed;

        switch (nearest.Category)
        {
            case SearchableSpotMarker.AnchorCategory.SearchableSpot:
                HandleSearchableInteraction(nearest, eHeld);
                break;

            case SearchableSpotMarker.AnchorCategory.SecurityPanel:
                HandleSecurityPanelInteraction(nearest, eHeld);
                break;

            case SearchableSpotMarker.AnchorCategory.Safe:
                ResetHold();
                MissionHooks.SetInteractPrompt(true, MissionHooks.SafeOpen
                    ? "Safe is already open"
                    : "[ E ] Open Safe Keypad");
                if (!MissionSession.HasKeycard) MissionHooks.SetInteractPrompt(true, "Keycard required");
                else if (ePressed && !MissionSession.SafeOpen)
                {
                    MissionHooks.OpenSafePanel();
                }
                break;

            case SearchableSpotMarker.AnchorCategory.TargetFile:
                ResetHold();
                if (MissionHooks.HasFile)
                {
                    MissionHooks.SetInteractPrompt(true, "Target File secured — head to EXIT!");
                }
                else if (!MissionSession.CanTakeFile)
                {
                    MissionHooks.SetInteractPrompt(true, !MissionSession.SafeOpen ? "Unlock the safe first" :
                        !MissionSession.HasFileLocation ? "Find the file intel" : "Disable cameras at the panel");
                }
                else
                {
                    MissionHooks.SetInteractPrompt(true, "[ E ] Steal Target File");
                    if (ePressed)
                    {
                        MissionHooks.SetFile(true);
                        AudioDirector.Instance?.PlayUi(UiSound.Confirm);
                        ShowStatusToast("File secured! Escape north within 90s.");
                    }
                }
                break;
        }
    }

    private void HandleSearchableInteraction(SearchableSpotMarker spot, bool eHeld)
    {
        if (searchedSpotIds.Contains(spot.SpotId))
        {
            ResetHold();
            MissionHooks.SetInteractPrompt(true, $"{spot.SpotId} (Already searched)");
            return;
        }

        if (!eHeld)
        {
            ResetHold();
            MissionHooks.SetInteractPrompt(true, "Hold E to search / Shift to rush");
            return;
        }

        if (activeHoldSpot != spot)
        {
            activeHoldSpot = spot;
            holdProgress = 0f;
        }

        bool rush = Keyboard.current.leftShiftKey.isPressed;
        holdProgress += Time.deltaTime * (rush ? 2.5f : 1f);
        noise = rush ? 14f : 2f;
        if (rush) detectionMeter.ReportDetection(36f);
        int percentComplete = Mathf.Clamp(Mathf.RoundToInt((holdProgress / searchHoldSeconds) * 100f), 0, 100);
        MissionHooks.SetInteractPrompt(true, $"Search {percentComplete}%   Noise {(rush ? "[|||||]" : "[|....]")}");

        if (holdProgress >= searchHoldSeconds)
        {
            CompleteSearchSpot(spot);
            ResetHold();
        }
    }

    private void CompleteSearchSpot(SearchableSpotMarker spot)
    {
        searchedSpotIds.Add(spot.SpotId);
        AudioDirector.Instance?.PlayUi(UiSound.Confirm);

        if (spot.SpotId == keycardSpotId)
        {
            MissionHooks.SetKeycard(true);
            player.AddItem("keycard_office");
            ShowStatusToast("Found KEYCARD! Safe Room door unlocked.");
        }
        else if (spot.SpotId == clueASpotId)
        {
            MissionHooks.SetClues(true, MissionHooks.HasFragmentB, MissionHooks.HasFileLocation);
            string codeA = MissionSession.SafeCode.Substring(0, 2);
            ShowStatusToast($"Found Clue Part A: {codeA}-- (Check Tab for Objectives)");
        }
        else if (spot.SpotId == clueBSpotId)
        {
            MissionHooks.SetClues(MissionHooks.HasFragmentA, true, MissionHooks.HasFileLocation);
            string codeB = MissionSession.SafeCode.Substring(2, 2);
            ShowStatusToast($"Found Clue Part B: --{codeB} (Check Tab for Objectives)");
        }
        else if (spot.SpotId == fileIntelSpotId)
        {
            MissionHooks.SetClues(MissionHooks.HasFragmentA, MissionHooks.HasFragmentB, true);
            ShowStatusToast("Found Intel: Target File is in the Restricted Floor Server Vault.");
        }
        else
        {
            ShowStatusToast("Nothing useful in this cabinet. Keep searching.");
        }
    }

    private void HandleSecurityPanelInteraction(SearchableSpotMarker spot, bool eHeld)
    {
        if (Time.time < panelCooldownUntil)
        {
            ResetHold();
            int secondsLeft = Mathf.CeilToInt(panelCooldownUntil - Time.time);
            MissionHooks.SetInteractPrompt(true, $"Panel rebooting ({secondsLeft}s)");
            return;
        }

        if (!eHeld)
        {
            ResetHold();
            MissionHooks.SetInteractPrompt(true, "[ Hold E 4s ] Disable Cameras");
            return;
        }

        if (activeHoldSpot != spot)
        {
            activeHoldSpot = spot;
            holdProgress = 0f;
        }

        holdProgress += Time.deltaTime;
        int percentComplete = Mathf.Clamp(Mathf.RoundToInt((holdProgress / panelHoldSeconds) * 100f), 0, 100);
        MissionHooks.SetInteractPrompt(true, $"[ E ] Disabling cameras... {percentComplete}%");

        if (holdProgress >= panelHoldSeconds)
        {
            int count = 0;
            foreach (SecurityCamera cam in spawnedCameras)
            {
                if (cam != null && cam.DisableFromSecurityPanel(panelDisableSeconds))
                {
                    count++;
                }
            }
            panelDisabledUntil = Time.time + panelDisableSeconds;
            panelCooldownUntil = Time.time + panelDisableSeconds + 15f;
            MissionHooks.SetCamerasDisabled(true);
            AudioDirector.Instance?.PlayUi(UiSound.Confirm);
            ShowStatusToast($"{count} security cameras disabled for {Mathf.RoundToInt(panelDisableSeconds)}s!");
            ResetHold();
        }
    }

    private void UpdateExtractionCheck()
    {
        if (player == null || player.isCaught || lastModalOpen || extractionAnchor == null || MissionSession.Ended)
        {
            return;
        }

        float distance = Vector3.Distance(player.transform.position, extractionAnchor.InteractionPoint.position);
        if (distance <= 2.4f)
        {
            if (MissionHooks.HasFile)
            {
                MissionHooks.ReachExit();
            }
            else if (Time.time >= lastToastUntil)
            {
                ShowStatusToast("Grab the Target File in the Server Vault before extracting!");
            }
        }
    }

    private SearchableSpotMarker FindNearestObjectiveAnchor(out float bestDistance)
    {
        SearchableSpotMarker best = null;
        float minDist = float.PositiveInfinity;
        Vector3 p = player.transform.position;

        void Consider(SearchableSpotMarker m)
        {
            if (m == null) return;
            float distanceToSpot = Vector3.Distance(p, m.InteractionPoint.position);
            if (distanceToSpot < minDist)
            {
                minDist = distanceToSpot;
                best = m;
            }
        }

        for (int i = 0; i < searchableSpots.Count; i++) Consider(searchableSpots[i]);
        Consider(safeAnchor);
        Consider(panelAnchor);
        Consider(targetFileAnchor);
        bestDistance = minDist;
        return best;
    }

    private GUIStyle locationStyle;

    private SearchableSpotMarker NextLocation(out string label, out string room)
    {
        string id;
        if (!MissionSession.HasKeycard) { id = keycardSpotId; label = "KEYCARD"; }
        else if (!MissionSession.HasFragmentA) { id = clueASpotId; label = "CODE A"; }
        else if (!MissionSession.HasFragmentB) { id = clueBSpotId; label = "CODE B"; }
        else if (!MissionSession.HasFileLocation) { id = fileIntelSpotId; label = "FILE INTEL"; }
        else if (MissionSession.HasFile) { label = "EXIT"; room = "Final corridor"; return extractionAnchor; }
        else if (!MissionSession.SafeOpen) { label = "SAFE"; room = "Upstairs east"; return safeAnchor; }
        else if (!MissionSession.CamerasDisabled) { label = "PANEL"; room = "Upstairs west"; return panelAnchor; }
        else { label = "FILE"; room = "Central vault"; return targetFileAnchor; }

        foreach (var spot in searchableSpots)
        {
            if (!spot || spot.SpotId != id) continue;
            room = spot.ZoneName;
            if (id.StartsWith("SEARCH-CORR"))
                room = spot.InteractionPoint.position.x < 0 ? "West corridor" : "East corridor";
            return spot;
        }
        room = null;
        return null;
    }

    private void OnGUI()
    {
        if (lastModalOpen || MissionSession.Ended || !player) return;
        if (Keyboard.current != null && Keyboard.current.mKey.isPressed)
        {
            FacilityPlan.Draw(player.transform.position);
            return;
        }
        if (Event.current.type != EventType.Repaint || player.isCaught || player.isHidden) return;
        var camera = Camera.main;
        var goal = NextLocation(out string label, out string room);
        if (!camera || !goal) return;

        Vector3 target = goal.InteractionPoint.position;
        int meters = Mathf.CeilToInt(Vector3.Distance(player.transform.position, target));
        Vector3 point = camera.WorldToViewportPoint(target + Vector3.up * 1.65f);
        bool behind = point.z <= 0;
        float x = behind ? (point.x < .5f ? 1f : 0f) : point.x;
        float y = behind ? .5f : Mathf.Clamp(1f - point.y, .27f, .64f);
        float width = Mathf.Clamp(Screen.width * .14f, 152f, 216f);
        var rect = new Rect(Mathf.Clamp(x * Screen.width - width / 2, 8, Screen.width - width - 8),
            y * Screen.height, width, width * .31f);
        if (locationStyle == null)
            locationStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        locationStyle.fontSize = Mathf.RoundToInt(width * .084f);
        Color previous = GUI.color;
        GUI.color = new Color(.015f, .13f, .16f, .94f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = new Color(.4f, 1f, .82f);
        GUI.DrawTexture(new Rect(rect.x, rect.y, width, 2), Texture2D.whiteTexture);
        string title = $"{label}   {meters} m";
        if (rect.x <= 8) title = "<  " + title;
        else if (rect.xMax >= Screen.width - 8) title += "  >";
        GUI.Label(rect, title + "\n" + room, locationStyle);
        GUI.color = previous;
    }

    private void LateUpdate()
    {
        if (player && noise > 0f) player.noiseRadius = Mathf.Max(player.noiseRadius, noise);
    }

    private void ResetHold()
    {
        noise = 0f;
        activeHoldSpot = null;
        holdProgress = 0f;
    }

    private void ShowStatusToast(string text, float duration = 4.5f)
    {
        lastToastText = text;
        lastToastUntil = Time.time + duration;
        MissionHooks.SetPanelStatus(text);
    }
}
