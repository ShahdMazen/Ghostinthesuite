#if UNITY_EDITOR
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

/// <summary>Builds reusable pieces of the facility, from hinged doors to camera mounts.</summary>
public static class LevelPrefabFactory
{
    public const string PrefabsFolder = "Assets/Prefabs/Level";

    public static void BuildAllPrefabs()
    {
        LevelMaterialLibrary.EnsureFolder(PrefabsFolder);

        CreateDeskPrefab();
        CreateReceptionDeskPrefab();
        CreateServerRackPrefab();
        CreateFilingCabinetPrefab();
        CreateSofaPrefab();
        CreatePottedPlantPrefab();
        CreateLockerHidingSpotPrefab();
        CreateSafePrefab();
        CreateSecurityPanelPrefab();
        CreateTargetFileDeskPrefab();
        CreateCameraMountPrefab("Prefab_CameraMount", isLobbyScanner: false);
        CreateCameraMountPrefab("Prefab_LobbyScanner", isLobbyScanner: true);
        CreateExitSignPrefab();
        CreateCeilingFixturePrefab();
        CreateAlarmBeaconPrefab();
        CreateDoorAssemblyPrefab("Prefab_Door_Standard", "Door_Standard", LevelDoorMetadata.DoorLockType.Unlocked);
        CreateDoorAssemblyPrefab("Prefab_Door_Keycard", "Door_Security", LevelDoorMetadata.DoorLockType.KeycardLocked);
        CreateDoorAssemblyPrefab("Prefab_Door_Emergency", "Door_Vault", LevelDoorMetadata.DoorLockType.EmergencyLocked);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static GameObject LoadPrefab(string prefabName)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{prefabName}.prefab");
    }

    private static GameObject SavePrefab(GameObject root, string prefabName)
    {
        string path = $"{PrefabsFolder}/{prefabName}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    public static GameObject MakePart(
        Transform parent,
        string name,
        PrimitiveType type,
        Vector3 localPos,
        Vector3 localScale,
        string materialName,
        bool removeCollider = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (removeCollider)
        {
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        Renderer r = go.GetComponent<Renderer>();
        Material mat = LevelMaterialLibrary.Get(materialName);
        if (r != null && mat != null)
        {
            r.sharedMaterial = mat;
        }
        return go;
    }

    private static void CreateDeskPrefab()
    {
        GameObject root = new GameObject("Prefab_OfficeDesk");
        // Tabletop + steel legs
        MakePart(root.transform, "Tabletop", PrimitiveType.Cube, new Vector3(0f, 0.74f, 0f), new Vector3(1.8f, 0.08f, 0.9f), "Wood_Light");
        MakePart(root.transform, "Leg_FL", PrimitiveType.Cube, new Vector3(-0.82f, 0.36f, 0.36f), new Vector3(0.08f, 0.72f, 0.08f), "Metal_Dark");
        MakePart(root.transform, "Leg_FR", PrimitiveType.Cube, new Vector3(0.82f, 0.36f, 0.36f), new Vector3(0.08f, 0.72f, 0.08f), "Metal_Dark");
        MakePart(root.transform, "Leg_BL", PrimitiveType.Cube, new Vector3(-0.82f, 0.36f, -0.36f), new Vector3(0.08f, 0.72f, 0.08f), "Metal_Dark");
        MakePart(root.transform, "Leg_BR", PrimitiveType.Cube, new Vector3(0.82f, 0.36f, -0.36f), new Vector3(0.08f, 0.72f, 0.08f), "Metal_Dark");
        MakePart(root.transform, "ModestyPanel", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.36f), new Vector3(1.6f, 0.46f, 0.05f), "Metal_Dark");
        // Monitor + stand + keyboard
        MakePart(root.transform, "Monitor_Stand", PrimitiveType.Cube, new Vector3(0f, 0.86f, 0.22f), new Vector3(0.14f, 0.16f, 0.12f), "Metal_Dark", true);
        MakePart(root.transform, "Monitor_Frame", PrimitiveType.Cube, new Vector3(0f, 1.08f, 0.24f), new Vector3(0.68f, 0.40f, 0.04f), "Metal_Dark", true);
        MakePart(root.transform, "Monitor_Screen", PrimitiveType.Cube, new Vector3(0f, 1.08f, 0.215f), new Vector3(0.62f, 0.34f, 0.02f), "Emissive_ScreenBlue", true);
        MakePart(root.transform, "Keyboard", PrimitiveType.Cube, new Vector3(0f, 0.79f, -0.08f), new Vector3(0.46f, 0.03f, 0.16f), "Metal_Steel", true);
        MakePart(root.transform, "Papers", PrimitiveType.Cube, new Vector3(0.55f, 0.79f, -0.05f), new Vector3(0.28f, 0.025f, 0.34f), "Paper_White", true);
        // Chair
        MakePart(root.transform, "Chair_Base", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, -0.68f), new Vector3(0.10f, 0.22f, 0.10f), "Metal_Dark", true);
        MakePart(root.transform, "Chair_Seat", PrimitiveType.Cube, new Vector3(0f, 0.46f, -0.68f), new Vector3(0.50f, 0.08f, 0.48f), "Fabric_Charcoal", true);
        MakePart(root.transform, "Chair_Back", PrimitiveType.Cube, new Vector3(0f, 0.78f, -0.89f), new Vector3(0.48f, 0.56f, 0.08f), "Fabric_Charcoal", true);

