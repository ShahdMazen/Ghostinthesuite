using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Connects imported guard models, animations and camera meshes to the AI test scene.
/// </summary>
public static class AIImportedModelsSetup
{
    private const string ScenePath = "Assets/Scenes/AIPlaytest.unity";
    private static readonly string[] GuardModelPaths =
    {
        "Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_01.fbx",
        "Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_02.fbx",
        "Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_03.fbx"
    };
    private const string CameraPrefabPath = "Assets/AK Studio Art/Surveillance Camera/Prefabs/Surveillance Camera.prefab";
    private const string CameraLedOnPath = "Assets/AK Studio Art/Surveillance Camera/Materials/Surveillance Camera Led On.mat";
    private const string CameraLedOffPath = "Assets/AK Studio Art/Surveillance Camera/Materials/Surveillance Camera Led Off.mat";
    private const string GuardAnimatorPath = "Assets/Characters/Guards/GuardAnimator.controller";
    private const string IdleAnimationPath = "Assets/Characters/Player/Animations/Ch33_nonPBR@Breathing Idle.fbx";
    private const string WalkAnimationPath = "Assets/Characters/Player/Animations/Ch33_nonPBR@Walking.fbx";
    private const string RunAnimationPath = "Assets/Characters/Player/Animations/Ch33_nonPBR@Running.fbx";
    private const string UrpMaterialFolder = "Assets/Characters/Guards/Materials";

