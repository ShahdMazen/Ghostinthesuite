#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Sets up the player model and animation clips on the player prefab.</summary>
public static class MixamoPlayerSetup
{
    private const string CharacterPath = "Assets/Characters/Player/Model/Ch33_nonPBR.fbx";
    private const string AnimationFolder = "Assets/Characters/Player/Animations";
    private const string TextureFolder = "Assets/Characters/Player/Model/Ch33_nonPBR.fbm";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";
    private const string ControllerPath = "Assets/Characters/Player/PlayerAnimator.controller";

    [MenuItem("Tools/Player/Fix Mixamo Character Materials")]
    public static void FixMixamoCharacterMaterials()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

        ModelImporter importer = AssetImporter.GetAtPath(CharacterPath) as ModelImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog("Character import error", "Unity has not imported Ch33_nonPBR.fbx yet.", "OK");
            return;
        }

        EnsureAssetFolder(TextureFolder);
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.External;

        bool extracted = importer.ExtractTextures(TextureFolder);
        importer.SaveAndReimport();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        int textureCount = AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }).Length;
        EditorUtility.DisplayDialog(
            extracted && textureCount > 0 ? "Character materials refreshed" : "Texture extraction needs attention",
            extracted && textureCount > 0
                ? $"Extracted {textureCount} texture(s) and reimported the character materials. Check the Player prefab in Play mode."
                : "Unity did not extract any textures from Ch33_nonPBR.fbx. The FBX may need its source texture files next to it.",
            "OK");
    }

    [MenuItem("Tools/Player/Configure Mixamo Character")]
    public static void ConfigureMixamoCharacter()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

        if (!File.Exists(CharacterPath) || !File.Exists(PlayerPrefabPath))
        {
            EditorUtility.DisplayDialog(
                "Mixamo setup unavailable",
                "Could not find Ch33_nonPBR.fbx or the Player prefab. Check the files under Assets/Characters/Player and Assets/Prefabs/Player.",
                "OK");
            return;
        }

        ModelImporter characterImporter = AssetImporter.GetAtPath(CharacterPath) as ModelImporter;
        if (characterImporter == null)
        {
            EditorUtility.DisplayDialog("Character import error", "Unity has not imported the Mixamo character FBX yet.", "OK");
            return;
        }

        characterImporter.animationType = ModelImporterAnimationType.Human;
        characterImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        characterImporter.importAnimation = true;
        characterImporter.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        characterImporter.materialLocation = ModelImporterMaterialLocation.External;
        EnsureAssetFolder(TextureFolder);
        characterImporter.ExtractTextures(TextureFolder);
        characterImporter.SaveAndReimport();

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(CharacterPath)
            .OfType<Avatar>()
            .FirstOrDefault(candidate => candidate.isValid);
        if (avatar == null)
        {
            EditorUtility.DisplayDialog(
                "Avatar setup error",
                "Unity could not create a valid Humanoid Avatar from Ch33_nonPBR.fbx. Select that FBX and check its Rig tab.",
                "OK");
            return;
        }

        string[] animationPaths = Directory.GetFiles(AnimationFolder, "*.fbx")
            .Select(path => path.Replace('\\', '/'))
            .OrderBy(path => path)
            .ToArray();
        foreach (string animationPath in animationPaths)
        {
            ConfigureAnimationImporter(animationPath, avatar);
        }

        AnimationClip idle = LoadClip("Ch33_nonPBR@Breathing Idle.fbx");
        AnimationClip walk = LoadClip("Ch33_nonPBR@Walking.fbx");
        AnimationClip run = LoadClip("Ch33_nonPBR@Running.fbx");
        AnimationClip crouchIdle = LoadClip("Ch33_nonPBR@Crouched Sneaking Left.fbx");
        AnimationClip crouchWalk = LoadClip("Ch33_nonPBR@Crouched Walking.fbx");

        if (idle == null || walk == null || run == null || crouchIdle == null || crouchWalk == null)
        {
            EditorUtility.DisplayDialog(
                "Animation clips missing",
                "Unity could not load one or more required clips (Breathing Idle, Walking, Running, Crouched Sneaking Left, Crouched Walking). Wait for FBX import to finish, then run this menu again.",
                "OK");
            return;
        }

        AnimatorController animatorController = CreateAnimatorController(idle, walk, run, crouchIdle, crouchWalk);
        if (animatorController == null)
        {
            return;
        }

        InstallOnPlayerPrefab(avatar, animatorController);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Mixamo character ready",
            "The Ch33 character and locomotion animations are now on the Player prefab. Press Play: Shift runs, C crouches, and release movement for idle.",
            "OK");
    }

    private static void ConfigureAnimationImporter(string assetPath, Avatar avatar)
    {
        ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.importAnimation = true;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        bool loop = IsLoopingAnimation(Path.GetFileNameWithoutExtension(assetPath));
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loopTime = loop;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static bool IsLoopingAnimation(string clipName)
    {
        if (clipName.Contains("Start Walking") || clipName.Contains("Stop Walking"))
        {
            return false;
        }

        return clipName.Contains("Idle") ||
               clipName.Contains("Walking") ||
               clipName.Contains("Running") ||
               clipName.Contains("Crouched Sneaking");
    }

    private static AnimationClip LoadClip(string fileName)
    {
        string path = AnimationFolder + "/" + fileName;
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(clip => !clip.name.StartsWith("__preview__"));
    }

    private static AnimatorController CreateAnimatorController(
        AnimationClip idle,
        AnimationClip walk,
        AnimationClip run,
        AnimationClip crouchIdle,
        AnimationClip crouchWalk)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
        {
            if (!EditorUtility.DisplayDialog(
                    "Replace Player Animator?",
                    "PlayerAnimator.controller already exists. Replace it with the Mixamo locomotion setup?",
                    "Replace",
                    "Cancel"))
            {
                return null;
            }

            AssetDatabase.DeleteAsset(ControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);

        BlendTree standingTree = CreateBlendTree(controller, "Standing Locomotion", idle, walk, 4f, run, 8f);
        BlendTree crouchingTree = CreateBlendTree(controller, "Crouched Locomotion", crouchIdle, crouchWalk, 2f, null, 0f);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState standing = stateMachine.AddState("Standing");
        standing.motion = standingTree;
        stateMachine.defaultState = standing;

        AnimatorState crouching = stateMachine.AddState("Crouching");
        crouching.motion = crouchingTree;

        AnimatorStateTransition enterCrouch = standing.AddTransition(crouching);
        enterCrouch.hasExitTime = false;
        enterCrouch.duration = 0.12f;
        enterCrouch.AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching");

        AnimatorStateTransition leaveCrouch = crouching.AddTransition(standing);
        leaveCrouch.hasExitTime = false;
        leaveCrouch.duration = 0.12f;
        leaveCrouch.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCrouching");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static BlendTree CreateBlendTree(
        AnimatorController controller,
        string treeName,
        AnimationClip idle,
        AnimationClip walk,
        float walkThreshold,
        AnimationClip run,
        float runThreshold)
    {
        var tree = new BlendTree
        {
            name = treeName,
            blendType = BlendTreeType.Simple1D,
            blendParameter = "MoveSpeed",
            useAutomaticThresholds = false,
            hideFlags = HideFlags.HideInHierarchy
        };

        tree.AddChild(idle, 0f);
        tree.AddChild(walk, walkThreshold);
        if (run != null)
        {
            tree.AddChild(run, runThreshold);
        }

        AssetDatabase.AddObjectToAsset(tree, controller);
        EditorUtility.SetDirty(tree);
        return tree;
    }

    private static void InstallOnPlayerPrefab(Avatar avatar, AnimatorController animatorController)
    {
        GameObject player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            Transform oldPlaceholder = player.transform.Find("Placeholder Body");
            if (oldPlaceholder != null)
            {
                Object.DestroyImmediate(oldPlaceholder.gameObject);
            }

            Transform oldCharacter = player.transform.Find("Mixamo Character");
            if (oldCharacter != null)
            {
                Object.DestroyImmediate(oldCharacter.gameObject);
            }

            GameObject characterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(characterAsset);
            character.name = "Mixamo Character";
            character.transform.SetParent(player.transform, false);
            character.transform.localPosition = Vector3.zero;
            character.transform.localRotation = Quaternion.identity;

            Animator animator = character.GetComponent<Animator>();
            if (animator == null)
            {
                animator = character.AddComponent<Animator>();
            }

            animator.avatar = avatar;
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;

            ThirdPersonPlayerController playerController = player.GetComponent<ThirdPersonPlayerController>();
            if (playerController != null)
            {
                SerializedObject serializedController = new SerializedObject(playerController);
                serializedController.FindProperty("animator").objectReferenceValue = animator;
                serializedController.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(player);
        }
    }

    private static void EnsureAssetFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);
        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureAssetFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }
}
#endif