        SavePrefab(root, "Prefab_OfficeDesk");
    }

    private static void CreateReceptionDeskPrefab()
    {
        GameObject root = new GameObject("Prefab_ReceptionDesk");
        MakePart(root.transform, "Counter_Main", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(4.8f, 1.1f, 1.1f), "Wood_Walnut");
        MakePart(root.transform, "Counter_Top", PrimitiveType.Cube, new Vector3(0f, 1.13f, -0.05f), new Vector3(4.95f, 0.08f, 1.2f), "Wall_Lobby");
        MakePart(root.transform, "Front_Accent", PrimitiveType.Cube, new Vector3(0f, 0.25f, -0.56f), new Vector3(4.6f, 0.08f, 0.04f), "Emissive_LobbyLight", true);
        MakePart(root.transform, "Counter_WingL", PrimitiveType.Cube, new Vector3(-2.1f, 0.55f, 1.0f), new Vector3(0.9f, 1.1f, 1.6f), "Wood_Walnut");
        MakePart(root.transform, "Counter_WingR", PrimitiveType.Cube, new Vector3(2.1f, 0.55f, 1.0f), new Vector3(0.9f, 1.1f, 1.6f), "Wood_Walnut");
        MakePart(root.transform, "Monitor_L", PrimitiveType.Cube, new Vector3(-0.85f, 1.38f, 0.1f), new Vector3(0.62f, 0.36f, 0.04f), "Metal_Dark", true);
        MakePart(root.transform, "Screen_L", PrimitiveType.Cube, new Vector3(-0.85f, 1.38f, 0.125f), new Vector3(0.56f, 0.30f, 0.02f), "Emissive_ScreenBlue", true);
        MakePart(root.transform, "Monitor_R", PrimitiveType.Cube, new Vector3(0.85f, 1.38f, 0.1f), new Vector3(0.62f, 0.36f, 0.04f), "Metal_Dark", true);
        MakePart(root.transform, "Screen_R", PrimitiveType.Cube, new Vector3(0.85f, 1.38f, 0.125f), new Vector3(0.56f, 0.30f, 0.02f), "Emissive_ScreenBlue", true);

        SavePrefab(root, "Prefab_ReceptionDesk");
    }

    private static void CreateServerRackPrefab()
    {
        GameObject root = new GameObject("Prefab_ServerRack");
        MakePart(root.transform, "Chassis", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(1.1f, 2.3f, 0.9f), "Metal_Dark");
        MakePart(root.transform, "Front_Frame", PrimitiveType.Cube, new Vector3(0f, 1.15f, -0.46f), new Vector3(1.02f, 2.18f, 0.04f), "Wall_Restricted", true);

        Renderer[] leds = new Renderer[6];
        for (int i = 0; i < 6; i++)
        {
            float y = 0.42f + i * 0.28f;
            GameObject blade = MakePart(root.transform, $"Blade_{i + 1}", PrimitiveType.Cube, new Vector3(0f, y, -0.475f), new Vector3(0.92f, 0.16f, 0.03f), "Metal_Steel", true);
            blade.name = $"Blade_{i + 1}";
            GameObject led = MakePart(root.transform, $"LED_{i + 1}", PrimitiveType.Cube, new Vector3(0.32f, y, -0.495f), new Vector3(0.16f, 0.045f, 0.02f), "Emissive_RestrictedStrip", true);
            leds[i] = led.GetComponent<Renderer>();
        }

        ServerRackAnimator anim = root.AddComponent<ServerRackAnimator>();
        anim.Configure(leds);

        SavePrefab(root, "Prefab_ServerRack");
    }

    private static void CreateFilingCabinetPrefab()
    {
        GameObject root = new GameObject("Prefab_FilingCabinet");
        MakePart(root.transform, "Body", PrimitiveType.Cube, new Vector3(0f, 0.7f, 0f), new Vector3(0.62f, 1.4f, 0.62f), "Metal_Steel");
        for (int i = 0; i < 3; i++)
        {
            float y = 0.28f + i * 0.42f;
            MakePart(root.transform, $"Drawer_{i + 1}", PrimitiveType.Cube, new Vector3(0f, y, -0.32f), new Vector3(0.54f, 0.34f, 0.03f), "Metal_Dark", true);
            MakePart(root.transform, $"Handle_{i + 1}", PrimitiveType.Cube, new Vector3(0f, y + 0.04f, -0.35f), new Vector3(0.18f, 0.03f, 0.03f), "Metal_Steel", true);
        }

        SavePrefab(root, "Prefab_FilingCabinet");
    }

    private static void CreateSofaPrefab()
    {
        GameObject root = new GameObject("Prefab_LobbySofa");
        MakePart(root.transform, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.38f, 0f), new Vector3(2.4f, 0.34f, 0.88f), "Fabric_Slate");
        MakePart(root.transform, "Backrest", PrimitiveType.Cube, new Vector3(0f, 0.76f, 0.34f), new Vector3(2.4f, 0.66f, 0.22f), "Fabric_Slate");
        MakePart(root.transform, "Arm_L", PrimitiveType.Cube, new Vector3(-1.12f, 0.56f, 0f), new Vector3(0.18f, 0.46f, 0.88f), "Fabric_Charcoal");
        MakePart(root.transform, "Arm_R", PrimitiveType.Cube, new Vector3(1.12f, 0.56f, 0f), new Vector3(0.18f, 0.46f, 0.88f), "Fabric_Charcoal");
        MakePart(root.transform, "Plinth", PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), new Vector3(2.28f, 0.22f, 0.78f), "Metal_Dark");

        SavePrefab(root, "Prefab_LobbySofa");
    }

    private static void CreatePottedPlantPrefab()
    {
        GameObject root = new GameObject("Prefab_PottedPlant");
        MakePart(root.transform, "Pot", PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.58f, 0.32f, 0.58f), "Plant_Pot");
        MakePart(root.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 0.85f, 0f), new Vector3(0.10f, 0.42f, 0.10f), "Wood_Walnut", true);
        MakePart(root.transform, "Canopy_Main", PrimitiveType.Sphere, new Vector3(0f, 1.38f, 0f), new Vector3(0.95f, 0.85f, 0.95f), "Plant_Leaf", true);
        MakePart(root.transform, "Canopy_Top", PrimitiveType.Sphere, new Vector3(0.18f, 1.62f, 0.1f), new Vector3(0.62f, 0.58f, 0.62f), "Plant_Leaf", true);

        SavePrefab(root, "Prefab_PottedPlant");
    }

    private static void CreateLockerHidingSpotPrefab()
    {
        GameObject root = new GameObject("Prefab_HidingLocker");
        // Visual cabinet shell (back + sides + roof + slightly ajar front panel)
        MakePart(root.transform, "Back", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0.55f), new Vector3(1.2f, 2.3f, 0.12f), "Metal_Dark");
        MakePart(root.transform, "Side_L", PrimitiveType.Cube, new Vector3(-0.56f, 1.15f, 0f), new Vector3(0.12f, 2.3f, 1.2f), "Metal_Dark");
        MakePart(root.transform, "Side_R", PrimitiveType.Cube, new Vector3(0.56f, 1.15f, 0f), new Vector3(0.12f, 2.3f, 1.2f), "Metal_Dark");
        MakePart(root.transform, "Top", PrimitiveType.Cube, new Vector3(0f, 2.24f, 0f), new Vector3(1.24f, 0.12f, 1.22f), "Metal_Dark");
        GameObject frontDoor = MakePart(root.transform, "Louver_Door", PrimitiveType.Cube, new Vector3(0f, 1.15f, -0.58f), new Vector3(1.04f, 2.1f, 0.06f), "Metal_Steel", true);
        MakePart(frontDoor.transform, "Vent_Upper", PrimitiveType.Cube, new Vector3(0f, 0.30f, -0.55f), new Vector3(0.68f, 0.18f, 0.15f), "Metal_Dark", true);
        MakePart(frontDoor.transform, "Handle", PrimitiveType.Cube, new Vector3(0.36f, 0.0f, -0.65f), new Vector3(0.06f, 0.16f, 0.25f), "Metal_Dark", true);

        // HidingSpot component matching PlayerHider contract
        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.0f, -0.8f);
        trigger.size = new Vector3(1.6f, 2.0f, 2.0f);

        HidingSpot spot = root.AddComponent<HidingSpot>();

        GameObject interactionPoint = new GameObject("Interaction Point");
        interactionPoint.transform.SetParent(root.transform, false);
        interactionPoint.transform.localPosition = new Vector3(0f, 0f, -1.05f);

        GameObject hidePoint = new GameObject("Hide Point");
        hidePoint.transform.SetParent(root.transform, false);
        hidePoint.transform.localPosition = new Vector3(0f, 0f, 0f);
        hidePoint.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        GameObject exitPoint = new GameObject("Exit Point");
        exitPoint.transform.SetParent(root.transform, false);
        exitPoint.transform.localPosition = new Vector3(0f, 0f, -1.65f);
        exitPoint.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        // Subtle green floor marker compatible with PlayerTest convention
        MakePart(root.transform, "Hide_Marker", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, -1.05f), new Vector3(0.75f, 0.015f, 0.75f), "Emissive_HideMarker", true);

        SerializedObject so = new SerializedObject(spot);
        so.FindProperty("interactionPoint").objectReferenceValue = interactionPoint.transform;
        so.FindProperty("hidePoint").objectReferenceValue = hidePoint.transform;
        so.FindProperty("exitPoint").objectReferenceValue = exitPoint.transform;
        so.FindProperty("interactionDistance").floatValue = 1.25f;
        so.ApplyModifiedPropertiesWithoutUndo();

        SavePrefab(root, "Prefab_HidingLocker");
    }

    private static void CreateSafePrefab()
    {
        GameObject root = new GameObject("Prefab_ExecutiveSafe");
        MakePart(root.transform, "Body", PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(1.25f, 1.7f, 1.05f), "Door_Vault");
        MakePart(root.transform, "Door_Slab", PrimitiveType.Cube, new Vector3(0f, 0.85f, -0.54f), new Vector3(1.08f, 1.48f, 0.08f), "Metal_Dark", true);
        MakePart(root.transform, "Wheel", PrimitiveType.Cylinder, new Vector3(0.18f, 0.85f, -0.62f), new Vector3(0.32f, 0.05f, 0.32f), "Safe_Gold", true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        MakePart(root.transform, "Keypad", PrimitiveType.Cube, new Vector3(-0.30f, 1.08f, -0.60f), new Vector3(0.24f, 0.30f, 0.04f), "Emissive_ScreenAmber", true);
        MakePart(root.transform, "Plinth", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(1.4f, 0.16f, 1.2f), "Metal_Dark");

        GameObject interact = new GameObject("Interaction Point");
        interact.transform.SetParent(root.transform, false);
        interact.transform.localPosition = new Vector3(0f, 0f, -1.0f);

        SearchableSpotMarker marker = root.AddComponent<SearchableSpotMarker>();
        marker.Configure("SAFE-MAIN", "Restricted Floor", SearchableSpotMarker.AnchorCategory.Safe, interact.transform);

        SavePrefab(root, "Prefab_ExecutiveSafe");
    }

    private static void CreateSecurityPanelPrefab()
    {
        GameObject root = new GameObject("Prefab_SecurityPanel");
        MakePart(root.transform, "Pedestal", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 1.1f, 0.85f), "Wall_Restricted");
        GameObject desk = MakePart(root.transform, "Sloped_Console", PrimitiveType.Cube, new Vector3(0f, 1.14f, -0.05f), new Vector3(1.85f, 0.12f, 0.72f), "Metal_Dark", true);
        desk.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
        MakePart(root.transform, "Screen_Center", PrimitiveType.Cube, new Vector3(0f, 1.56f, 0.25f), new Vector3(1.2f, 0.62f, 0.05f), "Metal_Dark", true);
        MakePart(root.transform, "Screen_Glow", PrimitiveType.Cube, new Vector3(0f, 1.56f, 0.21f), new Vector3(1.1f, 0.52f, 0.02f), "Emissive_ScreenAmber", true);
        MakePart(root.transform, "Status_Bar", PrimitiveType.Cube, new Vector3(0f, 1.19f, -0.34f), new Vector3(1.3f, 0.05f, 0.06f), "Emissive_RestrictedStrip", true);

        GameObject interact = new GameObject("Interaction Point");
        interact.transform.SetParent(root.transform, false);
        interact.transform.localPosition = new Vector3(0f, 0f, -0.95f);

        SearchableSpotMarker marker = root.AddComponent<SearchableSpotMarker>();
        marker.Configure("SECURITY-PANEL", "Restricted Floor", SearchableSpotMarker.AnchorCategory.SecurityPanel, interact.transform);

        SavePrefab(root, "Prefab_SecurityPanel");
    }

    private static void CreateTargetFileDeskPrefab()
    {
        GameObject root = new GameObject("Prefab_TargetFilePedestal");
        MakePart(root.transform, "Base", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(1.1f, 1.0f, 0.8f), "Wall_Restricted");
        MakePart(root.transform, "Trim", PrimitiveType.Cube, new Vector3(0f, 1.02f, 0f), new Vector3(1.18f, 0.06f, 0.88f), "Safe_Gold", true);
        MakePart(root.transform, "Dossier_Folder", PrimitiveType.Cube, new Vector3(0f, 1.09f, 0f), new Vector3(0.55f, 0.07f, 0.40f), "Paper_White", true);
        MakePart(root.transform, "Dossier_Strip", PrimitiveType.Cube, new Vector3(0f, 1.13f, -0.10f), new Vector3(0.42f, 0.02f, 0.08f), "Emissive_ScreenAmber", true);

        GameObject interact = new GameObject("Interaction Point");
        interact.transform.SetParent(root.transform, false);
        interact.transform.localPosition = new Vector3(0f, 0f, -0.9f);

        SearchableSpotMarker marker = root.AddComponent<SearchableSpotMarker>();
        marker.Configure("TARGET-FILE", "Restricted Floor", SearchableSpotMarker.AnchorCategory.TargetFile, interact.transform);

        SavePrefab(root, "Prefab_TargetFilePedestal");
    }

    private static void CreateCameraMountPrefab(string prefabName, bool isLobbyScanner)
    {
        GameObject root = new GameObject(prefabName);
        MakePart(root.transform, "Wall_Plate", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.28f, 0.28f, 0.08f), "Metal_Dark", true);
        MakePart(root.transform, "Mount_Arm", PrimitiveType.Cube, new Vector3(0f, -0.06f, 0.22f), new Vector3(0.10f, 0.10f, 0.42f), "Metal_Steel", true);

        GameObject yawPivot = new GameObject("Gimbal_YawPivot");
        yawPivot.transform.SetParent(root.transform, false);
        yawPivot.transform.localPosition = new Vector3(0f, -0.18f, 0.36f);

        Vector3 bodyScale = isLobbyScanner ? new Vector3(0.42f, 0.24f, 0.56f) : new Vector3(0.24f, 0.18f, 0.46f);
        string bodyMat = isLobbyScanner ? "Metal_Steel" : "Metal_Dark";
        MakePart(yawPivot.transform, "Housing", PrimitiveType.Cube, new Vector3(0f, 0f, 0.08f), bodyScale, bodyMat, true);

        GameObject lensPivot = new GameObject("Lens_Pivot");
        lensPivot.transform.SetParent(yawPivot.transform, false);
        lensPivot.transform.localPosition = new Vector3(0f, -0.02f, 0.34f);
        lensPivot.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

        MakePart(lensPivot.transform, "Lens_Barrel", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.14f, 0.08f, 0.14f), "Metal_Dark", true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        GameObject led = MakePart(yawPivot.transform, "Status_LED", PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0.24f), Vector3.one * (isLobbyScanner ? 0.11f : 0.08f), "Emissive_Led", true);

        CameraMountAnimator anim = root.AddComponent<CameraMountAnimator>();
        anim.Configure("CAM-01", "Lobby", isLobbyScanner, yawPivot.transform, lensPivot.transform, led.GetComponent<Renderer>(), isLobbyScanner ? 48f : 38f, isLobbyScanner ? 0.55f : 0.42f, 0f);

        SavePrefab(root, prefabName);
    }

    private static void CreateExitSignPrefab()
    {
        GameObject root = new GameObject("Prefab_ExitSign");
        MakePart(root.transform, "Housing", PrimitiveType.Cube, Vector3.zero, new Vector3(1.65f, 0.56f, 0.22f), "Metal_Dark", true);
        GameObject faceF = MakePart(root.transform, "Sign_Front", PrimitiveType.Cube, new Vector3(0f, 0f, -0.115f), new Vector3(1.52f, 0.46f, 0.02f), "Sign_Exit", true);
        GameObject faceB = MakePart(root.transform, "Sign_Back", PrimitiveType.Cube, new Vector3(0f, 0f, 0.115f), new Vector3(1.52f, 0.46f, 0.02f), "Sign_Exit", true);
        faceB.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        MakePart(root.transform, "Hanger_L", PrimitiveType.Cylinder, new Vector3(-0.6f, 0.42f, 0f), new Vector3(0.05f, 0.20f, 0.05f), "Metal_Steel", true);
        MakePart(root.transform, "Hanger_R", PrimitiveType.Cylinder, new Vector3(0.6f, 0.42f, 0f), new Vector3(0.05f, 0.20f, 0.05f), "Metal_Steel", true);

        GameObject lightGo = new GameObject("Exit_HaloLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, -0.35f, -0.45f);
        Light halo = lightGo.AddComponent<Light>();
        halo.type = LightType.Point;
        halo.color = new Color(0.2f, 1f, 0.48f);
        halo.range = 8f;
        halo.intensity = 2.2f;

        ExitSignAnimator anim = root.AddComponent<ExitSignAnimator>();
        anim.Configure(faceF.GetComponent<Renderer>(), halo);

        SavePrefab(root, "Prefab_ExitSign");
    }

    private static void CreateCeilingFixturePrefab()
    {
        GameObject root = new GameObject("Prefab_CeilingLight");
        MakePart(root.transform, "Housing", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(1.85f, 0.10f, 0.42f), "Metal_Dark", true);
        MakePart(root.transform, "Diffuser", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0f), new Vector3(1.70f, 0.04f, 0.30f), "Emissive_CorridorLight", true);

        SavePrefab(root, "Prefab_CeilingLight");
    }

    private static void CreateAlarmBeaconPrefab()
    {
        GameObject root = new GameObject("Prefab_AlarmBeacon");
        MakePart(root.transform, "Base", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.06f, 0.32f), "Metal_Dark", true);
        GameObject dome = MakePart(root.transform, "Dome", PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0f), new Vector3(0.24f, 0.24f, 0.24f), "Emissive_AlarmDome", true);

        GameObject spinner = new GameObject("Spinner");
        spinner.transform.SetParent(root.transform, false);
        spinner.transform.localPosition = new Vector3(0f, 0.15f, 0f);

        GameObject l1Go = new GameObject("Beacon_Spot_A");
        l1Go.transform.SetParent(spinner.transform, false);
        l1Go.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        Light l1 = l1Go.AddComponent<Light>();
        l1.type = LightType.Spot;
        l1.range = 14f;
        l1.spotAngle = 68f;
        l1.color = new Color(1f, 0.12f, 0.1f);
        l1.intensity = 0f;
        l1.enabled = false;

        GameObject l2Go = new GameObject("Beacon_Spot_B");
        l2Go.transform.SetParent(spinner.transform, false);
        l2Go.transform.localRotation = Quaternion.Euler(20f, 180f, 0f);
        Light l2 = l2Go.AddComponent<Light>();
        l2.type = LightType.Spot;
        l2.range = 14f;
        l2.spotAngle = 68f;
        l2.color = new Color(1f, 0.12f, 0.1f);
        l2.intensity = 0f;
        l2.enabled = false;

        AlarmBeacon beacon = root.AddComponent<AlarmBeacon>();
        beacon.Configure(spinner.transform, new[] { l1, l2 }, dome.GetComponent<Renderer>());

        SavePrefab(root, "Prefab_AlarmBeacon");
    }

    private static void CreateDoorAssemblyPrefab(string prefabName, string leafMaterial, LevelDoorMetadata.DoorLockType defaultLock)
    {
        GameObject root = new GameObject(prefabName);

        // Static frame around 2.0m x 2.5m doorway opening (centered at local X=0)
        MakePart(root.transform, "Frame_Left", PrimitiveType.Cube, new Vector3(-1.08f, 1.25f, 0f), new Vector3(0.18f, 2.5f, 0.36f), "Metal_Dark");
        MakePart(root.transform, "Frame_Right", PrimitiveType.Cube, new Vector3(1.08f, 1.25f, 0f), new Vector3(0.18f, 2.5f, 0.36f), "Metal_Dark");
        MakePart(root.transform, "Frame_Top", PrimitiveType.Cube, new Vector3(0f, 2.58f, 0f), new Vector3(2.34f, 0.18f, 0.36f), "Metal_Dark");

        // Keycard readers on both sides with status LED
        GameObject ledFront = MakePart(root.transform, "Reader_LED_Front", PrimitiveType.Cube, new Vector3(1.26f, 1.38f, -0.19f), new Vector3(0.12f, 0.06f, 0.04f), "Emissive_Led", true);
        MakePart(root.transform, "Reader_Body_Front", PrimitiveType.Cube, new Vector3(1.26f, 1.25f, -0.16f), new Vector3(0.18f, 0.24f, 0.06f), "Metal_Dark", true);
        GameObject ledBack = MakePart(root.transform, "Reader_LED_Back", PrimitiveType.Cube, new Vector3(1.26f, 1.38f, 0.19f), new Vector3(0.12f, 0.06f, 0.04f), "Emissive_Led", true);
        MakePart(root.transform, "Reader_Body_Back", PrimitiveType.Cube, new Vector3(1.26f, 1.25f, 0.16f), new Vector3(0.18f, 0.24f, 0.06f), "Metal_Dark", true);

        // Hinged door leaf compatible with existing DoorInteractable.cs
        GameObject hinge = new GameObject("Door_Hinge");
        hinge.transform.SetParent(root.transform, false);
        hinge.transform.localPosition = new Vector3(-0.98f, 0f, 0f);
        hinge.AddComponent<DoorInteractable>();

        NavMeshModifier mod = hinge.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true; // Keep doorways traversable on the baked NavMesh

        MakePart(hinge.transform, "Door_Leaf", PrimitiveType.Cube, new Vector3(0.98f, 1.22f, 0f), new Vector3(1.96f, 2.44f, 0.12f), leafMaterial);
        MakePart(hinge.transform, "Door_Window", PrimitiveType.Cube, new Vector3(1.20f, 1.62f, 0f), new Vector3(0.42f, 0.62f, 0.14f), "Glass_Partition", true);
        MakePart(hinge.transform, "Handle_Front", PrimitiveType.Cube, new Vector3(1.74f, 1.05f, -0.10f), new Vector3(0.22f, 0.05f, 0.08f), "Metal_Steel", true);
        MakePart(hinge.transform, "Handle_Back", PrimitiveType.Cube, new Vector3(1.74f, 1.05f, 0.10f), new Vector3(0.22f, 0.05f, 0.08f), "Metal_Steel", true);

        LevelDoorMetadata metadata = hinge.AddComponent<LevelDoorMetadata>();
        metadata.Configure("DOOR-01", "Lobby", defaultLock, new[] { ledFront.GetComponent<Renderer>(), ledBack.GetComponent<Renderer>() });

        SavePrefab(root, prefabName);
    }
}
#endif
