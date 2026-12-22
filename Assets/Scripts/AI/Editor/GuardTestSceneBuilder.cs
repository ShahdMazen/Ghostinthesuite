using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Sets up a patrol route and a player for testing guard behaviour in isolation.</summary>
public static class GuardTestSceneBuilder
{
    private const string AITestScenePath = "Assets/Scenes/AITest.unity";
    private const string FloorName = "Test Floor";
    private const string TestKitName = "AI Guard Test Kit";

    [MenuItem("Tools/AI/Create AI Test Scene")]
    private static void CreateAITestScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(AITestScenePath) != null)
        {
            if (EditorUtility.DisplayDialog(
                    "AI test scene already exists",
                    "Open the existing AI test scene? Existing scene edits will be kept.",
                    "Open",
                    "Cancel"))
            {
                EditorSceneManager.OpenScene(AITestScenePath);
                AddGuardTestKit();
            }

            return;
        }

        if (!AssetDatabase.CopyAsset("Assets/Scenes/PlayerTest.unity", AITestScenePath))
        {
            EditorUtility.DisplayDialog(
                "Could not create AI test scene",
                "Save PlayerTest and make sure Assets/Scenes/PlayerTest.unity exists, then try again.",
                "OK");
            return;
        }

        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(AITestScenePath);
        AddGuardTestKit();
    }

    private static void AddGuardTestKit()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "AITest")
        {
            EditorUtility.DisplayDialog(
                "AI test scene required",
                "Create and open the isolated AITest scene first.",
                "OK");
            return;
        }

        GameObject existingKit = GameObject.Find(TestKitName);
        if (existingKit != null)
        {
            SecurityDetectionMeter existingMeter = existingKit.GetComponent<SecurityDetectionMeter>();
            AITestFeedbackHUD feedbackHUD = existingKit.GetComponent<AITestFeedbackHUD>();
            if (feedbackHUD == null)
            {
                feedbackHUD = Undo.AddComponent<AITestFeedbackHUD>(existingKit);
            }
            feedbackHUD.Configure(existingMeter);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorUtility.DisplayDialog(
                "AI test scene updated",
                "The detection meter is now visible during Play. Press F8 to toggle linked security cameras.",
                "OK");
            return;
        }

        GameObject floor = GameObject.Find(FloorName);
        if (floor == null)
        {
            EditorUtility.DisplayDialog("Test floor not found", "PlayerTest must contain an object named Test Floor.", "OK");
            return;
        }

        NavMeshSurface surface = floor.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = Undo.AddComponent<NavMeshSurface>(floor);
        }

        Undo.RecordObject(surface, "Build AI test NavMesh");
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);

        if (surface.navMeshData == null)
        {
            EditorUtility.DisplayDialog("NavMesh build failed", "Unity could not create navigation data for the test floor.", "OK");
            return;
        }

        GameObject root = new GameObject(TestKitName);
        Undo.RegisterCreatedObjectUndo(root, "Add guard test kit");

        PlayerState player = Object.FindAnyObjectByType<PlayerState>();
        DistractionThrower distraction = Object.FindAnyObjectByType<DistractionThrower>();
        SecurityDetectionMeter meter = Undo.AddComponent<SecurityDetectionMeter>(root);
        meter.SetPlayer(player);

        GameObject route = new GameObject("Guard Patrol Route");
        route.transform.SetParent(root.transform, false);
        GuardPatrolWaypoint[] patrolPoints =
        {
            CreatePatrolPoint(route.transform, "Patrol A", new Vector3(-7f, 0f, 7f)),
            CreatePatrolPoint(route.transform, "Patrol B", new Vector3(7f, 0f, 7f))
        };

        Vector3 spawn = FindNavMeshPoint(patrolPoints[0].transform.position);
        GameObject guard = new GameObject("Test Guard");
        guard.transform.SetParent(root.transform, true);
        guard.transform.position = spawn;
        Undo.RegisterCreatedObjectUndo(guard, "Add test guard");

        NavMeshAgent agent = Undo.AddComponent<NavMeshAgent>(guard);
        agent.radius = 0.4f;
        agent.height = 2f;
        agent.speed = 3.5f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.2f;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Guard Visual";
        visual.transform.SetParent(guard.transform, false);
        visual.transform.localPosition = Vector3.up;
        Collider visualCollider = visual.GetComponent<Collider>();
        Undo.DestroyObjectImmediate(visualCollider);
        SetGuardColor(visual.GetComponent<Renderer>());
        Undo.RegisterCreatedObjectUndo(visual, "Add guard visual");

        GuardAI guardAI = Undo.AddComponent<GuardAI>(guard);
        guardAI.Configure(patrolPoints, player, meter, distraction);

        CreateCamera(
            root.transform,
            "Security Camera",
            new Vector3(-10f, 2.2f, -8f),
            new Vector3(0f, 1f, 0f),
            SecurityCamera.CameraKind.SecurityCamera,
            player,
            meter);
        CreateCamera(
            root.transform,
            "Lobby Scanner",
            new Vector3(0f, 2.2f, -10f),
            new Vector3(0f, 1f, 0f),
            SecurityCamera.CameraKind.LobbyScanner,
            player,
            meter);

        AITestFeedbackHUD feedback = Undo.AddComponent<AITestFeedbackHUD>(root);
        feedback.Configure(meter);

        GameObject gameOverObject = new GameObject("AI Test Game Over Prototype");
        gameOverObject.transform.SetParent(root.transform, false);
        Undo.RegisterCreatedObjectUndo(gameOverObject, "Add Game Over prototype");
        GameOverPrototypeUI gameOverUI = Undo.AddComponent<GameOverPrototypeUI>(gameOverObject);
        AITestGameOverPrototype lossPrototype = Undo.AddComponent<AITestGameOverPrototype>(gameOverObject);
        lossPrototype.Configure(player, meter, gameOverUI);

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = guard;
        EditorUtility.DisplayDialog(
            "Guard test kit added",
            "Save AITest, then press Play. The Detection Meter is shown at the top left. Press F8 to toggle security cameras (the Lobby Scanner stays on). Game Over appears after three catches or when the 600-second timer ends; press F10 to preview it.",
            "OK");
    }

    private static GuardPatrolWaypoint CreatePatrolPoint(Transform parent, string pointName, Vector3 requestedPosition)
    {
        GameObject point = new GameObject(pointName);
        point.transform.SetParent(parent, false);
        point.transform.position = FindNavMeshPoint(requestedPosition);
        Undo.RegisterCreatedObjectUndo(point, "Add guard patrol point");
        return Undo.AddComponent<GuardPatrolWaypoint>(point);
    }

    private static void CreateCamera(
        Transform parent,
        string objectName,
        Vector3 position,
        Vector3 lookAt,
        SecurityCamera.CameraKind kind,
        PlayerState player,
        SecurityDetectionMeter meter)
    {
        GameObject cameraObject = new GameObject(objectName);
        cameraObject.transform.SetParent(parent, false);
        cameraObject.transform.position = position;
        cameraObject.transform.rotation = Quaternion.LookRotation(lookAt - position, Vector3.up);
        Undo.RegisterCreatedObjectUndo(cameraObject, "Add AI camera");

        SecurityCamera camera = Undo.AddComponent<SecurityCamera>(cameraObject);
        camera.ConfigureForTest(kind, player, meter);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Camera Body";
        body.transform.SetParent(cameraObject.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.15f, 0.15f);
        body.transform.localScale = new Vector3(0.45f, 0.3f, 0.7f);
        Undo.DestroyObjectImmediate(body.GetComponent<Collider>());

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        Renderer renderer = body.GetComponent<Renderer>();
        Color color = kind == SecurityCamera.CameraKind.LobbyScanner
            ? new Color(0.1f, 0.75f, 0.9f, 1f)
            : new Color(0.85f, 0.2f, 0.15f, 1f);
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        renderer.SetPropertyBlock(block);
        Undo.RegisterCreatedObjectUndo(body, "Add camera visual");
    }

    private static Vector3 FindNavMeshPoint(Vector3 requestedPosition)
    {
        Vector3 probe = requestedPosition + Vector3.up * 2f;
        return NavMesh.SamplePosition(probe, out NavMeshHit hit, 5f, NavMesh.AllAreas)
            ? hit.position
            : requestedPosition;
    }

    private static void SetGuardColor(Renderer renderer)
    {
        if (renderer == null)
        {
            return;
        }

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        Color color = new Color(0.65f, 0.12f, 0.12f, 1f);
        block.SetColor("_BaseColor", color);
        block.SetColor("_Color", color);
        renderer.SetPropertyBlock(block);
    }
}
