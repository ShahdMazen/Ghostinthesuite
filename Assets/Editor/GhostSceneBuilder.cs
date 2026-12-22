using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ghost.EditorTools
{
    /// <summary>
    /// Rebuilds the menu scenes and the shared mission UI prefab from the project artwork.
    /// </summary>
    public static class GhostSceneBuilder
    {
        const string SpriteRoot = "Assets/Sprites";
        const string AudioCatalogPath = "Assets/Resources/AudioCatalog.asset";
        const string PrefabPath = "Assets/Prefabs/UI/MissionUIRoot.prefab";

        static TMP_FontAsset defaultFont;
        static Sprite panelFrame;
        static Sprite cardFrame;
        static Sprite buttonFrame;
        static Sprite meterBg;
        static Sprite meterFill;
        static Sprite vignetteSprite;
        static Sprite scanlinesSprite;
        static Sprite menuBackdrop;
        static Sprite corridorStandin;

        static Sprite iconEye;
        static Sprite iconChance;
        static Sprite iconClock;
        static Sprite iconKeycard;
        static Sprite iconClue;
        static Sprite iconSafe;
        static Sprite iconCamera;
        static Sprite iconFile;
        static Sprite iconDistraction;
        static Sprite iconAbility;
        static Sprite iconSupport;
        static Sprite iconWeapon;

        [MenuItem("Ghost/Rebuild UI Scenes & Prefabs")]
        public static void RebuildAll()
        {
            GhostSpriteGenerator.GenerateAllSprites();
            ConfigureSprites();
            BuildAudioCatalog();
            LoadResources();

            GameObject missionPrefab = BuildMissionUIRootPrefab();
            BuildMainMenuScene();
            BuildMissionScene(missionPrefab);
            BuildPausePreviewScene();
            BuildEndPreviewScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Ghost] Rebuilt AudioCatalog, MissionUIRoot prefab, and all 4 scenes.");
        }

        public static void RebuildAllCli()
        {
            RebuildAll();
        }

        static void ConfigureSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }

                string file = Path.GetFileNameWithoutExtension(path);
                if (file == "panel_frame" || file == "card_frame" || file == "button_frame")
                {
                    Vector4 border = new Vector4(18f, 18f, 18f, 18f);
                    if (importer.spriteBorder != border)
                    {
                        importer.spriteBorder = border;
                        dirty = true;
                    }
                }
                if (file == "scanlines")
                {
                    if (importer.wrapMode != TextureWrapMode.Repeat)
                    {
                        importer.wrapMode = TextureWrapMode.Repeat;
                        dirty = true;
                    }
                }

                if (dirty) importer.SaveAndReimport();
            }
        }

        static void BuildAudioCatalog()
        {
            Directory.CreateDirectory("Assets/Resources");
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(AudioCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                AssetDatabase.CreateAsset(catalog, AudioCatalogPath);
            }

            catalog.MenuMusic = LoadClip("Assets/Audio/Music/menu_drone.wav");
            catalog.MissionMusic = LoadClip("Assets/Audio/Music/mission_pulse.wav");
            catalog.Alarm = LoadClip("Assets/Audio/SFX/alarm_loop.wav");
            catalog.FootstepWalkA = LoadClip("Assets/Audio/SFX/footstep_walk_a.wav");
            catalog.FootstepWalkB = LoadClip("Assets/Audio/SFX/footstep_walk_b.wav");
            catalog.FootstepCrouch = LoadClip("Assets/Audio/SFX/footstep_crouch.wav");
            catalog.FootstepRun = LoadClip("Assets/Audio/SFX/footstep_run.wav");
            catalog.UiHover = LoadClip("Assets/Audio/SFX/ui_hover.wav");
            catalog.UiClick = LoadClip("Assets/Audio/SFX/ui_click.wav");
            catalog.UiConfirm = LoadClip("Assets/Audio/SFX/ui_confirm.wav");
            catalog.UiBack = LoadClip("Assets/Audio/SFX/ui_back.wav");
            catalog.StingWin = LoadClip("Assets/Audio/SFX/sting_win.wav");
            catalog.StingLose = LoadClip("Assets/Audio/SFX/sting_lose.wav");

            EditorUtility.SetDirty(catalog);
        }

        static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        static void LoadResources()
        {
            defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            panelFrame = LoadSprite("Assets/Sprites/UI/panel_frame.png");
            cardFrame = LoadSprite("Assets/Sprites/UI/card_frame.png");
            buttonFrame = LoadSprite("Assets/Sprites/UI/button_frame.png");
            meterBg = LoadSprite("Assets/Sprites/UI/meter_bg.png");
            meterFill = LoadSprite("Assets/Sprites/UI/meter_fill.png");
            vignetteSprite = LoadSprite("Assets/Sprites/UI/vignette_alarm.png");
            scanlinesSprite = LoadSprite("Assets/Sprites/UI/scanlines.png");
            menuBackdrop = LoadSprite("Assets/Sprites/Backgrounds/menu_backdrop.png");
            corridorStandin = LoadSprite("Assets/Sprites/Backgrounds/corridor_standin.png");

            iconEye = LoadSprite("Assets/Sprites/Icons/icon_eye.png");
            iconChance = LoadSprite("Assets/Sprites/Icons/icon_chance.png");
            iconClock = LoadSprite("Assets/Sprites/Icons/icon_clock.png");
            iconKeycard = LoadSprite("Assets/Sprites/Icons/icon_keycard.png");
            iconClue = LoadSprite("Assets/Sprites/Icons/icon_clue.png");
            iconSafe = LoadSprite("Assets/Sprites/Icons/icon_safe.png");
            iconCamera = LoadSprite("Assets/Sprites/Icons/icon_camera.png");
            iconFile = LoadSprite("Assets/Sprites/Icons/icon_file.png");
            iconDistraction = LoadSprite("Assets/Sprites/Icons/icon_distraction.png");
            iconAbility = LoadSprite("Assets/Sprites/Icons/icon_ability.png");
            iconSupport = LoadSprite("Assets/Sprites/Icons/icon_support.png");
            iconWeapon = LoadSprite("Assets/Sprites/Icons/icon_weapon.png");
        }

        static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        // MAIN MENU SCENE
        static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCameraAndEventSystem();

            GameObject canvasGo = CreateUICanvas("MainMenuCanvas", 0);
            var controller = canvasGo.AddComponent<MainMenuController>();

            // Backdrop with parallax container
            RectTransform bgHolder = CreateRect("BackdropHolder", canvasGo.transform);
            Stretch(bgHolder, -24f, -24f, 24f, 24f);
            Image backdropImage = bgHolder.gameObject.AddComponent<Image>();
            backdropImage.sprite = menuBackdrop;
            backdropImage.color = Color.white;
            backdropImage.preserveAspect = false;
            controller.BackdropTransform = bgHolder;

            // Scanline overlay
            RectTransform scanRect = CreateRect("Scanlines", canvasGo.transform);
            Stretch(scanRect);
            RawImage scanRaw = scanRect.gameObject.AddComponent<RawImage>();
            if (scanlinesSprite != null) scanRaw.texture = scanlinesSprite.texture;
            scanRaw.color = new Color(1f, 1f, 1f, 0.25f);
            scanRaw.uvRect = new Rect(0f, 0f, 30f, 18f);
            scanRaw.raycastTarget = false;

            // Persistent Top Header Bar
            RectTransform topBar = CreateRect("TopHeader", canvasGo.transform);
            AnchorTopStretch(topBar, 0f, 62f);
            Image topBg = topBar.gameObject.AddComponent<Image>();
            topBg.color = new Color(0.03f, 0.05f, 0.09f, 0.80f);
            AddText(topBar, "TagLeft", "GHOST IN THE SUITE  ·  BUILD v1.0", 14f, UITheme.TextMuted, TextAlignmentOptions.Left, 48f, 0f, -400f, 0f, 4f);
            AddText(topBar, "TagRight", "INFILTRATE   /   UNCOVER   /   DISAPPEAR", 14f, UITheme.AccentCyan, TextAlignmentOptions.Right, 400f, 0f, -48f, 0f, 4f);

            // Title screen
            CanvasGroup titleGroup = CreatePanelGroup("TitlePanel", canvasGo.transform);
            RectTransform titleCard = CreatePanelBox("HeroCard", titleGroup.transform, new Vector2(88f, -150f), new Vector2(680f, 700f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgPanel, panelFrame);

            AddAccentLine(titleCard, new Vector2(0f, 0f), new Vector2(6f, 700f), UITheme.AccentCyan);
            AddTextRect(titleCard, "OpTag", "OPERATION // LEVEL 1", new Vector2(44f, -46f), new Vector2(580f, 28f), 15f, UITheme.AccentCyan, TextAlignmentOptions.Left, 5f);
            AddTextRect(titleCard, "GameTitle", "GHOST IN\nTHE SUITE", new Vector2(42f, -86f), new Vector2(590f, 165f), 64f, UITheme.TextPrimary, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            AddTextRect(titleCard, "Subtitle", "THE RESTRICTED OFFICE", new Vector2(44f, -258f), new Vector2(580f, 34f), 22f, UITheme.AccentAmber, TextAlignmentOptions.Left, 4f, FontStyles.Bold);
            AddTextRect(titleCard, "Flavor",
                "A stealth & puzzle infiltration thriller.\nOne ability. Three chances. 600 seconds until lockdown.\nObserve patrols, bypass cameras, crack the safe, and vanish.",
                new Vector2(44f, -310f), new Vector2(580f, 100f), 17f, UITheme.TextSecondary, TextAlignmentOptions.Left);

            controller.StartMissionButton = CreateStyledButton(titleCard, "StartButton", "START MISSION", new Vector2(44f, -445f), new Vector2(360f, 62f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Confirm, true);
            controller.SettingsButton = CreateStyledButton(titleCard, "SettingsButton", "SETTINGS", new Vector2(44f, -523f), new Vector2(360f, 54f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click);
            controller.QuitButton = CreateStyledButton(titleCard, "QuitButton", "QUIT", new Vector2(44f, -593f), new Vector2(360f, 54f), new Color(0.28f, 0.11f, 0.13f, 0.96f), UITheme.TextPrimary, UiSound.Back);
            controller.TitlePanel = titleGroup;

            // Mission briefing
            CanvasGroup briefGroup = CreatePanelGroup("BriefingPanel", canvasGo.transform);
            RectTransform briefBox = CreateCenteredBox("BriefingCard", briefGroup.transform, new Vector2(1060f, 680f), UITheme.BgPanel, panelFrame);
            AddTextRect(briefBox, "Header", "MISSION BRIEFING  ·  LEVEL 1: THE RESTRICTED OFFICE", new Vector2(40f, -34f), new Vector2(980f, 36f), 24f, UITheme.AccentCyan, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            AddTextRect(briefBox, "Goal",
                "PRIMARY OBJECTIVE: Unlock the safe, take the file from the Server Vault and escape through the Emergency Exit Door before the 600s Lockdown Countdown ends or all 3 Chances are lost.",
                new Vector2(40f, -84f), new Vector2(980f, 62f), 17f, UITheme.TextPrimary, TextAlignmentOptions.Left);

            // One column for each phase of the mission
            CreateBriefColumn(briefBox, "Sub1", "1 · INFILTRATE", "· Pass Lobby Scanner & Receptionist\n· Slip past patrolling guards\n· Search Office Wing for Keycard\n· Unlock the Restricted Floor door", new Vector2(40f, -172f), UITheme.AccentCyan);
            CreateBriefColumn(briefBox, "Sub2", "2 · THE FILE", "· Find Fragment A, B & File Location\n· Assemble the 4-digit Safe Code\n· Hold Security Panel (4s -> 40s dark)\n· Extract the Confidential File", new Vector2(375f, -172f), UITheme.AccentAmber);
            CreateBriefColumn(briefBox, "Sub3", "3 · ESCAPE", "· Cross the Final Corridor unseen\n· Avoid guard & camera sweeps\n· Reach Emergency Exit with File\n· Score: Time + Chances + Decoys", new Vector2(710f, -172f), UITheme.AccentEmerald);

            AddTextRect(briefBox, "RulesBar",
                "KEY RULES:   CHANCES = 3   |   DISTRACTIONS = 3 (+1 PICKUP)   |   DETECTION 40+ SUSPICIOUS / 70+ ALERT / 100 CAUGHT (20s ALARM)",
                new Vector2(40f, -518f), new Vector2(980f, 44f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Center);

            controller.BriefingBackButton = CreateStyledButton(briefBox, "BackBtn", "BACK", new Vector2(40f, -588f), new Vector2(220f, 54f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Back);
            controller.BriefingContinueButton = CreateStyledButton(briefBox, "ProceedBtn", "CHOOSE ONE ABILITY", new Vector2(680f, -588f), new Vector2(340f, 56f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Confirm, true);
            controller.BriefingPanel = briefGroup;

            // Ability selection
            CanvasGroup bundleGroup = CreatePanelGroup("BundlePanel", canvasGo.transform);
            RectTransform bundleBox = CreateCenteredBox("BundleContainer", bundleGroup.transform, new Vector2(1460f, 780f), UITheme.BgPanel, panelFrame);
            var bundleCtrl = bundleGroup.gameObject.AddComponent<BundleSelectController>();

            AddTextRect(bundleBox, "Title", "CHOOSE YOUR LOADOUT", new Vector2(44f, -30f), new Vector2(820f, 40f), 28f, UITheme.TextPrimary, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            AddTextRect(bundleBox, "Subtitle", "Pick one ability. Press Q once to clear detection and activate its effect.", new Vector2(44f, -72f), new Vector2(1260f, 28f), 16f, UITheme.TextSecondary, TextAlignmentOptions.Left);

            float cardWidth = 430f;
            float gap = 36f;
            float startX = 48f;
            for (int i = 0; i < 3; i++)
            {
                float x = startX + i * (cardWidth + gap);
                bundleCtrl.Cards[i] = CreateBundleCard(bundleBox, $"BundleCard_{i}", new Vector2(x, -120f), new Vector2(cardWidth, 515f));
            }

            bundleCtrl.SelectedSummaryText = AddTextRect(bundleBox, "Summary", "", new Vector2(48f, -654f), new Vector2(1360f, 34f), 16f, UITheme.TextPrimary, TextAlignmentOptions.Left);
            bundleCtrl.BackButton = CreateStyledButton(bundleBox, "BackBtn", "BACK", new Vector2(48f, -700f), new Vector2(200f, 52f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Back);
            bundleCtrl.RerollButton = CreateStyledButton(bundleBox, "RerollBtn", "REROLL BUNDLES", new Vector2(270f, -700f), new Vector2(250f, 52f), UITheme.BgElevated, UITheme.AccentAmber, UiSound.Click);
            bundleCtrl.DeployButton = CreateStyledButton(bundleBox, "DeployBtn", "DEPLOY TO LEVEL 1", new Vector2(1070f, -700f), new Vector2(340f, 54f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Confirm, true);

            controller.BundlePanel = bundleGroup;
            controller.BundleSelect = bundleCtrl;

            // Settings
            CanvasGroup settingsGroup = CreatePanelGroup("SettingsPanel", canvasGo.transform);
            controller.SettingsController = BuildSettingsCard(settingsGroup.transform, "SETTINGS", out _);
            controller.SettingsPanel = settingsGroup;

            // Draw the quit prompt last so it covers the other panels.
            controller.QuitConfirm = BuildQuitConfirmOverlay(canvasGo.transform);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main Menu.unity");
        }

        // MISSION UI ROOT PREFAB & MISSION SCENE
        static GameObject BuildMissionUIRootPrefab()
        {
            Directory.CreateDirectory("Assets/Prefabs/UI");
            GameObject root = new GameObject("MissionUIRoot");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            var sessionCtrl = root.AddComponent<MissionSessionController>();

            // The preview backdrop is hidden when the level supplies its own geometry.
            GameObject standIn = new GameObject("StandInCorridorBackdrop");
            standIn.transform.SetParent(root.transform, false);
            RectTransform standInRect = standIn.AddComponent<RectTransform>();
            Stretch(standInRect);
            Image standInImg = standIn.AddComponent<Image>();
            standInImg.sprite = corridorStandin;
            standInImg.color = Color.white;
            standInImg.raycastTarget = false;
            AddText(standInRect, "PreviewWatermark", "UI PREVIEW MODE · DROP LevelPresent IN LEVEL SCENE TO HIDE", 13f, new Color(1f, 1f, 1f, 0.32f), TextAlignmentOptions.BottomRight, 400f, 14f, -24f, -14f, 2f);
            sessionCtrl.StandInBackdrop = standIn;

            // 1. HUD Layer
            var hud = BuildHudLayer(root.transform);

            // Safe keypad
            sessionCtrl.SafePanel = BuildSafePanelOverlay(root.transform);

            // 3. Pause Menu Overlay (below Objectives & Quit so modals stack cleanly)
            var pause = BuildPauseOverlay(root.transform, null, null, standalone: false);
            sessionCtrl.PauseMenu = pause;

            // 4. Objectives Overlay (above Pause)
            var objectives = BuildObjectivesOverlay(root.transform);
            sessionCtrl.ObjectivesScreen = objectives;
            pause.ObjectivesScreen = objectives;

            // 5. Win / Lose Results Screen
            var results = BuildResultsOverlay(root.transform, null, standalone: false);

            // 6. Dev Test Sandbox Bar ([F1])
            sessionCtrl.DevTestBar = BuildDevTestBar(root.transform);

            // 7. Quit Confirmation Overlay (always topmost)
            var quitConfirm = BuildQuitConfirmOverlay(root.transform);
            pause.QuitConfirm = quitConfirm;
            results.QuitConfirm = quitConfirm;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        static MissionHudController BuildHudLayer(Transform parent)
        {
            GameObject hudObject = new GameObject("HUD");
            hudObject.transform.SetParent(parent, false);
            RectTransform hudRect = hudObject.AddComponent<RectTransform>();
            Stretch(hudRect);
            CanvasGroup hudGroup = hudObject.AddComponent<CanvasGroup>();

            var hud = hudObject.AddComponent<MissionHudController>();
            hud.HudGroup = hudGroup;

            // Full-screen detection/alarm vignette
            RectTransform vigRect = CreateRect("DetectionVignette", hudRect);
            Stretch(vigRect);
            Image vigImg = vigRect.gameObject.AddComponent<Image>();
            vigImg.sprite = vignetteSprite;
            vigImg.color = Color.clear;
            vigImg.raycastTarget = false;
            hud.ScreenVignette = vigImg;

            // TOP-LEFT: Detection Meter Card
            RectTransform detCard = CreatePanelBox("DetectionCard", hudRect, new Vector2(28f, -24f), new Vector2(360f, 108f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgPanel, panelFrame);
            AddIcon(detCard, "EyeIcon", iconEye, new Vector2(18f, -18f), new Vector2(26f, 26f), UITheme.AccentCyan);
            AddTextRect(detCard, "DetLabel", "DETECTION", new Vector2(52f, -16f), new Vector2(150f, 26f), 14f, UITheme.TextSecondary, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            hud.DetectionBandText = AddTextRect(detCard, "DetBand", "CALM", new Vector2(180f, -16f), new Vector2(105f, 26f), 14f, UITheme.AccentCyan, TextAlignmentOptions.Right, 2f, FontStyles.Bold);
            hud.DetectionPercentText = AddTextRect(detCard, "DetPct", "0%", new Vector2(286f, -14f), new Vector2(58f, 30f), 18f, UITheme.TextPrimary, TextAlignmentOptions.Right, 1f, FontStyles.Bold);

            RectTransform barBgRect = CreateRect("MeterBg", detCard);
            barBgRect.anchorMin = new Vector2(0f, 1f);
            barBgRect.anchorMax = new Vector2(0f, 1f);
            barBgRect.pivot = new Vector2(0f, 1f);
            barBgRect.anchoredPosition = new Vector2(18f, -54f);
            barBgRect.sizeDelta = new Vector2(324f, 26f);
            Image barBgImg = barBgRect.gameObject.AddComponent<Image>();
            barBgImg.sprite = meterBg;
            barBgImg.color = new Color(1f, 1f, 1f, 0.35f);

            RectTransform barFillRect = CreateRect("MeterFill", barBgRect);
            Stretch(barFillRect, 2f, 2f, -2f, -2f);
            Image barFillImg = barFillRect.gameObject.AddComponent<Image>();
            barFillImg.sprite = meterFill;
            barFillImg.type = Image.Type.Filled;
            barFillImg.fillMethod = Image.FillMethod.Horizontal;
            barFillImg.fillAmount = 0f;
            barFillImg.color = UITheme.AccentCyan;
            hud.DetectionFill = barFillImg;

            // TOP-CENTER: Countdown & Alarm Banner
            RectTransform timerCard = CreatePanelBox("CountdownCard", hudRect, new Vector2(0f, -24f), new Vector2(240f, 88f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), UITheme.BgPanel, panelFrame);
            AddIcon(timerCard, "ClockIcon", iconClock, new Vector2(18f, -14f), new Vector2(20f, 20f), UITheme.TextSecondary);
            AddTextRect(timerCard, "TimerTag", "LOCKDOWN", new Vector2(44f, -12f), new Vector2(170f, 24f), 13f, UITheme.TextSecondary, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            hud.CountdownText = AddTextRect(timerCard, "CountdownText", "10:00", new Vector2(16f, -34f), new Vector2(208f, 44f), 34f, UITheme.TextPrimary, TextAlignmentOptions.Center, 3f, FontStyles.Bold);

            RectTransform alarmRect = CreatePanelBox("AlarmBanner", hudRect, new Vector2(0f, -122f), new Vector2(440f, 40f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Color(0.32f, 0.05f, 0.07f, 0.92f), buttonFrame);
            hud.AlarmBanner = alarmRect.gameObject;
            hud.AlarmBannerText = AddTextRect(alarmRect, "AlarmText", "ALARM ACTIVE · DOORS LOCKED · 20s", new Vector2(12f, -4f), new Vector2(416f, 32f), 15f, UITheme.AccentRed, TextAlignmentOptions.Center, 2f, FontStyles.Bold);
            alarmRect.gameObject.SetActive(false);

            // TOP-RIGHT: Chances + Keycard/Clues/Safe/Cams/File Chips
            RectTransform statusCard = CreatePanelBox("StatusCard", hudRect, new Vector2(-28f, -24f), new Vector2(420f, 134f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), UITheme.BgPanel, panelFrame);
            AddTextRect(statusCard, "ChancesLabel", "CHANCES", new Vector2(20f, -14f), new Vector2(140f, 24f), 13f, UITheme.TextSecondary, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            for (int i = 0; i < 3; i++)
                hud.ChancePips[i] = AddIcon(statusCard, $"ChancePip_{i}", iconChance, new Vector2(150f + i * 32f, -14f), new Vector2(24f, 24f), UITheme.AccentCyan);
            hud.DistractionsText = AddTextRect(statusCard, "Distractions", "DECOYS: 3", new Vector2(265f, -14f), new Vector2(135f, 24f), 14f, UITheme.AccentAmber, TextAlignmentOptions.Right, 2f, FontStyles.Bold);

            hud.KeycardChipText = AddTextRect(statusCard, "ChipKeycard", "KEYCARD: --", new Vector2(20f, -52f), new Vector2(180f, 24f), 13f, UITheme.TextMuted, TextAlignmentOptions.Left, 1f, FontStyles.Bold);
            hud.CluesChipText = AddTextRect(statusCard, "ChipClues", "CLUES: 0/3", new Vector2(215f, -52f), new Vector2(185f, 24f), 13f, UITheme.TextMuted, TextAlignmentOptions.Right, 1f, FontStyles.Bold);
            hud.SafeChipText = AddTextRect(statusCard, "ChipSafe", "SAFE: LOCKED", new Vector2(20f, -78f), new Vector2(180f, 24f), 13f, UITheme.TextMuted, TextAlignmentOptions.Left, 1f, FontStyles.Bold);
            hud.CamerasChipText = AddTextRect(statusCard, "ChipCams", "CAMS: LIVE", new Vector2(215f, -78f), new Vector2(185f, 24f), 13f, UITheme.TextMuted, TextAlignmentOptions.Right, 1f, FontStyles.Bold);
            hud.FileChipText = AddTextRect(statusCard, "ChipFile", "FILE: --", new Vector2(20f, -104f), new Vector2(380f, 24f), 13f, UITheme.TextMuted, TextAlignmentOptions.Left, 1f, FontStyles.Bold);

            // BOTTOM-LEFT: Loadout & Ability Card
            RectTransform loadoutCard = CreatePanelBox("LoadoutCard", hudRect, new Vector2(28f, 24f), new Vector2(390f, 122f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), UITheme.BgPanel, panelFrame);
            hud.AbilityAccentBar = AddAccentLine(loadoutCard, new Vector2(0f, 0f), new Vector2(5f, 122f), UITheme.AccentCyan);
            AddIcon(loadoutCard, "AbIcon", iconAbility, new Vector2(18f, -14f), new Vector2(22f, 22f), UITheme.AccentCyan);
            hud.TierBadgeText = AddTextRect(loadoutCard, "TierBadge", "MEDIUM", new Vector2(300f, -14f), new Vector2(74f, 22f), 13f, UITheme.AccentAmber, TextAlignmentOptions.Right, 2f, FontStyles.Bold);
            hud.AbilityStatusText = AddTextRect(loadoutCard, "AbilityStatus", "[F] FREEZE · READY", new Vector2(46f, -14f), new Vector2(250f, 26f), 15f, UITheme.AccentCyan, TextAlignmentOptions.Left, 1f, FontStyles.Bold);
            hud.SupportText = AddTextRect(loadoutCard, "SupportLine", "SUPPORT: Route notes", new Vector2(20f, -52f), new Vector2(350f, 24f), 14f, UITheme.TextSecondary, TextAlignmentOptions.Left);
            hud.WeaponText = AddTextRect(loadoutCard, "WeaponLine", "WEAPON: Flash charge", new Vector2(20f, -80f), new Vector2(350f, 24f), 14f, UITheme.TextSecondary, TextAlignmentOptions.Left);

            // Group interaction prompts and objective updates below the player.
            RectTransform panelPill = CreatePanelBox("PanelStatusPill", hudRect, new Vector2(0f, 118f), new Vector2(360f, 34f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), UITheme.BgCard, buttonFrame);
            hud.PanelStatusText = AddTextRect(panelPill, "PanelStatusText", "Security panel ready", new Vector2(12f, -4f), new Vector2(336f, 26f), 14f, UITheme.AccentCyan, TextAlignmentOptions.Center, 1f, FontStyles.Bold);

            RectTransform interactPill = CreatePanelBox("InteractPromptPill", hudRect, new Vector2(0f, 158f), new Vector2(260f, 34f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), UITheme.BgElevated, buttonFrame);
            hud.InteractPromptPill = interactPill.gameObject;
            hud.InteractPromptText = AddTextRect(interactPill, "PromptText", "[ E ] Hold to interact", new Vector2(10f, -4f), new Vector2(240f, 26f), 14f, UITheme.TextPrimary, TextAlignmentOptions.Center, 1f, FontStyles.Bold);
            interactPill.gameObject.SetActive(false);

            RectTransform objCard = CreatePanelBox("ObjectiveBanner", hudRect, new Vector2(0f, 24f), new Vector2(620f, 84f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), UITheme.BgPanel, panelFrame);
            hud.ObjectiveTagText = AddTextRect(objCard, "ObjTag", "CHALLENGE 1/10  ·  [TAB] OBJECTIVES  ·  [G] SAFE", new Vector2(24f, -12f), new Vector2(572f, 22f), 13f, UITheme.AccentCyan, TextAlignmentOptions.Center, 2.5f, FontStyles.Bold);
            hud.ObjectiveTitleText = AddTextRect(objCard, "ObjTitle", "Bypass entrance security", new Vector2(24f, -38f), new Vector2(572f, 34f), 21f, UITheme.TextPrimary, TextAlignmentOptions.Center, 1f, FontStyles.Bold);

            // Toast Notification above Objective
            RectTransform toastRect = CreatePanelBox("ToastBanner", hudRect, new Vector2(0f, 200f), new Vector2(580f, 44f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), UITheme.BgElevated, buttonFrame);
            hud.ToastGroup = toastRect.gameObject.AddComponent<CanvasGroup>();
            hud.ToastGroup.alpha = 0f;
            hud.ToastText = AddTextRect(toastRect, "ToastText", "", new Vector2(16f, -6f), new Vector2(548f, 32f), 15f, UITheme.AccentRed, TextAlignmentOptions.Center, 2f, FontStyles.Bold);
            toastRect.gameObject.SetActive(false);

            return hud;
        }

        static ObjectivesScreenController BuildObjectivesOverlay(Transform parent)
        {
            CanvasGroup group = CreatePanelGroup("ObjectivesOverlay", parent);
            Image dim = group.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);

            RectTransform box = CreateCenteredBox("ObjectivesCard", group.transform, new Vector2(1140f, 780f), UITheme.BgPanel, panelFrame);
            var panelController = group.gameObject.AddComponent<ObjectivesScreenController>();
            panelController.PanelGroup = group;

            panelController.HeaderSummaryText = AddTextRect(box, "Header", "MISSION OBJECTIVES  ·  0/10 COMPLETED", new Vector2(36f, -24f), new Vector2(880f, 36f), 24f, UITheme.AccentCyan, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            panelController.CloseButton = CreateStyledButton(box, "CloseBtn", "CLOSE [TAB]", new Vector2(930f, -22f), new Vector2(174f, 42f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Back);

            float y = -76f;
            for (int i = 0; i < ObjectiveCatalog.Count; i++)
            {
                RectTransform row = CreatePanelBox($"ObjRow_{i}", box, new Vector2(36f, y), new Vector2(1068f, 56f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgCard, buttonFrame);
                panelController.RowBackgrounds[i] = row.GetComponent<Image>();
                panelController.RowTitleTexts[i] = AddTextRect(row, "Title", "", new Vector2(18f, -6f), new Vector2(400f, 24f), 16f, UITheme.TextPrimary, TextAlignmentOptions.Left, 0f, FontStyles.Bold);
                panelController.RowDetailTexts[i] = AddTextRect(row, "Detail", "", new Vector2(18f, -29f), new Vector2(900f, 22f), 13f, UITheme.TextSecondary, TextAlignmentOptions.Left);
                panelController.RowStatusTexts[i] = AddTextRect(row, "Status", "PENDING", new Vector2(930f, -14f), new Vector2(120f, 26f), 14f, UITheme.TextMuted, TextAlignmentOptions.Right, 2f, FontStyles.Bold);
                y -= 62f;
            }

            panelController.ClueSummaryText = AddTextRect(box, "ClueSummary", "", new Vector2(36f, -714f), new Vector2(1068f, 34f), 14f, UITheme.TextSecondary, TextAlignmentOptions.Center, 1f, FontStyles.Bold);
            return panelController;
        }

        static PauseMenuController BuildPauseOverlay(Transform parent, ObjectivesScreenController objectives, QuitConfirmController quitConfirm, bool standalone)
        {
            CanvasGroup group = CreatePanelGroup("PauseOverlay", parent);
            Image dim = group.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.05f, 0.07f, 0.84f);

            var panelController = group.gameObject.AddComponent<PauseMenuController>();
            panelController.PauseRootGroup = group;
            panelController.ObjectivesScreen = objectives;
            panelController.QuitConfirm = quitConfirm;
            panelController.StandaloneSceneMode = standalone;

            RectTransform card = CreateCenteredBox("PauseButtonsCard", group.transform, new Vector2(480f, 580f), UITheme.BgPanel, panelFrame);
            panelController.PauseButtonsCard = card.gameObject;

            AddAccentLine(card, new Vector2(0f, 0f), new Vector2(480f, 4f), UITheme.AccentCyan);
            AddTextRect(card, "Title", "MISSION PAUSED", new Vector2(32f, -30f), new Vector2(416f, 40f), 28f, UITheme.TextPrimary, TextAlignmentOptions.Center, 4f, FontStyles.Bold);
            AddTextRect(card, "Sub", "LOCKDOWN TIMER SUSPENDED", new Vector2(32f, -72f), new Vector2(416f, 24f), 13f, UITheme.AccentCyan, TextAlignmentOptions.Center, 3f);

            panelController.ResumeButton = CreateStyledButton(card, "ResumeBtn", "RESUME MISSION", new Vector2(60f, -118f), new Vector2(360f, 54f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Confirm, true);
            panelController.ObjectivesButton = CreateStyledButton(card, "ObjBtn", "MISSION OBJECTIVES", new Vector2(60f, -186f), new Vector2(360f, 50f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click);
            panelController.SettingsButton = CreateStyledButton(card, "SettingsBtn", "SETTINGS", new Vector2(60f, -248f), new Vector2(360f, 50f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click);
            panelController.RestartButton = CreateStyledButton(card, "RestartBtn", "RESTART MISSION", new Vector2(60f, -310f), new Vector2(360f, 50f), UITheme.BgElevated, UITheme.AccentAmber, UiSound.Click);
            panelController.MainMenuButton = CreateStyledButton(card, "MenuBtn", "RETURN TO MAIN MENU", new Vector2(60f, -372f), new Vector2(360f, 50f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Back);
            panelController.QuitButton = CreateStyledButton(card, "QuitBtn", "QUIT GAME", new Vector2(60f, -434f), new Vector2(360f, 50f), new Color(0.28f, 0.11f, 0.13f, 0.96f), UITheme.TextPrimary, UiSound.Back);

            panelController.SettingsPanel = BuildSettingsCard(group.transform, "AUDIO & DISPLAY SETTINGS", out GameObject settingsCardGo);
            settingsCardGo.SetActive(false);

            return panelController;
        }

        static ResultsScreenController BuildResultsOverlay(Transform parent, QuitConfirmController quitConfirm, bool standalone)
        {
            CanvasGroup group = CreatePanelGroup("ResultsOverlay", parent);
            Image dim = group.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.05f, 0.07f, 0.90f);

            var panelController = group.gameObject.AddComponent<ResultsScreenController>();
            panelController.RootGroup = group;
            panelController.QuitConfirm = quitConfirm;
            panelController.StandaloneSceneMode = standalone;

            RectTransform card = CreateCenteredBox("ResultsCard", group.transform, new Vector2(820f, 620f), UITheme.BgPanel, panelFrame);
            panelController.AccentStrip = AddAccentLine(card, new Vector2(0f, 0f), new Vector2(820f, 6f), UITheme.AccentEmerald);
            panelController.OutcomeTagText = AddTextRect(card, "OutcomeTag", "EXTRACTION COMPLETE", new Vector2(40f, -30f), new Vector2(740f, 26f), 15f, UITheme.AccentEmerald, TextAlignmentOptions.Center, 4f, FontStyles.Bold);
            panelController.TitleText = AddTextRect(card, "Title", "INTEL SECURED", new Vector2(40f, -62f), new Vector2(740f, 54f), 42f, UITheme.TextPrimary, TextAlignmentOptions.Center, 3f, FontStyles.Bold);
            panelController.SubtitleText = AddTextRect(card, "Subtitle", "", new Vector2(40f, -122f), new Vector2(740f, 34f), 16f, UITheme.TextSecondary, TextAlignmentOptions.Center);

            // Win Score Box
            RectTransform scoreBox = CreatePanelBox("ScorePanel", card, new Vector2(44f, -172f), new Vector2(732f, 310f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgCard, cardFrame);
            panelController.ScorePanel = scoreBox.gameObject;

            AddTextRect(scoreBox, "L1", "TIME REMAINING", new Vector2(28f, -24f), new Vector2(240f, 28f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Left, 2f);
            panelController.TimePointsText = AddTextRect(scoreBox, "V1", "0s × 1 = 0", new Vector2(260f, -24f), new Vector2(240f, 28f), 16f, UITheme.TextPrimary, TextAlignmentOptions.Right, 0f, FontStyles.Bold);

            AddTextRect(scoreBox, "L2", "CHANCES LEFT", new Vector2(28f, -64f), new Vector2(240f, 28f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Left, 2f);
            panelController.ChancePointsText = AddTextRect(scoreBox, "V2", "0 × 200 = 0", new Vector2(260f, -64f), new Vector2(240f, 28f), 16f, UITheme.TextPrimary, TextAlignmentOptions.Right, 0f, FontStyles.Bold);

            AddTextRect(scoreBox, "L3", "UNUSED DECOYS", new Vector2(28f, -104f), new Vector2(240f, 28f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Left, 2f);
            panelController.DistractionPointsText = AddTextRect(scoreBox, "V3", "0 × 50 = 0", new Vector2(260f, -104f), new Vector2(240f, 28f), 16f, UITheme.TextPrimary, TextAlignmentOptions.Right, 0f, FontStyles.Bold);

            AddTextRect(scoreBox, "L4", "CLEAR BONUS", new Vector2(28f, -144f), new Vector2(240f, 28f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Left, 2f);
            panelController.BonusPointsText = AddTextRect(scoreBox, "V4", "+500", new Vector2(260f, -144f), new Vector2(240f, 28f), 16f, UITheme.AccentEmerald, TextAlignmentOptions.Right, 0f, FontStyles.Bold);

            AddAccentLine(scoreBox, new Vector2(28f, -190f), new Vector2(472f, 2f), UITheme.BorderSteel);
            AddTextRect(scoreBox, "TotalLbl", "MISSION SCORE", new Vector2(28f, -214f), new Vector2(240f, 40f), 20f, UITheme.AccentCyan, TextAlignmentOptions.Left, 2f, FontStyles.Bold);
            panelController.TotalScoreText = AddTextRect(scoreBox, "TotalVal", "1510", new Vector2(260f, -206f), new Vector2(240f, 52f), 38f, UITheme.TextPrimary, TextAlignmentOptions.Right, 2f, FontStyles.Bold);

            // Rank Stamp on right side of ScorePanel
            AddAccentLine(scoreBox, new Vector2(525f, -28f), new Vector2(2f, 254f), UITheme.BorderSteel);
            AddTextRect(scoreBox, "RankLbl", "RANK", new Vector2(545f, -30f), new Vector2(160f, 24f), 14f, UITheme.TextMuted, TextAlignmentOptions.Center, 4f, FontStyles.Bold);
            panelController.RankLetterText = AddTextRect(scoreBox, "RankVal", "S", new Vector2(545f, -66f), new Vector2(160f, 140f), 112f, UITheme.AccentCyan, TextAlignmentOptions.Center, 0f, FontStyles.Bold);
            panelController.RankCommentText = AddTextRect(scoreBox, "RankQuote", "Unseen.", new Vector2(538f, -226f), new Vector2(174f, 54f), 16f, UITheme.TextSecondary, TextAlignmentOptions.Center);

            // Lose Box (No score, no rank)
            RectTransform loseBox = CreatePanelBox("LosePanel", card, new Vector2(44f, -172f), new Vector2(732f, 310f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Color(0.16f, 0.05f, 0.07f, 0.90f), cardFrame);
            panelController.LoseNotePanel = loseBox.gameObject;
            panelController.LoseNoteText = AddTextRect(loseBox, "LoseNote", "", new Vector2(40f, -90f), new Vector2(652f, 120f), 20f, UITheme.TextPrimary, TextAlignmentOptions.Center, 2f, FontStyles.Bold);
            loseBox.gameObject.SetActive(false);

            panelController.RetryButton = CreateStyledButton(card, "RetryBtn", "RETRY MISSION", new Vector2(44f, -520f), new Vector2(230f, 56f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Confirm, true);
            panelController.MainMenuButton = CreateStyledButton(card, "MenuBtn", "MAIN MENU", new Vector2(295f, -520f), new Vector2(230f, 56f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Back);
            panelController.QuitButton = CreateStyledButton(card, "QuitBtn", "QUIT GAME", new Vector2(546f, -520f), new Vector2(230f, 56f), new Color(0.28f, 0.11f, 0.13f, 0.96f), UITheme.TextPrimary, UiSound.Back);

            return panelController;
        }

        static QuitConfirmController BuildQuitConfirmOverlay(Transform parent)
        {
            CanvasGroup group = CreatePanelGroup("QuitConfirmOverlay", parent);
            Image dim = group.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.04f, 0.06f, 0.88f);

            var panelController = group.gameObject.AddComponent<QuitConfirmController>();
            panelController.PanelGroup = group;

            RectTransform card = CreateCenteredBox("QuitCard", group.transform, new Vector2(560f, 300f), UITheme.BgPanel, panelFrame);
            AddAccentLine(card, new Vector2(0f, 0f), new Vector2(560f, 5f), UITheme.AccentRed);
            AddTextRect(card, "Title", "QUIT GAME?", new Vector2(36f, -34f), new Vector2(488f, 40f), 28f, UITheme.TextPrimary, TextAlignmentOptions.Center, 3f, FontStyles.Bold);
            panelController.MessageText = AddTextRect(card, "Message", "Exit Ghost in the Suite and return to desktop?", new Vector2(36f, -94f), new Vector2(488f, 64f), 17f, UITheme.TextSecondary, TextAlignmentOptions.Center);

            panelController.CancelButton = CreateStyledButton(card, "CancelQuitBtn", "STAY IN GAME", new Vector2(46f, -206f), new Vector2(220f, 54f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Back, true);
            panelController.ConfirmQuitButton = CreateStyledButton(card, "ConfirmQuitBtn", "YES, QUIT", new Vector2(294f, -206f), new Vector2(220f, 54f), new Color(0.55f, 0.16f, 0.18f, 0.98f), UITheme.TextPrimary, UiSound.Confirm);

            return panelController;
        }

        static MissionDevTestBar BuildDevTestBar(Transform parent)
        {
            RectTransform panel = CreatePanelBox("DevTestBar", parent, new Vector2(-24f, 24f), new Vector2(320f, 286f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Color(0.05f, 0.09f, 0.12f, 0.94f), panelFrame);
            var bar = panel.gameObject.AddComponent<MissionDevTestBar>();
            bar.BarPanel = panel.gameObject;

            AddTextRect(panel, "Title", "[F1] UI INTEGRATION HOOKS", new Vector2(14f, -10f), new Vector2(292f, 22f), 12f, UITheme.AccentCyan, TextAlignmentOptions.Left, 2f, FontStyles.Bold);
            bar.AddDetectionButton = CreateStyledButton(panel, "DetBtn", "+25% DETECT", new Vector2(14f, -40f), new Vector2(140f, 36f), UITheme.BgElevated, UITheme.AccentAmber, UiSound.Click, false, 12f);
            bar.TriggerCaughtButton = CreateStyledButton(panel, "CaughtBtn", "CAUGHT (ALARM)", new Vector2(166f, -40f), new Vector2(140f, 36f), UITheme.BgElevated, UITheme.AccentRed, UiSound.Click, false, 12f);
            bar.StepWalkButton = CreateStyledButton(panel, "WalkBtn", "STEP WALK", new Vector2(14f, -84f), new Vector2(140f, 36f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click, false, 12f);
            bar.StepRunButton = CreateStyledButton(panel, "RunBtn", "STEP RUN", new Vector2(166f, -84f), new Vector2(140f, 36f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click, false, 12f);
            bar.NextObjectiveButton = CreateStyledButton(panel, "ObjBtn", "COMPLETE NEXT OBJ", new Vector2(14f, -128f), new Vector2(140f, 36f), UITheme.BgElevated, UITheme.AccentCyan, UiSound.Confirm, false, 11f);
            bar.SpendDecoyButton = CreateStyledButton(panel, "DecoyBtn", "THROW DECOY", new Vector2(166f, -128f), new Vector2(140f, 36f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click, false, 12f);
            bar.OpenSafeButton = CreateStyledButton(panel, "SafeBtn", "OPEN SAFE PANEL [G]", new Vector2(14f, -172f), new Vector2(292f, 36f), UITheme.BgElevated, UITheme.AccentAmber, UiSound.Click, false, 12f);
            bar.WinButton = CreateStyledButton(panel, "WinBtn", "SIMULATE WIN", new Vector2(14f, -220f), new Vector2(140f, 40f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Confirm, false, 12f);
            bar.LoseTimeButton = CreateStyledButton(panel, "LoseBtn", "SIMULATE LOSE", new Vector2(166f, -220f), new Vector2(140f, 40f), new Color(0.55f, 0.16f, 0.18f, 0.98f), UITheme.TextPrimary, UiSound.Back, false, 12f);

            return bar;
        }

        static SafePanelUIController BuildSafePanelOverlay(Transform parent)
        {
            CanvasGroup group = CreatePanelGroup("SafePanelOverlay", parent);
            Image dim = group.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.05f, 0.07f, 0.80f);

            var panelController = group.gameObject.AddComponent<SafePanelUIController>();
            panelController.PanelGroup = group;

            RectTransform card = CreateCenteredBox("SafeAccessCard", group.transform, new Vector2(560f, 390f), UITheme.BgPanel, cardFrame);
            AddAccentLine(card, new Vector2(0f, 0f), new Vector2(560f, 4f), UITheme.AccentCyan);
            AddTextRect(card, "Title", "SAFE ACCESS", new Vector2(28f, -26f), new Vector2(360f, 34f), 24f, UITheme.TextPrimary, TextAlignmentOptions.Left, 2f, FontStyles.Bold);
            panelController.CloseButton = CreateStyledButton(card, "CloseSafeBtn", "CLOSE", new Vector2(422f, -22f), new Vector2(110f, 36f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Back, false, 13f);

            RectTransform clueBox = CreatePanelBox("ClueBox", card, new Vector2(28f, -78f), new Vector2(504f, 56f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgCard, buttonFrame);
            panelController.SafeClueText = AddTextRect(clueBox, "SafeClueText", "Find Fragment A and Fragment B in the Restricted Floor.", new Vector2(16f, -12f), new Vector2(472f, 32f), 15f, UITheme.AccentAmber, TextAlignmentOptions.Left);

            // TMP_InputField for 4-digit Safe Code
            RectTransform inputBox = CreatePanelBox("SafeCodeInput", card, new Vector2(28f, -154f), new Vector2(504f, 64f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgVoid, buttonFrame);
            RectTransform textArea = CreateRect("Text Area", inputBox);
            Stretch(textArea, 16f, 8f, -16f, -8f);
            textArea.gameObject.AddComponent<RectMask2D>();
            TMP_Text placeholder = AddText(textArea, "Placeholder", "_ _ _ _", 26f, UITheme.TextMuted, TextAlignmentOptions.Center, 0f, 0f, 0f, 0f, 8f);
            TMP_Text inputText = AddText(textArea, "Text", "", 26f, UITheme.TextPrimary, TextAlignmentOptions.Center, 0f, 0f, 0f, 0f, 8f);
            TMP_InputField field = inputBox.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = textArea;
            field.textComponent = inputText;
            field.placeholder = placeholder;
            field.characterLimit = 4;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            panelController.SafeCodeInput = field;

            panelController.ReadClueButton = CreateStyledButton(card, "ReadClueBtn", "Read Clue", new Vector2(28f, -242f), new Vector2(242f, 52f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click, false, 16f);
            panelController.SubmitCodeButton = CreateStyledButton(card, "SubmitCodeBtn", "Submit Code", new Vector2(290f, -242f), new Vector2(242f, 52f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Confirm, true, 16f);

            panelController.SafeStatusText = AddTextRect(card, "SafeStatusText", "Enter the 4-digit safe code.", new Vector2(28f, -318f), new Vector2(504f, 34f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Center);

            return panelController;
        }

        static void BuildMissionScene(GameObject missionPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCameraAndEventSystem();
            PrefabUtility.InstantiatePrefab(missionPrefab);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Mission.unity");
        }

        static void BuildPausePreviewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCameraAndEventSystem();
            GameObject canvasGo = CreateUICanvas("PausePreviewCanvas", 10);
            var pause = BuildPauseOverlay(canvasGo.transform, null, null, standalone: true);
            var obj = BuildObjectivesOverlay(canvasGo.transform);
            pause.ObjectivesScreen = obj;
            pause.QuitConfirm = BuildQuitConfirmOverlay(canvasGo.transform);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Pause Menu.unity");
        }

        static void BuildEndPreviewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCameraAndEventSystem();
            GameObject canvasGo = CreateUICanvas("EndPreviewCanvas", 10);
            var results = BuildResultsOverlay(canvasGo.transform, null, standalone: true);
            results.QuitConfirm = BuildQuitConfirmOverlay(canvasGo.transform);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/End Menu.unity");
        }

        static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Main Menu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/MainLevel.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Mission.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Pause Menu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/End Menu.unity", true)
            };
        }

        // SHARED UI BUILDER HELPERS
        static void CreateCameraAndEventSystem()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UITheme.BgVoid;
            camGo.AddComponent<AudioListener>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        static GameObject CreateUICanvas(string name, int sortOrder)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<RectTransform>();
        }

        static CanvasGroup CreatePanelGroup(string name, Transform parent)
        {
            RectTransform rect = CreateRect(name, parent);
            Stretch(rect);
            return rect.gameObject.AddComponent<CanvasGroup>();
        }

        static RectTransform CreateCenteredBox(string name, Transform parent, Vector2 size, Color bgColor, Sprite sprite)
        {
            return CreatePanelBox(name, parent, Vector2.zero, size, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), bgColor, sprite);
        }

        static RectTransform CreatePanelBox(string name, Transform parent, Vector2 pos, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Color bgColor, Sprite sprite)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Image img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgColor;
            return rect;
        }

        static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        static void AnchorTopStretch(RectTransform rect, float topOffset, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -topOffset);
            rect.sizeDelta = new Vector2(0f, height);
        }

        static Image AddAccentLine(Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            RectTransform rect = CreateRect("AccentLine", parent);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Image img = rect.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Image AddIcon(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Image img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        static TMP_Text AddText(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align,
            float left, float bottom, float right, float top, float tracking = 0f)
        {
            RectTransform rect = CreateRect(name, parent);
            Stretch(rect, left, bottom, right, top);
            TMP_Text tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (defaultFont != null) tmp.font = defaultFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.characterSpacing = tracking;
            tmp.raycastTarget = false;
            return tmp;
        }

        static TMP_Text AddTextRect(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize,
            Color color, TextAlignmentOptions align, float tracking = 0f, FontStyles style = FontStyles.Normal)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            TMP_Text tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (defaultFont != null) tmp.font = defaultFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.characterSpacing = tracking;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        static Button CreateStyledButton(Transform parent, string name, string label, Vector2 pos, Vector2 size,
            Color bgColor, Color textColor, UiSound sound, bool primary = false, float fontSize = 18f)
        {
            RectTransform rect = CreatePanelBox(name, parent, pos, size, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), bgColor, buttonFrame);
            Button btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = rect.GetComponent<Image>();

            var hover = rect.gameObject.AddComponent<UIHoverEffects>();
            hover.Configure(sound, primary ? 1.035f : 1.025f, rect.GetComponent<Image>(), bgColor,
                primary ? Color.Lerp(bgColor, Color.white, 0.22f) : Color.Lerp(bgColor, UITheme.AccentCyan, 0.25f));

            AddText(rect, "Label", label, fontSize, textColor, TextAlignmentOptions.Center, 8f, 0f, -8f, 0f, 2.5f).fontStyle = FontStyles.Bold;
            return btn;
        }

        static void CreateBriefColumn(Transform parent, string name, string title, string body, Vector2 pos, Color accent)
        {
            RectTransform col = CreatePanelBox(name, parent, pos, new Vector2(310f, 320f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgCard, cardFrame);
            AddAccentLine(col, new Vector2(0f, 0f), new Vector2(310f, 4f), accent);
            AddTextRect(col, "ColTitle", title, new Vector2(20f, -20f), new Vector2(270f, 32f), 19f, accent, TextAlignmentOptions.Left, 2f, FontStyles.Bold);
            AddTextRect(col, "ColBody", body, new Vector2(20f, -66f), new Vector2(270f, 230f), 16f, UITheme.TextSecondary, TextAlignmentOptions.TopLeft);
        }

        static BundleSelectController.BundleCardRefs CreateBundleCard(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var refs = new BundleSelectController.BundleCardRefs();
            RectTransform card = CreatePanelBox(name, parent, pos, size, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), UITheme.BgCard, cardFrame);
            refs.CardBackground = card.GetComponent<Image>();

            // Selection outline frame
            RectTransform outlineRect = CreateRect("SelectionOutline", card);
            Stretch(outlineRect, -4f, -4f, 4f, 4f);
            Image outlineImg = outlineRect.gameObject.AddComponent<Image>();
            outlineImg.sprite = cardFrame;
            outlineImg.type = Image.Type.Sliced;
            outlineImg.color = UITheme.AccentCyan;
            outlineImg.raycastTarget = false;
            outlineImg.enabled = false;
            refs.SelectionOutline = outlineImg;

            refs.TierBar = AddAccentLine(card, new Vector2(0f, 0f), new Vector2(size.x, 7f), UITheme.AccentAmber);
            refs.TierLabel = AddTextRect(card, "Tier", "MEDIUM", new Vector2(24f, -22f), new Vector2(size.x - 48f, 30f), 22f, UITheme.AccentAmber, TextAlignmentOptions.Left, 3f, FontStyles.Bold);
            refs.ItemCountLabel = AddTextRect(card, "ItemCount", "2 items", new Vector2(24f, -54f), new Vector2(size.x - 48f, 24f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Left);

            AddAccentLine(card, new Vector2(24f, -88f), new Vector2(size.x - 48f, 1f), UITheme.BorderSteel);

            float itemY = -104f;
            for (int i = 0; i < 3; i++)
            {
                refs.ItemNames[i] = AddTextRect(card, $"ItemName_{i}", "", new Vector2(24f, itemY), new Vector2(size.x - 48f, 26f), 18f, UITheme.TextPrimary, TextAlignmentOptions.Left, 0f, FontStyles.Bold);
                refs.ItemDescriptions[i] = AddTextRect(card, $"ItemDesc_{i}", "", new Vector2(24f, itemY + -26f), new Vector2(size.x - 48f, 46f), 14f, UITheme.TextSecondary, TextAlignmentOptions.TopLeft);
                itemY -= 92f;
            }

            AddAccentLine(card, new Vector2(24f, -384f), new Vector2(size.x - 48f, 1f), UITheme.BorderSteel);
            refs.AbilityLine = AddTextRect(card, "AbilityLine", "Ability (1 use): Freeze", new Vector2(24f, -396f), new Vector2(size.x - 48f, 32f), 15f, UITheme.AccentCyan, TextAlignmentOptions.Left, 0.5f, FontStyles.Bold);

            refs.SelectButton = CreateStyledButton(card, "SelectBtn", "SELECT", new Vector2(24f, -444f), new Vector2(size.x - 48f, 50f), UITheme.BgElevated, UITheme.TextPrimary, UiSound.Click, false, 16f);
            refs.SelectButtonLabel = refs.SelectButton.GetComponentInChildren<TMP_Text>();
            return refs;
        }

        static SettingsPanelController BuildSettingsCard(Transform parent, string title, out GameObject cardObject)
        {
            RectTransform card = CreateCenteredBox("SettingsCard", parent, new Vector2(640f, 520f), UITheme.BgPanel, panelFrame);
            cardObject = card.gameObject;
            var panelController = card.gameObject.AddComponent<SettingsPanelController>();

            AddAccentLine(card, new Vector2(0f, 0f), new Vector2(640f, 4f), UITheme.AccentCyan);
            AddTextRect(card, "Title", title, new Vector2(36f, -30f), new Vector2(568f, 36f), 26f, UITheme.TextPrimary, TextAlignmentOptions.Left, 3f, FontStyles.Bold);

            panelController.MasterSlider = CreateSliderRow(card, "MasterRow", "MASTER VOLUME", new Vector2(36f, -104f), out panelController.MasterValueText);
            panelController.MusicSlider = CreateSliderRow(card, "MusicRow", "MUSIC VOLUME", new Vector2(36f, -184f), out panelController.MusicValueText);
            panelController.SfxSlider = CreateSliderRow(card, "SfxRow", "SFX & ALARM VOLUME", new Vector2(36f, -264f), out panelController.SfxValueText);
            panelController.FullscreenToggle = CreateToggleRow(card, "FullscreenRow", "FULLSCREEN DISPLAY", new Vector2(36f, -346f));

            panelController.BackButton = CreateStyledButton(card, "BackBtn", "DONE / BACK", new Vector2(200f, -432f), new Vector2(240f, 52f), UITheme.ButtonTeal, UITheme.TextPrimary, UiSound.Back, true);
            return panelController;
        }

        static Slider CreateSliderRow(Transform parent, string name, string label, Vector2 pos, out TMP_Text valText)
        {
            RectTransform row = CreateRect(name, parent);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(0f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.anchoredPosition = pos;
            row.sizeDelta = new Vector2(568f, 64f);

            AddTextRect(row, "Label", label, new Vector2(0f, 0f), new Vector2(440f, 24f), 14f, UITheme.TextSecondary, TextAlignmentOptions.Left, 2f, FontStyles.Bold);
            valText = AddTextRect(row, "Value", "100%", new Vector2(468f, 0f), new Vector2(100f, 24f), 15f, UITheme.AccentCyan, TextAlignmentOptions.Right, 1f, FontStyles.Bold);

            RectTransform sliderRect = CreateRect("Slider", row);
            sliderRect.anchorMin = new Vector2(0f, 1f);
            sliderRect.anchorMax = new Vector2(0f, 1f);
            sliderRect.pivot = new Vector2(0f, 1f);
            sliderRect.anchoredPosition = new Vector2(0f, -30f);
            sliderRect.sizeDelta = new Vector2(568f, 24f);

            Slider slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;

            RectTransform bg = CreateRect("Background", sliderRect);
            Stretch(bg, 0f, 7f, 0f, -7f);
            Image backdropImage = bg.gameObject.AddComponent<Image>();
            backdropImage.color = new Color(0.14f, 0.22f, 0.32f, 1f);

            RectTransform fillArea = CreateRect("Fill Area", sliderRect);
            Stretch(fillArea, 0f, 7f, 0f, -7f);
            RectTransform fill = CreateRect("Fill", fillArea);
            Stretch(fill);
            Image fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = UITheme.AccentCyan;
            slider.fillRect = fill;

            RectTransform handleArea = CreateRect("Handle Slide Area", sliderRect);
            Stretch(handleArea);
            RectTransform handle = CreateRect("Handle", handleArea);
            handle.sizeDelta = new Vector2(20f, 24f);
            Image handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = UITheme.TextPrimary;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;

            return slider;
        }

        static Toggle CreateToggleRow(Transform parent, string name, string label, Vector2 pos)
        {
            RectTransform row = CreateRect(name, parent);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(0f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.anchoredPosition = pos;
            row.sizeDelta = new Vector2(568f, 44f);

            AddTextRect(row, "Label", label, new Vector2(0f, -8f), new Vector2(400f, 28f), 15f, UITheme.TextSecondary, TextAlignmentOptions.Left, 2f, FontStyles.Bold);

            RectTransform toggleRect = CreateRect("Toggle", row);
            toggleRect.anchorMin = new Vector2(1f, 0.5f);
            toggleRect.anchorMax = new Vector2(1f, 0.5f);
            toggleRect.pivot = new Vector2(1f, 0.5f);
            toggleRect.anchoredPosition = Vector2.zero;
            toggleRect.sizeDelta = new Vector2(36f, 36f);

            Image boxImg = toggleRect.gameObject.AddComponent<Image>();
            boxImg.sprite = buttonFrame;
            boxImg.type = Image.Type.Sliced;
            boxImg.color = UITheme.BgElevated;

            RectTransform checkRect = CreateRect("Checkmark", toggleRect);
            Stretch(checkRect, 7f, 7f, -7f, -7f);
            Image checkImg = checkRect.gameObject.AddComponent<Image>();
            checkImg.color = UITheme.AccentCyan;

            Toggle toggle = toggleRect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = boxImg;
            toggle.graphic = checkImg;
            return toggle;
        }
    }
}
