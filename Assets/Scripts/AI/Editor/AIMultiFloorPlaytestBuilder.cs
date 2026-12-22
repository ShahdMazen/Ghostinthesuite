using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Builds a two-floor patrol test so guards can follow the player up the ramp.</summary>
public static class AIMultiFloorPlaytestBuilder
{
    private const string SourceScenePath = "Assets/Scenes/AITest.unity";
    private const string PlaytestScenePath = "Assets/Scenes/AIPlaytest.unity";
    private const string ExtensionRootName = "Two-Floor Playtest Extension";

    [MenuItem("Tools/AI/Create Two-Floor Playtest")]
    private static void CreateTwoFloorPlaytest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Stop Play Mode", "Stop Play Mode before creating the playtest scene.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PlaytestScenePath) == null)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScenePath) == null)
            {
                EditorUtility.DisplayDialog(
                    "AITest scene not found",
                    "Create and save AITest first using Tools > AI > Create AI Test Scene.",
                    "OK");
                return;
            }

            if (!AssetDatabase.CopyAsset(SourceScenePath, PlaytestScenePath))
            {
                EditorUtility.DisplayDialog("Copy failed", "Unity could not create AIPlaytest.unity.", "OK");
                return;
            }

            AssetDatabase.Refresh();
        }

        Scene scene = EditorSceneManager.OpenScene(PlaytestScenePath, OpenSceneMode.Single);
        if (GameObject.Find(ExtensionRootName) != null)
        {
            EditorUtility.DisplayDialog(
                "Playtest already built",
                "AIPlaytest already has the two-floor extension. Open it and press Play to experiment.",
                "OK");
            return;
        }

        BuildExtension(scene);
    }

    private static void BuildExtension(Scene scene)
    {
        NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
        GameObject aiKit = GameObject.Find("AI Guard Test Kit");
        PlayerState player = Object.FindAnyObjectByType<PlayerState>();
        SecurityDetectionMeter meter = aiKit != null ? aiKit.GetComponent<SecurityDetectionMeter>() : null;
        DistractionThrower distraction = Object.FindAnyObjectByType<DistractionThrower>();

        if (surface == null || aiKit == null || player == null || meter == null)
        {
            EditorUtility.DisplayDialog(
                "AI test setup incomplete",
                "The source scene needs its AI Guard Test Kit, Detection Meter, player, and NavMeshSurface. Rebuild AITest first.",
                "OK");
            return;
        }

        AITestFeedbackHUD feedbackHUD = aiKit.GetComponent<AITestFeedbackHUD>();
        if (feedbackHUD == null)
        {
            feedbackHUD = Undo.AddComponent<AITestFeedbackHUD>(aiKit);
        }
        feedbackHUD.Configure(meter);

        GameObject extension = new GameObject(ExtensionRootName);
        Undo.RegisterCreatedObjectUndo(extension, "Create two-floor AI playtest");

        CreateUpperFloor(extension.transform);
        CreateUpperRoom(extension.transform);
        CreateStairVisuals(extension.transform);

        Undo.RecordObject(surface, "Bake two-floor playtest NavMesh");
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);

        if (surface.navMeshData == null)
        {
            Undo.DestroyObjectImmediate(extension);
            EditorUtility.DisplayDialog("NavMesh build failed", "Unity could not bake navigation for the two-floor scene.", "OK");
            return;
        }

        ReattachAgentsToNavMesh();

        CreateUpperRoomGuard(extension.transform, player, meter, distraction);
        CreateUpperLandingGuard(extension.transform, player, meter, distraction);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog(
            "Two-floor playtest ready",
            "AIPlaytest now has an upper floor, a ramp with stair visuals, an extra room, and two more patrolling guards. Press Play to try it.",
            "OK");
    }

    private static void CreateUpperFloor(Transform parent)
    {
        const float deckTop = 4.5f;
        const float deckThickness = 0.4f;
        const float deckCenterY = deckTop - deckThickness * 0.5f;
        Color deckColor = new Color(0.3f, 0.52f, 0.62f, 1f);

        // Leave a 4-unit opening for the ramp, then join it at the upper landing.
        CreateBlock(parent, "Upper Floor Landing", new Vector3(0f, deckCenterY, 7f), new Vector3(24f, deckThickness, 10f), deckColor);
        CreateBlock(parent, "Upper Floor West Wing", new Vector3(-11.375f, deckCenterY, -4f), new Vector3(1.25f, deckThickness, 12f), deckColor);
        CreateBlock(parent, "Upper Floor East Wing", new Vector3(3.375f, deckCenterY, -4f), new Vector3(17.25f, deckThickness, 12f), deckColor);

        // A continuous collider ramp connects the ground NavMesh to the upper landing.
        float rise = deckTop;
        float run = 12f;
        float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
        float rampLength = Mathf.Sqrt(rise * rise + run * run);
        float rampThickness = 0.4f;
        Vector3 rampNormal = new Vector3(0f, Mathf.Cos(angle * Mathf.Deg2Rad), -Mathf.Sin(angle * Mathf.Deg2Rad));
        Vector3 rampTopCenter = new Vector3(-8f, rise * 0.5f, -4f);
        Vector3 rampCenter = rampTopCenter - rampNormal * (rampThickness * 0.5f);
        GameObject ramp = CreateBlock(
            parent,
            "Walkable Stair Ramp",
            rampCenter,
            new Vector3(5.5f, rampThickness, rampLength),
            new Color(0.23f, 0.37f, 0.43f, 1f));
        ramp.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);
    }

    private static void CreateUpperRoom(Transform parent)
    {
        const float floorHeight = 4.5f;
        const float wallHeight = 3f;
        const float thickness = 0.25f;
        float wallY = floorHeight + wallHeight * 0.5f;
        Color wallColor = new Color(0.24f, 0.32f, 0.4f, 1f);

        CreateBlock(parent, "Upper Room West Wall", new Vector3(1f, wallY, 7f), new Vector3(thickness, wallHeight, 8f), wallColor);
        CreateBlock(parent, "Upper Room East Wall", new Vector3(10f, wallY, 7f), new Vector3(thickness, wallHeight, 8f), wallColor);
        CreateBlock(parent, "Upper Room North Wall", new Vector3(5.5f, wallY, 11f), new Vector3(9.25f, wallHeight, thickness), wallColor);

        // Leave a two-unit doorway in the south wall.
        CreateBlock(parent, "Upper Room Entry Wall Left", new Vector3(2.75f, wallY, 3f), new Vector3(3.5f, wallHeight, thickness), wallColor);
        CreateBlock(parent, "Upper Room Entry Wall Right", new Vector3(8.25f, wallY, 3f), new Vector3(3.5f, wallHeight, thickness), wallColor);

        CreateBlock(parent, "Upper Room Cover A", new Vector3(4f, floorHeight + 0.8f, 7f), new Vector3(1.2f, 1.6f, 0.9f), new Color(0.35f, 0.34f, 0.29f, 1f));
        CreateBlock(parent, "Upper Room Cover B", new Vector3(8f, floorHeight + 0.55f, 8.5f), new Vector3(1.4f, 1.1f, 1.2f), new Color(0.35f, 0.34f, 0.29f, 1f));
    }

    private static void CreateStairVisuals(Transform parent)
    {
        const int stepCount = 16;
        for (int i = 0; i < stepCount; i++)
        {
            float stepFraction = (i + 1f) / stepCount;
            float z = Mathf.Lerp(-10f, 2f, stepFraction);
            float y = Mathf.Lerp(0f, 4.5f, stepFraction);
            GameObject step = CreateBlock(
                parent,
                $"Stair Tread {i + 1:00}",
                new Vector3(-8f, y - 0.06f, z),
                new Vector3(5.3f, 0.12f, 0.66f),
                new Color(0.42f, 0.45f, 0.46f, 1f));
            Collider stepCollider = step.GetComponent<Collider>();
            if (stepCollider != null)
            {
                Object.DestroyImmediate(stepCollider);
            }
        }
    }

    private static void CreateUpperRoomGuard(Transform parent, PlayerState player, SecurityDetectionMeter meter, DistractionThrower distraction)
    {
        CreateGuard(
            parent,
            "Upper Room Guard",
            new[]
            {
                new Vector3(3f, 4.5f, 4.5f),
                new Vector3(8.5f, 4.5f, 4.5f),
                new Vector3(8.5f, 4.5f, 9.5f),
                new Vector3(3f, 4.5f, 9.5f)
            },
            player,
            meter,
            distraction,
            new Color(0.8f, 0.48f, 0.1f, 1f));
    }

    private static void CreateUpperLandingGuard(Transform parent, PlayerState player, SecurityDetectionMeter meter, DistractionThrower distraction)
    {
        CreateGuard(
            parent,
            "Upper Landing Guard",
            new[]
            {
                new Vector3(-4.5f, 4.5f, 4f),
                new Vector3(-1f, 4.5f, 4f),
                new Vector3(-1f, 4.5f, 10f),
                new Vector3(-4.5f, 4.5f, 10f)
            },
            player,
            meter,
            distraction,
            new Color(0.48f, 0.3f, 0.76f, 1f));
    }

    private static void CreateGuard(
        Transform parent,
        string guardName,
        Vector3[] requestedRoute,
        PlayerState player,
        SecurityDetectionMeter meter,
        DistractionThrower distraction,
        Color color)
    {
        GameObject route = new GameObject($"{guardName} Patrol Route");
        route.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(route, "Create upper patrol route");
        GuardPatrolWaypoint[] waypoints = new GuardPatrolWaypoint[requestedRoute.Length];

        for (int i = 0; i < requestedRoute.Length; i++)
        {
            GameObject point = new GameObject($"Waypoint {i + 1}");
            point.transform.SetParent(route.transform, false);
            point.transform.position = SampleUpperNavMesh(requestedRoute[i]);
            Undo.RegisterCreatedObjectUndo(point, "Create upper patrol waypoint");
            waypoints[i] = Undo.AddComponent<GuardPatrolWaypoint>(point);
        }

        GameObject guard = new GameObject(guardName);
        guard.transform.SetParent(parent, true);
        guard.transform.position = waypoints[0].transform.position;
        Undo.RegisterCreatedObjectUndo(guard, "Create additional guard");

        NavMeshAgent agent = Undo.AddComponent<NavMeshAgent>(guard);
        agent.radius = 0.4f;
        agent.height = 2f;
        agent.speed = 3f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.2f;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Guard Visual";
        visual.transform.SetParent(guard.transform, false);
        visual.transform.localPosition = Vector3.up;
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        SetColor(visual.GetComponent<Renderer>(), color);
        Undo.RegisterCreatedObjectUndo(visual, "Create guard visual");

        GuardAI guardAI = Undo.AddComponent<GuardAI>(guard);
        guardAI.Configure(waypoints, player, meter, distraction);
    }

    private static Vector3 SampleUpperNavMesh(Vector3 requestedPosition)
    {
        if (NavMesh.SamplePosition(requestedPosition, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) && hit.position.y > 3f)
        {
            return hit.position;
        }

        Debug.LogError($"No upper-floor NavMesh at {requestedPosition}. Check the ramp and floor colliders.");
        return requestedPosition;
    }

    private static void ReattachAgentsToNavMesh()
    {
        NavMeshAgent[] agents = Object.FindObjectsByType<NavMeshAgent>();
        foreach (NavMeshAgent agent in agents)
        {
            if (agent == null || !NavMesh.SamplePosition(agent.transform.position, out NavMeshHit hit, 2f, agent.areaMask))
            {
                continue;
            }

            agent.Warp(hit.position);
        }
    }

    private static GameObject CreateBlock(Transform parent, string objectName, Vector3 position, Vector3 scale, Color color)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = objectName;
        block.transform.SetParent(parent, false);
        block.transform.position = position;
        block.transform.localScale = scale;
        SetColor(block.GetComponent<Renderer>(), color);
        Undo.RegisterCreatedObjectUndo(block, $"Create {objectName}");
        return block;
    }

    private static void SetColor(Renderer renderer, Color color)
    {
        if (renderer == null)
        {
            return;
        }

        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_Color", color);
        renderer.SetPropertyBlock(properties);
    }
}
