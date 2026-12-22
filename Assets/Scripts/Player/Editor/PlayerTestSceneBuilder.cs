#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Builds a small scene for testing movement, stairs, doors and hiding spots.</summary>
public static class PlayerTestSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/PlayerTest.unity";
    private const string PrefabPath = "Assets/Prefabs/Player/Player.prefab";

    [MenuItem("Tools/Player/Add Test Hiding Spot")]
    public static void AddTestHidingSpot()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        GameObject player = GameObject.Find("Player");
        if (player == null || player.scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Player test scene required", "Open PlayerTest before adding the hiding prototype.", "OK");
            return;
        }

        GameObject existingSpot = GameObject.Find("Test Hiding Spot");
        if (existingSpot != null)
        {
            Selection.activeGameObject = existingSpot;
            EditorUtility.DisplayDialog("Hiding spot already exists", "The PlayerTest scene already contains a test hiding spot.", "OK");
            return;
        }

        PlayerHider hider = player.GetComponent<PlayerHider>();
        if (hider == null)
        {
            player.AddComponent<PlayerHider>();
        }

        GameObject spotObject = new GameObject("Test Hiding Spot");
        spotObject.transform.position = new Vector3(7f, 0f, -3f);

        BoxCollider trigger = spotObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(2f, 2f, 2f);

        HidingSpot spot = spotObject.AddComponent<HidingSpot>();

        GameObject interactionPoint = new GameObject("Interaction Point");
        interactionPoint.transform.SetParent(spotObject.transform, false);
        interactionPoint.transform.localPosition = new Vector3(0f, 0f, -1f);

        GameObject hidePoint = new GameObject("Hide Point");
        hidePoint.transform.SetParent(spotObject.transform, false);

        GameObject exitPoint = new GameObject("Exit Point");
        exitPoint.transform.SetParent(spotObject.transform, false);
        exitPoint.transform.localPosition = new Vector3(0f, 0f, -2.5f);

        SerializedObject serializedSpot = new SerializedObject(spot);
        serializedSpot.FindProperty("interactionPoint").objectReferenceValue = interactionPoint.transform;
        serializedSpot.FindProperty("hidePoint").objectReferenceValue = hidePoint.transform;
        serializedSpot.FindProperty("exitPoint").objectReferenceValue = exitPoint.transform;
        serializedSpot.FindProperty("interactionDistance").floatValue = 1f;
        serializedSpot.ApplyModifiedPropertiesWithoutUndo();

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Hiding Spot Marker";
        Object.DestroyImmediate(marker.GetComponent<Collider>());
        marker.transform.position = interactionPoint.transform.position + Vector3.up * 0.035f;
        marker.transform.localScale = new Vector3(0.8f, 0.015f, 0.8f);
        Renderer markerRenderer = marker.GetComponent<Renderer>();
        if (markerRenderer != null)
        {
            var markerProperties = new MaterialPropertyBlock();
            markerRenderer.GetPropertyBlock(markerProperties);
            Color markerColor = new Color(0.2f, 0.9f, 0.35f, 1f);
            markerProperties.SetColor(Shader.PropertyToID("_BaseColor"), markerColor);
            markerProperties.SetColor(Shader.PropertyToID("_Color"), markerColor);
            markerRenderer.SetPropertyBlock(markerProperties);
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveScene(player.scene);
        Selection.activeGameObject = spotObject;
        EditorUtility.DisplayDialog(
            "Test hiding spot added",
            "In Play mode, approach the green marker and press E to hide. Press E again to exit.",
            "OK");
    }

    [MenuItem("Tools/Player/Add Interaction Test Kit")]
    public static void AddInteractionTestKit()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        GameObject player = GameObject.Find("Player");
        if (player == null || player.scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Player test scene required", "Open PlayerTest before adding the interaction test kit.", "OK");
            return;
        }

        GameObject existingKit = GameObject.Find("Interaction Test Kit");
        if (existingKit != null)
        {
            Selection.activeGameObject = existingKit;
            EditorUtility.DisplayDialog("Test kit already exists", "The PlayerTest scene already contains the door, stairs, and pickup object.", "OK");
            return;
        }

        PlayerInteractionController interaction = player.GetComponent<PlayerInteractionController>();
        if (interaction == null)
        {
            interaction = player.AddComponent<PlayerInteractionController>();
            if (PrefabUtility.IsPartOfPrefabInstance(player))
            {
                string prefabAssetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(player);
                PrefabUtility.ApplyAddedComponent(interaction, prefabAssetPath, InteractionMode.AutomatedAction);
            }
        }

        GameObject kit = new GameObject("Interaction Test Kit");

        // A full-width partition makes the door useful as a real passage test.
        CreateKitBlock(kit.transform, "Doorway Wall Left", new Vector3(-6.75f, 1.5f, 6f), new Vector3(10.5f, 3f, 0.35f));
        CreateKitBlock(kit.transform, "Doorway Wall Right", new Vector3(6.75f, 1.5f, 6f), new Vector3(10.5f, 3f, 0.35f));
        CreateKitBlock(kit.transform, "Door Frame Left", new Vector3(-1.6f, 1.25f, 6f), new Vector3(0.2f, 2.5f, 0.45f));
        CreateKitBlock(kit.transform, "Door Frame Right", new Vector3(1.6f, 1.25f, 6f), new Vector3(0.2f, 2.5f, 0.45f));
        CreateKitBlock(kit.transform, "Door Frame Top", new Vector3(0f, 2.6f, 6f), new Vector3(3.4f, 0.2f, 0.45f));

        GameObject hinge = new GameObject("Test Door");
        hinge.transform.SetParent(kit.transform, false);
        hinge.transform.position = new Vector3(-1.45f, 0f, 6f);
        hinge.AddComponent<DoorInteractable>();

        GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leaf.name = "Door Leaf";
        leaf.transform.SetParent(hinge.transform, false);
        leaf.transform.localPosition = new Vector3(1.45f, 1.2f, 0f);
        leaf.transform.localScale = new Vector3(2.9f, 2.4f, 0.16f);
        SetBlockColor(leaf.GetComponent<Renderer>(), new Color(0.48f, 0.28f, 0.14f, 1f));

        // Each rise is below the Player CharacterController's step offset.
        for (int i = 0; i < 8; i++)
        {
            float rise = 0.22f;
            GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = "Stair Step " + (i + 1);
            step.transform.SetParent(kit.transform, false);
            step.transform.position = new Vector3(-7f, i * rise + rise * 0.5f, -5f + i * 0.52f);
            step.transform.localScale = new Vector3(3f, rise, 0.52f);
            SetBlockColor(step.GetComponent<Renderer>(), new Color(0.38f, 0.42f, 0.48f, 1f));
        }

        GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickup.name = "Pickup Test Object";
        pickup.transform.SetParent(kit.transform, false);
        pickup.transform.position = new Vector3(0f, 0.4f, 2f);
        pickup.transform.localScale = Vector3.one * 0.7f;
        pickup.AddComponent<Rigidbody>().mass = 1f;
        pickup.AddComponent<PickupObject>();
        SetBlockColor(pickup.GetComponent<Renderer>(), new Color(0.15f, 0.75f, 0.9f, 1f));

        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveScene(player.scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = kit;
        EditorUtility.DisplayDialog(
            "Interaction test kit added",
            "In Play mode, aim at the door or blue object and press F. Press F again to drop a carried object. Walk up and down the gray stairs. Hiding still uses E.",
            "OK");
    }

    [MenuItem("Tools/Player/Create Player Test Scene")]
    public static void CreatePlayerTestScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Player");
        EnsureFolder("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Test Floor";
        ground.transform.localScale = new Vector3(3f, 1f, 3f);

        CreateBlock("North Wall", new Vector3(0f, 1.5f, 12f), new Vector3(24f, 3f, 1f));
        CreateBlock("South Wall", new Vector3(0f, 1.5f, -12f), new Vector3(24f, 3f, 1f));
        CreateBlock("East Wall", new Vector3(12f, 1.5f, 0f), new Vector3(1f, 3f, 24f));
        CreateBlock("West Wall", new Vector3(-12f, 1.5f, 0f), new Vector3(1f, 3f, 24f));
        CreateBlock("Cover A", new Vector3(3f, 0.75f, 2.5f), new Vector3(2f, 1.5f, 1f));
        CreateBlock("Cover B", new Vector3(-3f, 1f, 5f), new Vector3(1.5f, 2f, 2f));

        var player = new GameObject("Player");
        player.transform.position = Vector3.zero;

        var characterController = player.AddComponent<CharacterController>();
        characterController.height = 2f;
        characterController.radius = 0.45f;
        characterController.center = new Vector3(0f, 1f, 0f);
        characterController.stepOffset = 0.3f;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Placeholder Body";
        body.transform.SetParent(player.transform, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(body.GetComponent<CapsuleCollider>());

        var cameraTarget = new GameObject("Camera Target");
        cameraTarget.transform.SetParent(player.transform, false);
        cameraTarget.transform.localPosition = new Vector3(0f, 1.5f, 0f);

        player.AddComponent<PlayerState>();
        var controller = player.AddComponent<ThirdPersonPlayerController>();
        player.AddComponent<DistractionThrower>();
        player.AddComponent<PlayerInteractionController>();
        AssignInputActions(controller);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 2f, -4.5f);
        cameraObject.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();

        var serializedController = new SerializedObject(controller);
        serializedController.FindProperty("cameraTarget").objectReferenceValue = cameraTarget.transform;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAssetAndConnect(
            player,
            PrefabPath,
            InteractionMode.AutomatedAction);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        EditorUtility.DisplayDialog(
            "Player test scene ready",
            "Created PlayerTest and a Player prefab. Controls: WASD, mouse look, Left Shift to sprint, hold C to crouch, and G to throw a distraction (3 prototype charges).",
            "OK");
    }

    private static void AssignInputActions(ThirdPersonPlayerController controller)
    {
        var matches = AssetDatabase.FindAssets("InputSystem_Actions t:InputActionAsset");
        if (matches.Length == 0)
        {
            Debug.LogWarning("InputSystem_Actions was not found. Assign the asset to the Player controller in the Inspector.");
            return;
        }

        var assetPath = AssetDatabase.GUIDToAssetPath(matches[0]);
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(assetPath);
        var serializedController = new SerializedObject(controller);
        serializedController.FindProperty("inputActions").objectReferenceValue = actions;
        serializedController.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateBlock(string name, Vector3 position, Vector3 scale)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.position = position;
        block.transform.localScale = scale;
    }

    private static GameObject CreateKitBlock(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.position = position;
        block.transform.localScale = scale;
        return block;
    }

    private static void SetBlockColor(Renderer targetRenderer, Color color)
    {
        if (targetRenderer == null)
        {
            return;
        }

        var properties = new MaterialPropertyBlock();
        targetRenderer.GetPropertyBlock(properties);
        properties.SetColor(Shader.PropertyToID("_BaseColor"), color);
        properties.SetColor(Shader.PropertyToID("_Color"), color);
        targetRenderer.SetPropertyBlock(properties);
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
        {
            return;
        }

        var parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
        var folderName = Path.GetFileName(assetPath);
        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif

