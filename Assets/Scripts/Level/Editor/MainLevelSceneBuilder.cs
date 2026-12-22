#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Assembles the office, places patrol routes and interaction points, and sets up navigation and
/// lighting.
/// </summary>
public static class MainLevelSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/MainLevel.unity";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";

    private const float WallThickness = 0.4f;
    private const float RestrictedFloorY = 1.76f;

    private static readonly StaticEditorFlags StaticArchFlags =
        StaticEditorFlags.ContributeGI |
        StaticEditorFlags.OccluderStatic |
        StaticEditorFlags.OccludeeStatic |
        StaticEditorFlags.ReflectionProbeStatic;

    private static List<Light> trackedZoneLights;
    private static List<Renderer> trackedEmissives;
    private static List<AlarmBeacon> trackedBeacons;
    private static List<FlickeringLight> trackedFlickers;

    private struct Opening
    {
        public float center;
        public float width;
        public float height;

        public Opening(float center, float width, float height)
        {
            this.center = center;
            this.width = width;
            this.height = height;
        }
    }

    [MenuItem("Tools/Level/1. Build Materials & Prefabs")]
    public static void BuildMaterialsAndPrefabs()
    {
        LevelMaterialLibrary.EnsureAllAssets();
        LevelPrefabFactory.BuildAllPrefabs();
        Debug.Log("[Level] Generated URP materials, procedural textures, and modular level prefabs.");
    }

    [MenuItem("Tools/Level/2. Build Main Level Scene (No Bake)")]
    public static void BuildMainLevelSceneMenu()
    {
        BuildMainLevel(bakeNavMesh: true, bakeLighting: false);
    }

    [MenuItem("Tools/Level/3. Build Complete Main Level (NavMesh + Lighting)")]
    public static void BuildCompleteMainLevel()
    {
        BuildMainLevel(bakeNavMesh: true, bakeLighting: true);
    }

    /// <summary>Headless batchmode entry point: builds assets, scene, NavMesh, lighting, and screenshots.</summary>
    public static void BuildAllAndCaptureBatch()
    {
        BuildMainLevel(bakeNavMesh: true, bakeLighting: true);
        LevelScreenshotCapture.CaptureAll();
        Debug.Log("[Level] Batch build + bake + screenshot capture completed.");
    }

    public static void BuildMainLevel(bool bakeNavMesh, bool bakeLighting)
    {
        LevelMaterialLibrary.EnsureAllAssets();
        LevelPrefabFactory.BuildAllPrefabs();
        LevelMaterialLibrary.EnsureFolder("Assets/Scenes");

        trackedZoneLights = new List<Light>();
        trackedEmissives = new List<Renderer>();
        trackedBeacons = new List<AlarmBeacon>();
        trackedFlickers = new List<FlickeringLight>();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ConfigureRenderSettings();

        GameObject levelRoot = new GameObject("MainLevel_Root");
        GameObject zonesRoot = CreateGroup(levelRoot.transform, "Zones");
        GameObject lightingRoot = CreateGroup(levelRoot.transform, "Lighting_And_FX");
        GameObject doorsRoot = CreateGroup(levelRoot.transform, "Doors");
        GameObject hideRoot = CreateGroup(levelRoot.transform, "Hiding_Spots");
        GameObject searchRoot = CreateGroup(levelRoot.transform, "Searchable_And_Objectives");
        GameObject patrolRoot = CreateGroup(levelRoot.transform, "Patrol_Routes");
        GameObject camerasRoot = CreateGroup(levelRoot.transform, "Security_Cameras");
        GameObject navRoot = CreateGroup(levelRoot.transform, "Navigation");

        // Build all 6 architectural zones
        BuildLobby(zonesRoot.transform, doorsRoot.transform, hideRoot.transform, searchRoot.transform, patrolRoot.transform, camerasRoot.transform, lightingRoot.transform);
        BuildCorridors(zonesRoot.transform, doorsRoot.transform, hideRoot.transform, searchRoot.transform, patrolRoot.transform, camerasRoot.transform, lightingRoot.transform);
        BuildOfficeWings(zonesRoot.transform, doorsRoot.transform, hideRoot.transform, searchRoot.transform, patrolRoot.transform, camerasRoot.transform, lightingRoot.transform);
        BuildRestrictedFloor(zonesRoot.transform, doorsRoot.transform, hideRoot.transform, searchRoot.transform, patrolRoot.transform, camerasRoot.transform, lightingRoot.transform);
        BuildFinalCorridor(zonesRoot.transform, doorsRoot.transform, hideRoot.transform, camerasRoot.transform, lightingRoot.transform);
        BuildExitZone(zonesRoot.transform, searchRoot.transform, lightingRoot.transform);

        // Lighting controller with red alarm state support
        GameObject lightingCtrlGo = new GameObject("ZoneLightingController");
        lightingCtrlGo.transform.SetParent(lightingRoot.transform, false);
        ZoneLightingController lightingController = lightingCtrlGo.AddComponent<ZoneLightingController>();
        lightingController.RegisterElements(trackedZoneLights, trackedEmissives, trackedBeacons, trackedFlickers);

        // Ambient directional moon/sky fill (subtle, keeps interior shadows deep)
        GameObject dirGo = new GameObject("Exterior_Fill_Light");
        dirGo.transform.SetParent(lightingRoot.transform, false);
        dirGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        Light dirLight = dirGo.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = new Color(0.55f, 0.68f, 0.88f);
        dirLight.intensity = 0.25f;
        dirLight.shadows = LightShadows.None;

        // Integrate existing Player.prefab and Main Camera
        IntegratePlayer(levelRoot.transform);

        // Add NavMeshSurface covering all zones
        NavMeshSurface navSurface = navRoot.AddComponent<NavMeshSurface>();
        navSurface.collectObjects = CollectObjects.All;
        navSurface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;

        // Ensure Build Settings includes MainLevel
        EnsureSceneInBuildSettings(ScenePath);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        if (bakeNavMesh)
        {
            navSurface.BuildNavMesh();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Level] Baked NavMeshSurface for MainLevel.");
        }

        if (bakeLighting)
        {
            ConfigureLightmappingSettings();
            Lightmapping.Bake();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Level] Baked GI lighting for MainLevel.");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Level] MainLevel built successfully at {ScenePath}");
    }

    private static void ConfigureRenderSettings()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.14f, 0.17f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.06f, 0.08f, 0.11f);
        RenderSettings.fogDensity = 0.011f;
    }

    private static void ConfigureLightmappingSettings()
    {
        Lightmapping.bakedGI = true;
        Lightmapping.realtimeGI = false;
        LightingSettings settings = Lightmapping.lightingSettings;
        if (settings == null)
        {
            settings = new LightingSettings();
            Lightmapping.lightingSettings = settings;
        }
        settings.lightmapResolution = 12f;
        settings.lightmapMaxSize = 1024;
        settings.lightmapPadding = 2;
        settings.ao = true;
        settings.aoMaxDistance = 1.5f;
        settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
    }

    // ZONE 1: LOBBY (x: -12..12, z: 0..16, y: 0, h: 4.6) - Cold corporate
    private static void BuildLobby(
        Transform zonesRoot, Transform doorsRoot, Transform hideRoot,
        Transform searchRoot, Transform patrolRoot, Transform camerasRoot, Transform lightingRoot)
    {
        Transform z = CreateZone(zonesRoot, "Zone_01_Lobby", LevelZoneMarker.ZoneType.Lobby, "AETHER CORP Lobby",
            new Bounds(new Vector3(0f, 2.3f, 8f), new Vector3(24f, 4.6f, 16f)));
        const float h = 4.6f;

        CreateFloor(z, "Lobby_Floor", new Vector3(0f, -0.1f, 8f), new Vector3(24f, 0.2f, 16f), "Floor_Lobby");
        CreateCeiling(z, "Lobby_Ceiling", new Vector3(0f, h + 0.1f, 8f), new Vector3(24f, 0.2f, 16f), "Ceiling_Lobby");

        // South glass curtain entrance wall
        BuildWall(z, "Lobby_Wall_South_Base", new Vector3(0f, 0.3f, 0f), new Vector3(24f, 0.6f, WallThickness), "Metal_Dark");
        BuildWall(z, "Lobby_Wall_South_Glass", new Vector3(0f, 2.4f, 0f), new Vector3(23.6f, 3.6f, 0.12f), "Glass_Partition", isStatic: false);
        BuildWall(z, "Lobby_Wall_South_Header", new Vector3(0f, 4.4f, 0f), new Vector3(24f, 0.4f, WallThickness), "Wall_Lobby");
        for (float mx = -12f; mx <= 12f; mx += 4f)
        {
            BuildWall(z, $"Lobby_South_Mullion_{mx}", new Vector3(mx, 2.3f, 0f), new Vector3(0.24f, h, 0.36f), "Metal_Dark");
        }

        // West & East solid walls
        BuildWall(z, "Lobby_Wall_West", new Vector3(-12f, h * 0.5f, 8f), new Vector3(WallThickness, h, 16f), "Wall_Lobby");
        BuildWall(z, "Lobby_Wall_East", new Vector3(12f, h * 0.5f, 8f), new Vector3(WallThickness, h, 16f), "Wall_Lobby");

        // North wall (z=16) with 3 doorways into Corridors
        BuildWallWithOpeningsX(z, "Lobby_Wall_North", -12f, 12f, 16f, 0f, h, "Wall_Lobby",
            new Opening(-9f, 2.0f, 2.5f),
            new Opening(0f, 2.0f, 2.5f),
            new Opening(9f, 2.0f, 2.5f));

        // Decorative AETHER CORP illuminated sign behind reception
        GameObject signBoard = CreateStaticPart(z, "AETHER_Sign_Back", PrimitiveType.Cube, new Vector3(0f, 3.45f, 15.65f), new Vector3(6.4f, 1.45f, 0.18f), "Metal_Dark");
        signBoard.name = "AETHER_Sign_Back";
        GameObject signFace = CreateStaticPart(z, "AETHER_Sign_Face", PrimitiveType.Cube, new Vector3(0f, 3.45f, 15.54f), new Vector3(6.0f, 1.25f, 0.04f), "Sign_Aether", removeCollider: true);
        trackedEmissives.Add(signFace.GetComponent<Renderer>());

        // Columns for stealth cover
        CreateStaticPart(z, "Lobby_Pillar_W", PrimitiveType.Cube, new Vector3(-6f, h * 0.5f, 8f), new Vector3(0.95f, h, 0.95f), "Wall_Lobby");
        CreateStaticPart(z, "Lobby_Pillar_E", PrimitiveType.Cube, new Vector3(6f, h * 0.5f, 8f), new Vector3(0.95f, h, 0.95f), "Wall_Lobby");

        // Reception desk, sofas, plants & turnstiles
        PlacePrefab(z, "Prefab_ReceptionDesk", "Reception_Desk", new Vector3(0f, 0f, 10.6f), 0f);
        PlacePrefab(z, "Prefab_LobbySofa", "Lobby_Sofa_W", new Vector3(-9.2f, 0f, 4.8f), -90f);
        PlacePrefab(z, "Prefab_LobbySofa", "Lobby_Sofa_E", new Vector3(9.2f, 0f, 4.8f), 90f);
        PlacePrefab(z, "Prefab_PottedPlant", "Lobby_Plant_SW", new Vector3(-10.4f, 0f, 1.6f), 0f);
        PlacePrefab(z, "Prefab_PottedPlant", "Lobby_Plant_SE", new Vector3(10.4f, 0f, 1.6f), 0f);
        PlacePrefab(z, "Prefab_PottedPlant", "Lobby_Plant_NW", new Vector3(-6.2f, 0f, 14.4f), 0f);
        PlacePrefab(z, "Prefab_PottedPlant", "Lobby_Plant_NE", new Vector3(6.2f, 0f, 14.4f), 0f);

        // Turnstile security gates
        for (int i = -1; i <= 1; i += 2)
        {
            CreateStaticPart(z, $"Turnstile_{i}", PrimitiveType.Cube, new Vector3(i * 3.4f, 0.55f, 13.4f), new Vector3(0.32f, 1.1f, 1.3f), "Metal_Steel");
        }

        // Doors into Corridors
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-LOBBY-WEST", "Lobby", new Vector3(-9f, 0f, 16f), 0f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-LOBBY-MAIN", "Lobby", new Vector3(0f, 0f, 16f), 0f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-LOBBY-EAST", "Lobby", new Vector3(9f, 0f, 16f), 0f, LevelDoorMetadata.DoorLockType.Unlocked);

        // Hiding & Searchable spots
        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-LOBBY-01", new Vector3(-11.1f, 0f, 11.2f), -90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-LOBBY-01", "Lobby", new Vector3(3.8f, 0f, 12.6f), 0f);

        // Lobby Scanner (camera variant)
        PlaceCamera(camerasRoot, "Prefab_LobbyScanner", "CAM-LOBBY-SCAN", "Lobby", true, new Vector3(0f, 3.85f, 15.55f), 180f, 52f, 0.52f, 0f);

        // Lobby Patrol Route
        CreatePatrolRoute(patrolRoot, "PATROL-LOBBY", "Lobby", true, 2.2f, new[]
        {
            new Vector3(-7.5f, 0f, 12.2f),
            new Vector3(-7.5f, 0f, 4.5f),
            new Vector3(7.5f, 0f, 4.5f),
            new Vector3(7.5f, 0f, 12.2f)
        });

        // Cold Corporate Lobby lighting
        Color coldBlue = new Color(0.80f, 0.90f, 1f);
        PlaceCeilingLight(lightingRoot, "Lobby_Light_NW", new Vector3(-6.5f, h - 0.1f, 12f), coldBlue, 2.4f, 16f, "Emissive_LobbyLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "Lobby_Light_NE", new Vector3(6.5f, h - 0.1f, 12f), coldBlue, 2.4f, 16f, "Emissive_LobbyLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "Lobby_Light_SW", new Vector3(-6.5f, h - 0.1f, 4.8f), coldBlue, 2.2f, 15f, "Emissive_LobbyLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "Lobby_Light_SE", new Vector3(6.5f, h - 0.1f, 4.8f), coldBlue, 2.2f, 15f, "Emissive_LobbyLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "Lobby_Light_Center", new Vector3(0f, h - 0.1f, 8.6f), new Color(0.88f, 0.94f, 1f), 3.0f, 18f, "Emissive_LobbyLight", flicker: false);
        CreateReflectionProbe(lightingRoot, "Probe_Lobby", new Vector3(0f, 2.2f, 8f), new Vector3(24f, 5f, 16f));

        // Spawn marker
        GameObject spawn = new GameObject("Player Spawn");
        spawn.transform.SetParent(z, false);
        spawn.transform.position = new Vector3(0f, 0f, 2.4f);
    }

    // ZONE 2: CORRIDORS (x: -12..12, z: 16..34, y: 0, h: 3.8) - Dim moody
    private static void BuildCorridors(
        Transform zonesRoot, Transform doorsRoot, Transform hideRoot,
        Transform searchRoot, Transform patrolRoot, Transform camerasRoot, Transform lightingRoot)
    {
        Transform z = CreateZone(zonesRoot, "Zone_02_Corridors", LevelZoneMarker.ZoneType.Corridors, "Main Corridors",
            new Bounds(new Vector3(0f, 1.9f, 25f), new Vector3(24f, 3.8f, 18f)));
        const float h = 3.8f;

        CreateFloor(z, "Corridors_Floor", new Vector3(0f, -0.1f, 25f), new Vector3(24f, 0.2f, 18f), "Floor_Corridor");
        CreateCeiling(z, "Corridors_Ceiling", new Vector3(0f, h + 0.1f, 25f), new Vector3(24f, 0.2f, 18f), "Ceiling_Dark");

        // West & East perimeter walls with doorway openings into Office Wings (z=25)
        BuildWallWithOpeningsZ(z, "Corr_Wall_West", -12f, 16f, 34f, 0f, h, "Wall_Corridor", new Opening(25f, 2.0f, 2.5f));
        BuildWallWithOpeningsZ(z, "Corr_Wall_East", 12f, 16f, 34f, 0f, h, "Wall_Corridor", new Opening(25f, 2.0f, 2.5f));

        // Interior divider walls creating West, Central, and East corridors
        BuildWallWithOpeningsZ(z, "Corr_Divider_W", -4.5f, 16f, 34f, 0f, h, "Wall_Corridor",
            new Opening(20.5f, 2.0f, 2.5f), new Opening(29.5f, 2.0f, 2.5f));
        BuildWallWithOpeningsZ(z, "Corr_Divider_E", 4.5f, 16f, 34f, 0f, h, "Wall_Corridor",
            new Opening(20.5f, 2.0f, 2.5f), new Opening(29.5f, 2.0f, 2.5f));

        // Cover pillars inside the central hall
        CreateStaticPart(z, "Corr_Pillar_W", PrimitiveType.Cube, new Vector3(-2.3f, h * 0.5f, 25f), new Vector3(0.75f, h, 0.75f), "Wall_Corridor");
        CreateStaticPart(z, "Corr_Pillar_E", PrimitiveType.Cube, new Vector3(2.3f, h * 0.5f, 25f), new Vector3(0.75f, h, 0.75f), "Wall_Corridor");

        // North wall (z=34) with wide stair opening (x=-2.2..2.2, full height) into Restricted Floor
        BuildWallWithOpeningsX(z, "Corr_Wall_North", -12f, 12f, 34f, 0f, h, "Wall_Corridor",
            new Opening(0f, 4.4f, h));

        // Side stair enclosure walls + ceiling covering stairs (z=34..38)
        BuildWall(z, "Stair_Wall_West", new Vector3(-2.4f, 2.78f, 36f), new Vector3(WallThickness, 5.56f, 4.4f), "Wall_Restricted");
        BuildWall(z, "Stair_Wall_East", new Vector3(2.4f, 2.78f, 36f), new Vector3(WallThickness, 5.56f, 4.4f), "Wall_Restricted");
        CreateCeiling(z, "Stair_Ceiling", new Vector3(0f, 5.66f, 36f), new Vector3(5.2f, 0.2f, 4.4f), "Ceiling_Dark");

        // Central Grand Staircase (8 steps × 0.22m rise = 1.76m Restricted Floor elevation)
        const int stepCount = 8;
        const float rise = RestrictedFloorY / stepCount; // 0.22m (under Player stepOffset 0.30m)
        const float tread = 0.50f;
        for (int i = 0; i < stepCount; i++)
        {
            float stepHeight = (i + 1) * rise;
            float zPos = 34.25f + i * tread;
            CreateStaticPart(z, $"Stair_Step_{i + 1}", PrimitiveType.Cube,
                new Vector3(0f, stepHeight * 0.5f, zPos),
                new Vector3(4.4f, stepHeight, tread),
                "Floor_Restricted");
            GameObject strip = CreateStaticPart(z, $"Stair_LED_{i + 1}", PrimitiveType.Cube,
                new Vector3(0f, stepHeight + 0.01f, zPos - tread * 0.45f),
                new Vector3(4.1f, 0.02f, 0.05f),
                "Emissive_RestrictedStrip", removeCollider: true);
            trackedEmissives.Add(strip.GetComponent<Renderer>());
        }

        // Doors connecting dividers & Office Wings
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-CORR-W1", "Corridors", new Vector3(-4.5f, 0f, 20.5f), 90f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-CORR-W2", "Corridors", new Vector3(-4.5f, 0f, 29.5f), 90f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-CORR-E1", "Corridors", new Vector3(4.5f, 0f, 20.5f), 90f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-CORR-E2", "Corridors", new Vector3(4.5f, 0f, 29.5f), 90f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-OFFICE-W", "Corridors", new Vector3(-12f, 0f, 25f), 90f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-OFFICE-E", "Corridors", new Vector3(12f, 0f, 25f), 90f, LevelDoorMetadata.DoorLockType.Unlocked);

        // Hiding & Searchable spots
        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-CORR-01", new Vector3(-3.65f, 0f, 17.6f), -90f);
        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-CORR-02", new Vector3(11.1f, 0f, 32.0f), 90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-CORR-01", "Corridors", new Vector3(-11.1f, 0f, 19.2f), -90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-CORR-02", "Corridors", new Vector3(5.6f, 0f, 24.8f), -90f);

        // Security Cameras & Alarm Beacons
        PlaceCamera(camerasRoot, "Prefab_CameraMount", "CAM-CORR-N", "Corridors", false, new Vector3(0f, 3.25f, 33.4f), 180f, 40f, 0.42f, 0.4f);
        PlaceCamera(camerasRoot, "Prefab_CameraMount", "CAM-CORR-W", "Corridors", false, new Vector3(-11.4f, 3.25f, 33.2f), 135f, 36f, 0.38f, 1.3f);
        PlaceAlarmBeacon(lightingRoot, "BEACON-CORR-C", new Vector3(0f, h - 0.12f, 22f));
        PlaceAlarmBeacon(lightingRoot, "BEACON-CORR-W", new Vector3(-8.2f, h - 0.12f, 29.5f));

        // Patrol route
        CreatePatrolRoute(patrolRoot, "PATROL-CORRIDORS", "Corridors", true, 1.8f, new[]
        {
            new Vector3(0f, 0f, 19.0f),
            new Vector3(0f, 0f, 31.2f),
            new Vector3(8.2f, 0f, 31.2f),
            new Vector3(8.2f, 0f, 19.0f)
        });

        // Dim moody corridor lighting (with 2 flickering fluorescent lights!)
        Color dimCool = new Color(0.60f, 0.70f, 0.84f);
        PlaceCeilingLight(lightingRoot, "Corr_Light_C1", new Vector3(0f, h - 0.1f, 20.5f), dimCool, 1.45f, 11f, "Emissive_CorridorLight", flicker: true);
        PlaceCeilingLight(lightingRoot, "Corr_Light_C2", new Vector3(0f, h - 0.1f, 30.0f), dimCool, 1.55f, 11f, "Emissive_CorridorLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "Corr_Light_W", new Vector3(-8.2f, h - 0.1f, 25.0f), dimCool, 1.25f, 11f, "Emissive_CorridorLight", flicker: true);
        PlaceCeilingLight(lightingRoot, "Corr_Light_E", new Vector3(8.2f, h - 0.1f, 25.0f), dimCool, 1.35f, 11f, "Emissive_CorridorLight", flicker: false);
        CreateReflectionProbe(lightingRoot, "Probe_Corridors", new Vector3(0f, 1.8f, 25f), new Vector3(24f, 4f, 18f));
    }

    // ZONE 3: OFFICE WINGS (West: -26..-12, East: 12..26, z: 16..34)
    private static void BuildOfficeWings(
        Transform zonesRoot, Transform doorsRoot, Transform hideRoot,
        Transform searchRoot, Transform patrolRoot, Transform camerasRoot, Transform lightingRoot)
    {
        Transform z = CreateZone(zonesRoot, "Zone_03_OfficeWing", LevelZoneMarker.ZoneType.OfficeWing, "Office Wing",
            new Bounds(new Vector3(0f, 1.9f, 25f), new Vector3(52f, 3.8f, 18f)));
        const float h = 3.8f;

        // WEST OFFICE WING (-26..-12, 16..34)
        CreateFloor(z, "OfficeW_Floor", new Vector3(-19f, -0.1f, 25f), new Vector3(14f, 0.2f, 18f), "Floor_Office");
        CreateCeiling(z, "OfficeW_Ceiling", new Vector3(-19f, h + 0.1f, 25f), new Vector3(14f, 0.2f, 18f), "Ceiling_Dark");
        BuildWall(z, "OfficeW_Wall_West", new Vector3(-26f, h * 0.5f, 25f), new Vector3(WallThickness, h, 18f), "Wall_Office");
        BuildWall(z, "OfficeW_Wall_South", new Vector3(-19f, h * 0.5f, 16f), new Vector3(14f, h, WallThickness), "Wall_Office");
        BuildWall(z, "OfficeW_Wall_North", new Vector3(-19f, h * 0.5f, 34f), new Vector3(14f, h, WallThickness), "Wall_Office");

        // Cubicle low privacy dividers + desks
        CreateStaticPart(z, "OfficeW_Cubicle_1", PrimitiveType.Cube, new Vector3(-18.5f, 0.75f, 21.5f), new Vector3(4.5f, 1.5f, 0.18f), "Wall_Office");
        CreateStaticPart(z, "OfficeW_Cubicle_2", PrimitiveType.Cube, new Vector3(-18.5f, 0.75f, 28.5f), new Vector3(4.5f, 1.5f, 0.18f), "Wall_Office");
        PlacePrefab(z, "Prefab_OfficeDesk", "OfficeW_Desk_1", new Vector3(-17.8f, 0f, 20.4f), 0f);
        PlacePrefab(z, "Prefab_OfficeDesk", "OfficeW_Desk_2", new Vector3(-20.4f, 0f, 20.4f), 0f);
        PlacePrefab(z, "Prefab_OfficeDesk", "OfficeW_Desk_3", new Vector3(-17.8f, 0f, 29.6f), 180f);
        PlacePrefab(z, "Prefab_OfficeDesk", "OfficeW_Desk_4", new Vector3(-20.4f, 0f, 29.6f), 180f);
        PlacePrefab(z, "Prefab_LobbySofa", "OfficeW_BreakSofa", new Vector3(-24.2f, 0f, 25f), -90f);
        PlacePrefab(z, "Prefab_PottedPlant", "OfficeW_Plant", new Vector3(-13.8f, 0f, 17.6f), 0f);

        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-OFFW-01", new Vector3(-24.9f, 0f, 18.2f), -90f);
        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-OFFW-02", new Vector3(-24.9f, 0f, 31.8f), -90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-OFFW-01", "Office Wing West", new Vector3(-22.5f, 0f, 17.2f), 180f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-OFFW-02", "Office Wing West", new Vector3(-22.5f, 0f, 32.8f), 0f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-OFFW-03", "Office Wing West", new Vector3(-13.4f, 0f, 31.5f), 90f);
        PlaceCamera(camerasRoot, "Prefab_CameraMount", "CAM-OFFW-01", "Office Wing West", false, new Vector3(-25.4f, 3.25f, 25f), 90f, 40f, 0.36f, 0.8f);
        CreatePatrolRoute(patrolRoot, "PATROL-OFFICE-W", "Office Wing West", true, 2.0f, new[]
        {
            new Vector3(-14.8f, 0f, 25.0f),
            new Vector3(-14.8f, 0f, 18.4f),
            new Vector3(-22.8f, 0f, 25.0f),
            new Vector3(-14.8f, 0f, 31.6f)
        });

        // EAST OFFICE WING (12..26, 16..34)
        CreateFloor(z, "OfficeE_Floor", new Vector3(19f, -0.1f, 25f), new Vector3(14f, 0.2f, 18f), "Floor_Office");
        CreateCeiling(z, "OfficeE_Ceiling", new Vector3(19f, h + 0.1f, 25f), new Vector3(14f, 0.2f, 18f), "Ceiling_Dark");
        BuildWall(z, "OfficeE_Wall_East", new Vector3(26f, h * 0.5f, 25f), new Vector3(WallThickness, h, 18f), "Wall_Office");
        BuildWall(z, "OfficeE_Wall_South", new Vector3(19f, h * 0.5f, 16f), new Vector3(14f, h, WallThickness), "Wall_Office");
        BuildWall(z, "OfficeE_Wall_North", new Vector3(19f, h * 0.5f, 34f), new Vector3(14f, h, WallThickness), "Wall_Office");

        // Conference table + desks
        CreateStaticPart(z, "OfficeE_ConfTable_Top", PrimitiveType.Cube, new Vector3(19f, 0.78f, 25f), new Vector3(4.6f, 0.10f, 2.0f), "Wood_Walnut");
        CreateStaticPart(z, "OfficeE_ConfTable_LegL", PrimitiveType.Cube, new Vector3(17.4f, 0.38f, 25f), new Vector3(0.35f, 0.76f, 1.2f), "Metal_Dark");
        CreateStaticPart(z, "OfficeE_ConfTable_LegR", PrimitiveType.Cube, new Vector3(20.6f, 0.38f, 25f), new Vector3(0.35f, 0.76f, 1.2f), "Metal_Dark");
        PlacePrefab(z, "Prefab_OfficeDesk", "OfficeE_Desk_1", new Vector3(19f, 0f, 18.8f), 0f);
        PlacePrefab(z, "Prefab_OfficeDesk", "OfficeE_Desk_2", new Vector3(19f, 0f, 31.2f), 180f);
        PlacePrefab(z, "Prefab_OfficeDesk", "OfficeE_Desk_3", new Vector3(23.5f, 0f, 19.8f), 90f);
        PlacePrefab(z, "Prefab_PottedPlant", "OfficeE_Plant", new Vector3(13.8f, 0f, 32.4f), 0f);

        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-OFFE-01", new Vector3(24.9f, 0f, 31.6f), 90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-OFFE-01", "Office Wing East", new Vector3(24.4f, 0f, 17.5f), 180f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-OFFE-02", "Office Wing East", new Vector3(24.4f, 0f, 25.0f), 90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-OFFE-03", "Office Wing East", new Vector3(13.4f, 0f, 18.4f), -90f);
        PlaceCamera(camerasRoot, "Prefab_CameraMount", "CAM-OFFE-01", "Office Wing East", false, new Vector3(25.4f, 3.25f, 25f), -90f, 40f, 0.38f, 2.0f);
        CreatePatrolRoute(patrolRoot, "PATROL-OFFICE-E", "Office Wing East", true, 2.2f, new[]
        {
            new Vector3(14.8f, 0f, 21.5f),
            new Vector3(22.8f, 0f, 21.5f),
            new Vector3(22.8f, 0f, 28.5f),
            new Vector3(14.8f, 0f, 28.5f)
        });

        // Warm task-pool office lighting
        Color warmOffice = new Color(1f, 0.86f, 0.66f);
        PlaceCeilingLight(lightingRoot, "OfficeW_Light_S", new Vector3(-19f, h - 0.1f, 20.5f), warmOffice, 2.1f, 14f, "Emissive_OfficeLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "OfficeW_Light_N", new Vector3(-19f, h - 0.1f, 29.5f), warmOffice, 2.0f, 14f, "Emissive_OfficeLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "OfficeE_Light_C", new Vector3(19f, h - 0.1f, 25.0f), warmOffice, 2.2f, 15f, "Emissive_OfficeLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "OfficeE_Light_N", new Vector3(19f, h - 0.1f, 31.0f), warmOffice, 1.8f, 12f, "Emissive_OfficeLight", flicker: false);
        CreateReflectionProbe(lightingRoot, "Probe_OfficeW", new Vector3(-19f, 1.8f, 25f), new Vector3(14f, 4f, 18f));
        CreateReflectionProbe(lightingRoot, "Probe_OfficeE", new Vector3(19f, 1.8f, 25f), new Vector3(14f, 4f, 18f));
    }

    // ZONE 4: RESTRICTED FLOOR (x: -14..14, z: 38..56, y: 1.76, h: 3.8)
    private static void BuildRestrictedFloor(
        Transform zonesRoot, Transform doorsRoot, Transform hideRoot,
        Transform searchRoot, Transform patrolRoot, Transform camerasRoot, Transform lightingRoot)
    {
        float y = RestrictedFloorY;
        const float h = 3.8f;
        Transform z = CreateZone(zonesRoot, "Zone_04_RestrictedFloor", LevelZoneMarker.ZoneType.RestrictedFloor, "Restricted Floor",
            new Bounds(new Vector3(0f, y + h * 0.5f, 47f), new Vector3(28f, h, 18f)));

        CreateFloor(z, "Restricted_Floor", new Vector3(0f, y - 0.1f, 47f), new Vector3(28f, 0.2f, 18f), "Floor_Restricted");
        CreateCeiling(z, "Restricted_Ceiling", new Vector3(0f, y + h + 0.1f, 47f), new Vector3(28f, 0.2f, 18f), "Ceiling_Dark");

        // Perimeter walls with central stair entrance (South) & Final Corridor door (North)
        BuildWallWithOpeningsX(z, "Restr_Wall_South", -14f, 14f, 38f, y, h, "Wall_Restricted", new Opening(0f, 4.4f, h));
        BuildWallWithOpeningsX(z, "Restr_Wall_North", -14f, 14f, 56f, y, h, "Wall_Restricted", new Opening(0f, 2.0f, 2.5f));
        BuildWall(z, "Restr_Wall_West", new Vector3(-14f, y + h * 0.5f, 47f), new Vector3(WallThickness, h, 18f), "Wall_Restricted");
        BuildWall(z, "Restr_Wall_East", new Vector3(14f, y + h * 0.5f, 47f), new Vector3(WallThickness, h, 18f), "Wall_Restricted");

        // Interior room dividers: West = Security Control Room, Center = Server Vault, East = Executive Safe Room
        BuildWallWithOpeningsZ(z, "Restr_Div_West", -5.2f, 38f, 56f, y, h, "Wall_Restricted", new Opening(44.5f, 2.0f, 2.5f));
        BuildWallWithOpeningsZ(z, "Restr_Div_East", 5.2f, 38f, 56f, y, h, "Wall_Restricted", new Opening(46.5f, 2.0f, 2.5f));

        // Server Vault racks (animated blinking LEDs)
        for (int i = 0; i < 3; i++)
        {
            float rz = 42.5f + i * 3.1f;
            PlacePrefab(z, "Prefab_ServerRack", $"Server_Rack_W{i + 1}", new Vector3(-3.3f, y, rz), -90f);
            PlacePrefab(z, "Prefab_ServerRack", $"Server_Rack_E{i + 1}", new Vector3(3.3f, y, rz), 90f);
        }

        // Security Control Room (West) - Security Panel (4s hold to disable cameras)
        PlacePrefab(searchRoot, "Prefab_SecurityPanel", "SECURITY-PANEL", new Vector3(-10.5f, y, 47.0f), -90f);
        PlacePrefab(z, "Prefab_OfficeDesk", "Security_Desk", new Vector3(-9.6f, y, 52.0f), 180f);

        // Server Vault Objective - Target File Pedestal
        PlacePrefab(searchRoot, "Prefab_TargetFilePedestal", "TARGET-FILE", new Vector3(0f, y, 52.2f), 0f);

        // Executive Safe Room (East) - Safe
        PlacePrefab(searchRoot, "Prefab_ExecutiveSafe", "SAFE-MAIN", new Vector3(11.8f, y, 47.0f), 90f);
        PlacePrefab(z, "Prefab_PottedPlant", "SafeRoom_Plant", new Vector3(12.2f, y, 54.0f), 0f);

        // Doors (Keycard-locked Safe Room, Lockdown-locked Final Corridor entry)
        PlaceDoor(doorsRoot, "Prefab_Door_Standard", "DOOR-SEC-ROOM", "Restricted Floor", new Vector3(-5.2f, y, 44.5f), 90f, LevelDoorMetadata.DoorLockType.Unlocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Keycard", "DOOR-SAFE-ROOM", "Restricted Floor", new Vector3(5.2f, y, 46.5f), 90f, LevelDoorMetadata.DoorLockType.KeycardLocked);
        PlaceDoor(doorsRoot, "Prefab_Door_Keycard", "DOOR-FINAL-ENTRY", "Restricted Floor", new Vector3(0f, y, 56f), 0f, LevelDoorMetadata.DoorLockType.LockdownLocked);

        // Hiding & Searchable spots
        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-RESTR-01", new Vector3(-12.9f, y, 53.6f), -90f);
        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-RESTR-02", new Vector3(12.9f, y, 40.4f), 90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-RESTR-01", "Restricted Floor", new Vector3(-12.6f, y, 40.2f), -90f);
        PlaceSearchableCabinet(searchRoot, "SEARCH-RESTR-02", "Restricted Floor", new Vector3(12.6f, y, 52.6f), 90f);

        // Security Cameras & Alarm Beacons
        PlaceCamera(camerasRoot, "Prefab_CameraMount", "CAM-RESTR-S", "Restricted Floor", false, new Vector3(-4.6f, y + 3.2f, 38.8f), 35f, 36f, 0.45f, 0.2f);
        PlaceCamera(camerasRoot, "Prefab_CameraMount", "CAM-RESTR-N", "Restricted Floor", false, new Vector3(4.6f, y + 3.2f, 55.2f), -145f, 36f, 0.45f, 1.8f);
        PlaceAlarmBeacon(lightingRoot, "BEACON-RESTR-VAULT", new Vector3(0f, y + h - 0.12f, 45.5f));
        PlaceAlarmBeacon(lightingRoot, "BEACON-RESTR-SEC", new Vector3(-9.5f, y + h - 0.12f, 47.0f));

        // Restricted floor patrol route
        CreatePatrolRoute(patrolRoot, "PATROL-RESTRICTED", "Restricted Floor", true, 2.0f, new[]
        {
            new Vector3(0f, y, 40.2f),
            new Vector3(0f, y, 49.5f),
            new Vector3(-7.6f, y, 44.5f),
            new Vector3(0f, y, 44.5f)
        });

        // High-security teal + amber spotlight mood
        Color teal = new Color(0.32f, 0.88f, 0.80f);
        PlaceCeilingLight(lightingRoot, "Restr_Light_VaultS", new Vector3(0f, y + h - 0.1f, 42.5f), teal, 1.9f, 13f, "Emissive_RestrictedStrip", flicker: false);
        PlaceCeilingLight(lightingRoot, "Restr_Light_VaultN", new Vector3(0f, y + h - 0.1f, 50.8f), new Color(1f, 0.86f, 0.56f), 2.5f, 11f, "Emissive_OfficeLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "Restr_Light_Sec", new Vector3(-9.8f, y + h - 0.1f, 47.0f), new Color(0.55f, 0.82f, 1f), 1.9f, 13f, "Emissive_LobbyLight", flicker: false);
        PlaceCeilingLight(lightingRoot, "Restr_Light_Safe", new Vector3(9.8f, y + h - 0.1f, 47.0f), new Color(1f, 0.80f, 0.44f), 2.3f, 12f, "Emissive_OfficeLight", flicker: false);
        CreateReflectionProbe(lightingRoot, "Probe_Restricted", new Vector3(0f, y + 1.8f, 47f), new Vector3(28f, 4.5f, 18f));
    }

    // ZONE 5: FINAL CORRIDOR (x: -4.5..4.5, z: 56..72, y: 1.76, h: 3.6)
    private static void BuildFinalCorridor(
        Transform zonesRoot, Transform doorsRoot, Transform hideRoot,
        Transform camerasRoot, Transform lightingRoot)
    {
        float y = RestrictedFloorY;
        const float h = 3.6f;
        Transform z = CreateZone(zonesRoot, "Zone_05_FinalCorridor", LevelZoneMarker.ZoneType.FinalCorridor, "Final Corridor",
            new Bounds(new Vector3(0f, y + h * 0.5f, 64f), new Vector3(9f, h, 16f)));

        CreateFloor(z, "Final_Floor", new Vector3(0f, y - 0.1f, 64f), new Vector3(9f, 0.2f, 16f), "Floor_Final");
        CreateCeiling(z, "Final_Ceiling", new Vector3(0f, y + h + 0.1f, 64f), new Vector3(9f, 0.2f, 16f), "Ceiling_Dark");

        BuildWall(z, "Final_Wall_West", new Vector3(-4.5f, y + h * 0.5f, 64f), new Vector3(WallThickness, h, 16f), "Wall_Final");
        BuildWall(z, "Final_Wall_East", new Vector3(4.5f, y + h * 0.5f, 64f), new Vector3(WallThickness, h, 16f), "Wall_Final");
        BuildWallWithOpeningsX(z, "Final_Wall_North", -4.5f, 4.5f, 72f, y, h, "Wall_Final", new Opening(0f, 2.0f, 2.5f));

        // Structural steel ribs for stealth cover & dramatic shadows
        for (int i = 0; i < 3; i++)
        {
            float rz = 60f + i * 4f;
            CreateStaticPart(z, $"Final_Rib_W{i + 1}", PrimitiveType.Cube, new Vector3(-3.3f, y + h * 0.5f, rz), new Vector3(1.1f, h, 0.65f), "Metal_Dark");
            CreateStaticPart(z, $"Final_Rib_E{i + 1}", PrimitiveType.Cube, new Vector3(3.3f, y + h * 0.5f, rz), new Vector3(1.1f, h, 0.65f), "Metal_Dark");
            GameObject strip = CreateStaticPart(z, $"Final_Strip_{i + 1}", PrimitiveType.Cube, new Vector3(0f, y + 0.02f, rz), new Vector3(6.0f, 0.03f, 0.08f), "Emissive_RestrictedStrip", removeCollider: true);
            trackedEmissives.Add(strip.GetComponent<Renderer>());
        }

        PlaceDoor(doorsRoot, "Prefab_Door_Emergency", "DOOR-EXIT", "Final Corridor", new Vector3(0f, y, 72f), 0f, LevelDoorMetadata.DoorLockType.EmergencyLocked);
        PlacePrefab(hideRoot, "Prefab_HidingLocker", "HIDE-FINAL-01", new Vector3(-3.65f, y, 66.0f), -90f);
        PlaceCamera(camerasRoot, "Prefab_CameraMount", "CAM-FINAL-01", "Final Corridor", false, new Vector3(3.9f, y + 3.05f, 71.1f), -160f, 34f, 0.50f, 0.6f);
        PlaceAlarmBeacon(lightingRoot, "BEACON-FINAL", new Vector3(0f, y + h - 0.12f, 64f));

        // Dramatic low-key corridor lighting (one flickering)
        PlaceCeilingLight(lightingRoot, "Final_Light_S", new Vector3(0f, y + h - 0.1f, 59.5f), new Color(0.55f, 0.66f, 0.80f), 1.4f, 10f, "Emissive_CorridorLight", flicker: true);
        PlaceCeilingLight(lightingRoot, "Final_Light_N", new Vector3(0f, y + h - 0.1f, 68.5f), new Color(0.32f, 0.90f, 0.56f), 1.7f, 11f, "Emissive_ExitGreen", flicker: false);

        // Overhead EXIT sign visible down the Final Corridor
        PlacePrefab(z, "Prefab_ExitSign", "Exit_Sign_Corridor", new Vector3(0f, y + 2.95f, 71.65f), 0f);
    }

    // ZONE 6: EXIT / EXTRACTION BAY (x: -7..7, z: 72..82, y: 1.76, h: 4.0)
    private static void BuildExitZone(Transform zonesRoot, Transform searchRoot, Transform lightingRoot)
    {
        float y = RestrictedFloorY;
        const float h = 4.0f;
        Transform z = CreateZone(zonesRoot, "Zone_06_Exit", LevelZoneMarker.ZoneType.Exit, "Extraction Bay (Exit)",
            new Bounds(new Vector3(0f, y + h * 0.5f, 77f), new Vector3(14f, h, 10f)));

        CreateFloor(z, "Exit_Floor", new Vector3(0f, y - 0.1f, 77f), new Vector3(14f, 0.2f, 10f), "Floor_Exit");
        CreateCeiling(z, "Exit_Ceiling", new Vector3(0f, y + h + 0.1f, 77f), new Vector3(14f, 0.2f, 10f), "Ceiling_Dark");

        BuildWall(z, "Exit_Wall_West", new Vector3(-7f, y + h * 0.5f, 77f), new Vector3(WallThickness, h, 10f), "Wall_Exit");
        BuildWall(z, "Exit_Wall_East", new Vector3(7f, y + h * 0.5f, 77f), new Vector3(WallThickness, h, 10f), "Wall_Exit");
        BuildWall(z, "Exit_Wall_North", new Vector3(0f, y + h * 0.5f, 82f), new Vector3(14f, h, WallThickness), "Wall_Exit");

        // Extraction roll-up shutter visual + illuminated EXIT sign
        CreateStaticPart(z, "Exit_Shutter", PrimitiveType.Cube, new Vector3(0f, y + 1.7f, 81.7f), new Vector3(6.2f, 3.4f, 0.16f), "Metal_Steel");
        PlacePrefab(z, "Prefab_ExitSign", "Exit_Sign_Bay", new Vector3(0f, y + 3.45f, 81.4f), 0f);
        PlacePrefab(z, "Prefab_PottedPlant", "Exit_Plant_W", new Vector3(-5.2f, y, 79.8f), 0f);
        PlacePrefab(z, "Prefab_PottedPlant", "Exit_Plant_E", new Vector3(5.2f, y, 79.8f), 0f);

        // Extraction Zone floor pad marker
        GameObject pad = new GameObject("EXTRACTION-ZONE");
        pad.transform.SetParent(searchRoot, false);
        pad.transform.position = new Vector3(0f, y, 77.5f);
        BoxCollider trigger = pad.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.2f, 0f);
        trigger.size = new Vector3(4.2f, 2.4f, 4.2f);
        LevelPrefabFactory.MakePart(pad.transform, "Pad_Border", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(4.4f, 0.03f, 4.4f), "Emissive_ExitGreen", true);
        LevelPrefabFactory.MakePart(pad.transform, "Pad_Inner", PrimitiveType.Cube, new Vector3(0f, 0.035f, 0f), new Vector3(3.8f, 0.03f, 3.8f), "Floor_Exit", true);
        SearchableSpotMarker marker = pad.AddComponent<SearchableSpotMarker>();
        marker.Configure("EXTRACTION-ZONE", "Exit", SearchableSpotMarker.AnchorCategory.ExtractionZone, pad.transform);

        // Crisp emerald extraction lighting
        Color exitGreen = new Color(0.24f, 1f, 0.56f);
        PlaceCeilingLight(lightingRoot, "Exit_Light_Center", new Vector3(0f, y + h - 0.1f, 77.5f), exitGreen, 3.2f, 16f, "Emissive_ExitGreen", flicker: false);
        CreateReflectionProbe(lightingRoot, "Probe_Exit", new Vector3(0f, y + 1.8f, 77f), new Vector3(14f, 4.5f, 10f));
    }

    // INTEGRATION: EXISTING PLAYER PREFAB
    private static void IntegratePlayer(Transform levelRoot)
    {
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (playerPrefab == null)
        {
            Debug.LogWarning($"[Level] Could not find {PlayerPrefabPath}. Skipping player prefab integration.");
            return;
        }

        GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, levelRoot);
        playerInstance.name = "Player";
        playerInstance.transform.position = new Vector3(0f, 0f, 2.4f);
        playerInstance.transform.rotation = Quaternion.identity;

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(levelRoot, false);
        camGo.transform.position = new Vector3(0f, 2.2f, -2.1f);
        camGo.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.15f;
        cam.farClipPlane = 200f;
        camGo.AddComponent<AudioListener>();

        ThirdPersonPlayerController controller = playerInstance.GetComponent<ThirdPersonPlayerController>();
        if (controller != null)
        {
            SerializedObject so = new SerializedObject(controller);
            SerializedProperty camTransformProp = so.FindProperty("cameraTransform");
            if (camTransformProp != null)
            {
                camTransformProp.objectReferenceValue = camGo.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    // GEOMETRY & PLACEMENT HELPERS
    private static GameObject CreateGroup(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static Transform CreateZone(Transform parent, string name, LevelZoneMarker.ZoneType type, string displayName, Bounds bounds)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        LevelZoneMarker marker = go.AddComponent<LevelZoneMarker>();
        marker.Configure(type, displayName, bounds);
        return go.transform;
    }

    private static GameObject CreateStaticPart(
        Transform parent, string name, PrimitiveType type,
        Vector3 pos, Vector3 scale, string materialName,
        bool isStatic = true, bool removeCollider = false)
    {
        GameObject go = LevelPrefabFactory.MakePart(parent, name, type, pos, scale, materialName, removeCollider);
        if (isStatic)
        {
            GameObjectUtility.SetStaticEditorFlags(go, StaticArchFlags);
        }
        return go;
    }

    private static void CreateFloor(Transform parent, string name, Vector3 pos, Vector3 scale, string mat)
    {
        CreateStaticPart(parent, name, PrimitiveType.Cube, pos, scale, mat, isStatic: true);
    }

    private static void CreateCeiling(Transform parent, string name, Vector3 pos, Vector3 scale, string mat)
    {
        CreateStaticPart(parent, name, PrimitiveType.Cube, pos, scale, mat, isStatic: true);
    }

    private static void BuildWall(Transform parent, string name, Vector3 pos, Vector3 scale, string mat, bool isStatic = true)
    {
        CreateStaticPart(parent, name, PrimitiveType.Cube, pos, scale, mat, isStatic: isStatic);
    }

    private static void BuildWallWithOpeningsX(
        Transform parent, string baseName, float minX, float maxX, float z, float baseY, float wallHeight, string mat, params Opening[] openings)
    {
        System.Array.Sort(openings, (a, b) => a.center.CompareTo(b.center));
        float cursor = minX;
        for (int i = 0; i < openings.Length; i++)
        {
            Opening op = openings[i];
            float opLeft = op.center - op.width * 0.5f;
            float opRight = op.center + op.width * 0.5f;
            if (opLeft > cursor + 0.05f)
            {
                float w = opLeft - cursor;
                BuildWall(parent, $"{baseName}_Seg_{i}", new Vector3(cursor + w * 0.5f, baseY + wallHeight * 0.5f, z), new Vector3(w, wallHeight, WallThickness), mat);
            }
            if (op.height < wallHeight - 0.05f)
            {
                float headerH = wallHeight - op.height;
                BuildWall(parent, $"{baseName}_Header_{i}", new Vector3(op.center, baseY + op.height + headerH * 0.5f, z), new Vector3(op.width, headerH, WallThickness), mat);
            }
            cursor = opRight;
        }
        if (cursor < maxX - 0.05f)
        {
            float w = maxX - cursor;
            BuildWall(parent, $"{baseName}_End", new Vector3(cursor + w * 0.5f, baseY + wallHeight * 0.5f, z), new Vector3(w, wallHeight, WallThickness), mat);
        }
    }

    private static void BuildWallWithOpeningsZ(
        Transform parent, string baseName, float x, float minZ, float maxZ, float baseY, float wallHeight, string mat, params Opening[] openings)
    {
        System.Array.Sort(openings, (a, b) => a.center.CompareTo(b.center));
        float cursor = minZ;
        for (int i = 0; i < openings.Length; i++)
        {
            Opening op = openings[i];
            float opLow = op.center - op.width * 0.5f;
            float opHigh = op.center + op.width * 0.5f;
            if (opLow > cursor + 0.05f)
            {
                float d = opLow - cursor;
                BuildWall(parent, $"{baseName}_Seg_{i}", new Vector3(x, baseY + wallHeight * 0.5f, cursor + d * 0.5f), new Vector3(WallThickness, wallHeight, d), mat);
            }
            if (op.height < wallHeight - 0.05f)
            {
                float headerH = wallHeight - op.height;
                BuildWall(parent, $"{baseName}_Header_{i}", new Vector3(x, baseY + op.height + headerH * 0.5f, op.center), new Vector3(WallThickness, headerH, op.width), mat);
            }
            cursor = opHigh;
        }
        if (cursor < maxZ - 0.05f)
        {
            float d = maxZ - cursor;
            BuildWall(parent, $"{baseName}_End", new Vector3(x, baseY + wallHeight * 0.5f, cursor + d * 0.5f), new Vector3(WallThickness, wallHeight, d), mat);
        }
    }

    private static GameObject PlacePrefab(Transform parent, string prefabName, string instanceName, Vector3 pos, float yaw)
    {
        GameObject prefab = LevelPrefabFactory.LoadPrefab(prefabName);
        if (prefab == null)
        {
            Debug.LogWarning($"[Level] Missing prefab: {prefabName}");
            return null;
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = instanceName;
        instance.transform.position = pos;
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        return instance;
    }

    private static void PlaceDoor(
        Transform parent, string prefabName, string doorId, string zoneName,
        Vector3 pos, float yaw, LevelDoorMetadata.DoorLockType lockType)
    {
        GameObject door = PlacePrefab(parent, prefabName, doorId, pos, yaw);
        if (door == null) return;
        LevelDoorMetadata meta = door.GetComponentInChildren<LevelDoorMetadata>();
        if (meta != null)
        {
            SerializedObject so = new SerializedObject(meta);
            so.FindProperty("doorId").stringValue = doorId;
            so.FindProperty("zoneName").stringValue = zoneName;
            so.FindProperty("initialLockType").enumValueIndex = (int)lockType;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void PlaceSearchableCabinet(Transform parent, string spotId, string zoneName, Vector3 pos, float yaw)
    {
        GameObject cabinet = PlacePrefab(parent, "Prefab_FilingCabinet", spotId, pos, yaw);
        if (cabinet == null) return;

        GameObject interact = new GameObject("Interaction Point");
        interact.transform.SetParent(cabinet.transform, false);
        interact.transform.localPosition = new Vector3(0f, 0f, -0.85f);

        LevelPrefabFactory.MakePart(cabinet.transform, "Search_Marker", PrimitiveType.Cylinder,
            new Vector3(0f, 0.025f, -0.85f), new Vector3(0.55f, 0.015f, 0.55f), "Emissive_SearchMarker", true);

        SearchableSpotMarker marker = cabinet.AddComponent<SearchableSpotMarker>();
        marker.Configure(spotId, zoneName, SearchableSpotMarker.AnchorCategory.SearchableSpot, interact.transform);
    }

    private static void PlaceCamera(
        Transform parent, string prefabName, string camId, string zoneName, bool isLobbyScanner,
        Vector3 pos, float yaw, float halfAngle, float speed, float phase)
    {
        GameObject cam = PlacePrefab(parent, prefabName, camId, pos, yaw);
        if (cam == null) return;
        CameraMountAnimator anim = cam.GetComponent<CameraMountAnimator>();
        if (anim != null)
        {
            SerializedObject so = new SerializedObject(anim);
            so.FindProperty("cameraId").stringValue = camId;
            so.FindProperty("zoneName").stringValue = zoneName;
            so.FindProperty("isLobbyScanner").boolValue = isLobbyScanner;
            so.FindProperty("sweepHalfAngle").floatValue = halfAngle;
            so.FindProperty("sweepSpeed").floatValue = speed;
            so.FindProperty("phaseOffset").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void PlaceAlarmBeacon(Transform parent, string beaconName, Vector3 pos)
    {
        GameObject go = PlacePrefab(parent, "Prefab_AlarmBeacon", beaconName, pos, 0f);
        if (go == null) return;
        go.transform.rotation = Quaternion.Euler(180f, 0f, 0f); // Ceiling mounted
        AlarmBeacon beacon = go.GetComponent<AlarmBeacon>();
        if (beacon != null) trackedBeacons.Add(beacon);
    }

    private static void PlaceCeilingLight(
        Transform parent, string lightName, Vector3 pos, Color color,
        float intensity, float range, string emissiveMat, bool flicker)
    {
        GameObject fixture = PlacePrefab(parent, "Prefab_CeilingLight", lightName, pos, 0f);
        if (fixture == null) return;

        Transform diff = fixture.transform.Find("Diffuser");
        Renderer diffRenderer = diff != null ? diff.GetComponent<Renderer>() : null;
        if (diffRenderer != null)
        {
            Material mat = LevelMaterialLibrary.Get(emissiveMat);
            if (mat != null) diffRenderer.sharedMaterial = mat;
            trackedEmissives.Add(diffRenderer);
        }

        GameObject lightGo = new GameObject("PointLight");
        lightGo.transform.SetParent(fixture.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);

        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity * 6.5f; // Physical-like URP point intensity
        l.range = range;
        l.shadows = LightShadows.Soft;
        l.lightmapBakeType = LightmapBakeType.Realtime; // Allows instant color transition into red Alarm state!
        trackedZoneLights.Add(l);

        if (flicker)
        {
            FlickeringLight fl = fixture.AddComponent<FlickeringLight>();
            fl.Configure(l, diffRenderer, l.intensity, color, 6.8f);
            trackedFlickers.Add(fl);
        }
    }

    private static void CreateReflectionProbe(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        ReflectionProbe probe = go.AddComponent<ReflectionProbe>();
        probe.size = size;
        probe.mode = ReflectionProbeMode.Baked;
        probe.resolution = 128;
        probe.intensity = 0.7f;
    }

    private static void CreatePatrolRoute(Transform parent, string routeId, string zoneName, bool loop, float waitSeconds, Vector3[] points)
    {
        GameObject routeGo = new GameObject(routeId);
        routeGo.transform.SetParent(parent, false);
        List<Transform> transforms = new List<Transform>();
        for (int i = 0; i < points.Length; i++)
        {
            GameObject wp = new GameObject($"WP_{i + 1:00}");
            wp.transform.SetParent(routeGo.transform, false);
            wp.transform.position = points[i];
            transforms.Add(wp.transform);
        }

        PatrolRoute route = routeGo.AddComponent<PatrolRoute>();
        route.Configure(routeId, zoneName, loop, waitSeconds, transforms);
    }

    private static void EnsureSceneInBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == scenePath)
            {
                return;
            }
        }
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