    [MenuItem("Tools/AI/Apply Imported Guard and Camera Models")]
    private static void ApplyImportedModels()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Stop Play Mode", "Stop Play Mode before applying imported models.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        GameObject[] guardModelAssets = GuardModelPaths
            .Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path))
            .ToArray();
        GameObject cameraPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CameraPrefabPath);
        Material cameraLedOn = AssetDatabase.LoadAssetAtPath<Material>(CameraLedOnPath);
        Material cameraLedOff = AssetDatabase.LoadAssetAtPath<Material>(CameraLedOffPath);
        Avatar[] guardAvatars = GuardModelPaths
            .Select(path => AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Avatar>()
                .FirstOrDefault(avatar => avatar != null && avatar.isValid && avatar.isHuman))
            .ToArray();
        AnimationClip idleClip = LoadAnimationClip(IdleAnimationPath);
        AnimationClip walkClip = LoadAnimationClip(WalkAnimationPath);
        AnimationClip runClip = LoadAnimationClip(RunAnimationPath);

        if (guardModelAssets.Any(asset => asset == null) || guardAvatars.Any(avatar => avatar == null) ||
            cameraPrefabAsset == null || cameraLedOn == null || cameraLedOff == null ||
            idleClip == null || walkClip == null || runClip == null)
        {
            EditorUtility.DisplayDialog(
                "Imported assets not ready",
                "Unity must finish importing the Bodyguards model, the Surveillance Camera prefab, and the Idle/Walking/Running player clips before setup.",
                "OK");
            return;
        }

        if (Shader.Find("Universal Render Pipeline/Lit") == null)
        {
            EditorUtility.DisplayDialog(
                "URP Lit shader not found",
                "The project's Universal Render Pipeline/Lit shader is unavailable. The project must finish importing URP before model setup.",
                "OK");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            EditorUtility.DisplayDialog(
                "AIPlaytest not found",
                "Create the two-floor playtest first with Tools > AI > Create Two-Floor Playtest.",
                "OK");
            return;
        }

        AnimatorController guardController = GetOrCreateGuardController(idleClip, walkClip, runClip);
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GuardAI[] guards = Object.FindObjectsByType<GuardAI>();
        SecurityCamera[] cameras = Object.FindObjectsByType<SecurityCamera>();

        if (guards.Length == 0 || cameras.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "AIPlaytest setup incomplete",
                "The scene needs at least one GuardAI and one SecurityCamera. Recreate the two-floor playtest and try again.",
                "OK");
            return;
        }

        for (int i = 0; i < guards.Length; i++)
        {
            int modelIndex = i % guardModelAssets.Length;
            ReplaceGuardVisual(guards[i], guardModelAssets[modelIndex], guardAvatars[modelIndex], guardController);
        }

        foreach (SecurityCamera camera in cameras)
        {
            ReplaceCameraVisual(camera, cameraPrefabAsset, cameraLedOn, cameraLedOff);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = guards[0].gameObject;
        EditorUtility.DisplayDialog(
            "AIPlaytest models applied",
            $"Replaced {guards.Length} capsule guard(s) with varied Bodyguards models and applied Humanoid Idle/Walk/Run animations. Replaced {cameras.Length} camera test shapes; each head now sweeps and its LED reflects enabled/disabled state. The setup is saved in AIPlaytest only.",
            "OK");
    }

    private static void ReplaceGuardVisual(
        GuardAI guard,
        GameObject modelAsset,
        Avatar guardAvatar,
        AnimatorController controller)
    {
        Transform oldCapsule = guard.transform.Find("Guard Visual");
        if (oldCapsule != null)
        {
            Undo.DestroyObjectImmediate(oldCapsule.gameObject);
        }

        Transform oldModel = guard.transform.Find("Guard Model");
        if (oldModel != null)
        {
            Undo.DestroyObjectImmediate(oldModel.gameObject);
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        Undo.RegisterCreatedObjectUndo(model, "Add bodyguard model");
        model.name = "Guard Model";
        model.transform.SetParent(guard.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        ConvertRendererMaterials(model);

        Animator animator = model.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(model);
        }

        animator.avatar = guardAvatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        guard.SetAnimator(animator);
        EditorUtility.SetDirty(guard);
    }

    private static void ReplaceCameraVisual(
        SecurityCamera camera,
        GameObject cameraPrefabAsset,
        Material ledOn,
        Material ledOff)
    {
        Transform oldPlaceholder = camera.transform.Find("Camera Body");
        if (oldPlaceholder != null)
        {
            Undo.DestroyObjectImmediate(oldPlaceholder.gameObject);
        }

        Transform oldModel = camera.transform.Find("Surveillance Camera Visual");
        if (oldModel != null)
        {
            Undo.DestroyObjectImmediate(oldModel.gameObject);
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefabAsset);
        Undo.RegisterCreatedObjectUndo(model, "Add surveillance camera model");
        model.name = "Surveillance Camera Visual";
        model.transform.SetParent(camera.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        ConvertRendererMaterials(model);

        Transform pivot = model.transform.Find("Base/Camera");
        Renderer indicatorRenderer = null;
        int indicatorMaterialIndex = 0;
        if (pivot != null)
        {
            foreach (Renderer renderer in pivot.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null && materials[i].name.Contains("Led On"))
                    {
                        indicatorRenderer = renderer;
                        indicatorMaterialIndex = i;
                        break;
                    }
                }

                if (indicatorRenderer != null)
                {
                    break;
                }
            }
        }

        camera.ConfigureVisuals(
            pivot,
            indicatorRenderer,
            indicatorMaterialIndex,
            ConvertToUrpMaterial(ledOn),
            ConvertToUrpMaterial(ledOff));
        EditorUtility.SetDirty(camera);
    }

    private static void ConvertRendererMaterials(GameObject visualRoot)
    {
        foreach (Renderer renderer in visualRoot.GetComponentsInChildren<Renderer>(true))
        {
            Material[] sourceMaterials = renderer.sharedMaterials;
            Material[] convertedMaterials = new Material[sourceMaterials.Length];
            bool changed = false;
            for (int i = 0; i < sourceMaterials.Length; i++)
            {
                convertedMaterials[i] = ConvertToUrpMaterial(sourceMaterials[i]);
                changed |= convertedMaterials[i] != sourceMaterials[i];
            }

            if (changed)
            {
                renderer.sharedMaterials = convertedMaterials;
                EditorUtility.SetDirty(renderer);
            }
        }
    }

    private static Material ConvertToUrpMaterial(Material source)
    {
        if (source == null)
        {
            return null;
        }

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (source.shader == urpLit)
        {
            return source;
        }

        EnsureMaterialFolder();
        string path = $"{UrpMaterialFolder}/{source.name}_URP.mat";
        Material converted = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (converted == null)
        {
            converted = new Material(urpLit) { name = $"{source.name}_URP" };
            AssetDatabase.CreateAsset(converted, path);
        }
        else
        {
            converted.shader = urpLit;
        }

        CopyTexture(source, converted, "_MainTex", "_BaseMap");
        CopyColor(source, converted, "_Color", "_BaseColor", Color.white);
        CopyTexture(source, converted, "_BumpMap", "_BumpMap");
        CopyTexture(source, converted, "_OcclusionMap", "_OcclusionMap");
        CopyTexture(source, converted, "_EmissionMap", "_EmissionMap");
        CopyTexture(source, converted, "_MetallicGlossMap", "_MetallicGlossMap");
        CopyTexture(source, converted, "_SpecGlossMap", "_SpecGlossMap");
        CopyColor(source, converted, "_EmissionColor", "_EmissionColor", Color.black);
        CopyColor(source, converted, "_SpecColor", "_SpecColor", new Color(0.2f, 0.2f, 0.2f, 1f));
        CopyFloat(source, converted, "_BumpScale", "_BumpScale");
        CopyFloat(source, converted, "_OcclusionStrength", "_OcclusionStrength");
        CopyFloat(source, converted, "_Glossiness", "_Smoothness");
        CopyFloat(source, converted, "_GlossMapScale", "_Smoothness");
        CopyFloat(source, converted, "_Metallic", "_Metallic");

        bool specularWorkflow = source.HasProperty("_SpecGlossMap") && source.GetTexture("_SpecGlossMap") != null;
        if (converted.HasProperty("_WorkflowMode"))
        {
            converted.SetFloat("_WorkflowMode", specularWorkflow ? 1f : 0f);
        }
        SetKeyword(converted, "_SPECULAR_SETUP", specularWorkflow);
        SetKeyword(converted, "_NORMALMAP", source.GetTexture("_BumpMap") != null);
        SetKeyword(converted, "_SPECGLOSSMAP", specularWorkflow);
        SetKeyword(converted, "_METALLICSPECGLOSSMAP", !specularWorkflow && source.GetTexture("_MetallicGlossMap") != null);
        SetKeyword(converted, "_OCCLUSIONMAP", source.GetTexture("_OcclusionMap") != null);
        SetKeyword(converted, "_EMISSION", source.IsKeywordEnabled("_EMISSION"));
        converted.renderQueue = source.renderQueue;
        EditorUtility.SetDirty(converted);
        return converted;
    }

    private static void CopyTexture(Material source, Material target, string sourceProperty, string targetProperty)
    {
        if (!source.HasProperty(sourceProperty) || !target.HasProperty(targetProperty))
        {
            return;
        }

        target.SetTexture(targetProperty, source.GetTexture(sourceProperty));
        target.SetTextureScale(targetProperty, source.GetTextureScale(sourceProperty));
        target.SetTextureOffset(targetProperty, source.GetTextureOffset(sourceProperty));
    }

    private static void CopyColor(Material source, Material target, string sourceProperty, string targetProperty, Color fallback)
    {
        if (target.HasProperty(targetProperty))
        {
            target.SetColor(targetProperty, source.HasProperty(sourceProperty) ? source.GetColor(sourceProperty) : fallback);
        }
    }

    private static void CopyFloat(Material source, Material target, string sourceProperty, string targetProperty)
    {
        if (source.HasProperty(sourceProperty) && target.HasProperty(targetProperty))
        {
            target.SetFloat(targetProperty, source.GetFloat(sourceProperty));
        }
    }

    private static void SetKeyword(Material material, string keyword, bool enabled)
    {
        if (enabled)
        {
            material.EnableKeyword(keyword);
        }
        else
        {
            material.DisableKeyword(keyword);
        }
    }

    private static void EnsureMaterialFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Characters/Guards"))
        {
            AssetDatabase.CreateFolder("Assets/Characters", "Guards");
        }

        if (!AssetDatabase.IsValidFolder(UrpMaterialFolder))
        {
            AssetDatabase.CreateFolder("Assets/Characters/Guards", "Materials");
        }
    }

    private static AnimationClip LoadAnimationClip(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(clip => clip != null && clip.length > 0f && !clip.name.StartsWith("__preview__"));
    }

    private static AnimatorController GetOrCreateGuardController(
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip runClip)
    {
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(GuardAnimatorPath);
        if (existing != null)
        {
            return existing;
        }

        EnsureMaterialFolder();

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(GuardAnimatorPath);
        controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsInvestigating", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsChasing", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in stateMachine.states)
        {
            stateMachine.RemoveState(child.state);
        }

        BlendTree locomotion = new BlendTree
        {
            name = "Guard Locomotion",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "MoveSpeed",
            useAutomaticThresholds = false
        };
        locomotion.AddChild(idleClip, 0f);
        locomotion.AddChild(walkClip, 3f);
        locomotion.AddChild(runClip, 6f);
        AssetDatabase.AddObjectToAsset(locomotion, controller);

        AnimatorState locomotionState = stateMachine.AddState("Guard Locomotion");
        locomotionState.motion = locomotion;
        stateMachine.defaultState = locomotionState;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }
}
