#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Captures the facility from preset viewpoints for the project documentation.</summary>
public static class LevelScreenshotCapture
{
    public const string OutputDirectory = "Documentation/Screenshots";
    private const int Width = 1280;
    private const int Height = 720;

    [MenuItem("Tools/Level/4. Re-bake NavMesh")]
    public static void RebakeNavMesh()
    {
        NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            Debug.LogError("[Level] No NavMeshSurface found in the open scene.");
            return;
        }

        surface.BuildNavMesh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Level] NavMesh re-baked successfully.");
    }

    [MenuItem("Tools/Level/5. Re-bake Lighting")]
    public static void RebakeLighting()
    {
        Lightmapping.Bake();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Level] Lighting re-baked successfully.");
    }

    [MenuItem("Tools/Level/6. Capture Environment Screenshots")]
    public static void CaptureAll()
    {
        Scene scene = EditorSceneManager.OpenScene(MainLevelSceneBuilder.ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError($"[Level] Could not open {MainLevelSceneBuilder.ScenePath}");
            return;
        }

        Directory.CreateDirectory(OutputDirectory);

        GameObject camGo = new GameObject("__ScreenshotCamera");
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 240f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.07f, 0.10f);

        RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;

        // 1. Overview (hide ceilings briefly so the entire 6-zone floorplan reads cleanly)
        List<GameObject> hiddenCeilings = ToggleCeilings(false);
        CaptureShot(cam, rt, tex, "01_overview_topdown.png",
            new Vector3(0f, 52f, 8f), new Vector3(0f, 0f, 41f), 58f);
        ToggleCeilings(true, hiddenCeilings);

        // 2. Cold Corporate Lobby
        CaptureShot(cam, rt, tex, "02_lobby_cold.png",
            new Vector3(-7.6f, 2.5f, 2.2f), new Vector3(0.5f, 1.8f, 13.5f), 62f);

        // 3. Dim Corridors & Grand Staircase
        CaptureShot(cam, rt, tex, "03_corridors_dim.png",
            new Vector3(-1.4f, 2.1f, 17.5f), new Vector3(0.2f, 1.6f, 36.0f), 64f);

        // 4. Office Wing (West)
        CaptureShot(cam, rt, tex, "04_office_wing.png",
            new Vector3(-13.8f, 2.3f, 25.0f), new Vector3(-23.0f, 1.2f, 22.0f), 66f);

        // 5. Restricted Floor (Server Vault & Target File)
        CaptureShot(cam, rt, tex, "05_restricted_floor.png",
            new Vector3(-1.2f, 3.65f, 39.2f), new Vector3(0f, 2.65f, 52.2f), 64f);

        // 6. Final Corridor looking toward Extraction Bay EXIT sign
        CaptureShot(cam, rt, tex, "06_final_corridor_exit.png",
            new Vector3(1.1f, 3.55f, 57.5f), new Vector3(0f, 3.2f, 76.0f), 62f);

        // 7. Red Alarm State showcase in Server Vault / Restricted Floor
        ZoneLightingController ctrl = Object.FindFirstObjectByType<ZoneLightingController>();
        if (ctrl != null)
        {
            ctrl.EditorApplyAlarmPreview(true);
            CaptureShot(cam, rt, tex, "07_alarm_state.png",
                new Vector3(0.9f, 3.65f, 39.4f), new Vector3(0f, 2.75f, 52.2f), 64f);
            ctrl.EditorApplyAlarmPreview(false);
        }

        // Cleanup temporary camera & render target
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(camGo);

        AssetDatabase.Refresh();
        Debug.Log($"[Level] Saved 7 environment screenshots to {OutputDirectory}/");
    }

    private static void CaptureShot(
        Camera cam, RenderTexture rt, Texture2D tex, string fileName,
        Vector3 position, Vector3 lookTarget, float fov)
    {
        cam.fieldOfView = fov;
        cam.transform.position = position;
        cam.transform.LookAt(lookTarget, Vector3.up);
        cam.Render();

        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        tex.Apply();

        string fullPath = Path.Combine(OutputDirectory, fileName);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Debug.Log($"[Level] Captured {fullPath}");
    }

    private static List<GameObject> ToggleCeilings(bool visible, List<GameObject> explicitList = null)
    {
        if (explicitList != null)
        {
            for (int i = 0; i < explicitList.Count; i++)
            {
                if (explicitList[i] != null) explicitList[i].SetActive(visible);
            }
            return explicitList;
        }

        List<GameObject> ceilings = new List<GameObject>();
        MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            GameObject go = renderers[i].gameObject;
            if (go.name.Contains("Ceiling"))
            {
                go.SetActive(visible);
                ceilings.Add(go);
            }
        }
        return ceilings;
    }
}
#endif
