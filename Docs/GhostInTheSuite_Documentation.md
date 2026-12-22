# GHOST IN THE SUITE — Level 1: The Restricted Office
## Master Game Design & Technical Documentation

> **Course:** Game Design  
> **Team:** 5 Members (Feature, Not Bug / GDI'26)  
> **Engine:** Unity 6 (`6000.6.5f1`, Universal Render Pipeline)  
> **Target Platform:** Windows Standalone (`.exe`)

---

## Table of Contents
1. [Project Description (Person 4 — Pending Merge)](#1-project-description)
2. [Innovation and Creativity (Person 5)](#2-innovation-and-creativity)
3. [User Manual & Controls (Person 1 — Pending Merge + UI Controls)](#3-user-manual--controls)
4. [AI & Technical Documentation (Person 2 — Pending Merge)](#4-ai--technical-documentation)
5. [Environment & Lighting Documentation (Person 3 — Pending Merge)](#5-environment--lighting-documentation)
6. [UI, Audio, Integration & Build Systems (Person 5)](#6-ui-audio-integration--build-systems)
7. [Team Integration Guide (`MissionHooks` API)](#7-team-integration-guide)
8. [Playtesting & Balance Reference](#8-playtesting--balance-reference)

---

## 1. Project Description
*[Section owned by Person 4 — paste the 5 Project Description questions & answers here upon branch merge.]*

### Quick Overview (From Core Mechanics & High Concept)
- **Genre:** Stealth & infiltration puzzle game.
- **Level 1 Setting:** The Restricted Office (Lobby, Patrolled Corridors, Office Wing, Restricted Floor, Final Corridor, Emergency Exit).
- **Core Objective:** Retrieve the **Confidential File** from the Executive Safe and escape through the **Emergency Exit Door** before the **600-second Lockdown Countdown** expires or all **3 Chances** are lost.

---

## 2. Innovation and Creativity

### Interpreting "Less Is More" Through a Restricted Package Toolkit
The central creative thesis of **Ghost in the Suite** is an original interpretation of **"Less Is More"**: instead of overwhelming the player with a sprawling arsenal or allowing free-form min-maxing before every mission, the player must commit to **one complete, randomized loadout bundle** chosen from three risk-tiered options (**Easy**, **Medium**, **Hard**).

Each bundle binds together three interdependent elements into a single tactical package:
1. **One Single-Use Ability** (`Invisibility`, `Disguise`, `Freeze`, or `Distraction`) — limited to **1 activation per mission**, turning ability timing into a high-tension strategic decision rather than a repeatable crutch.
2. **One Support / Resource Modifier** (`Noise Dampener`, `Route Notes`, or `Burned Badge`) — paired with the balanced baseline of **3 Distraction Objects** (+1 world pickup in the Storage Room).
3. **One Specialized Weapon / Tool** (`Glass Cutter`, `Signal Jammer`, `Flash Charge`, `Lock Shim`, `Sidearm`, or `Shock Prod`) — where higher-impact tools carry steeper noise or witness trade-offs.

### Why This Creates Depth Without Complexity
- **Synergy Evaluation over Stat Shopping:** Players cannot cherry-pick the strongest ability with the quietest weapon. Choosing a bundle forces weighing how its three parts complement each other across infiltration, safe-cracking, and extraction.
- **Adaptation Across Runs:** Randomizing both **bundle rolls** and **keycard/clue/safe-code placements** ensures no two runs play identically, rewarding observation, patrol reading, and route improvisation.
- **Graduated Consequence Loop (Chances + Alarm):** Rather than instant-fail frustration on a single mistake, losing a **Chance** (3 total) resets the player to the current zone start, triggers a **20-second Security Panel Alarm** that locks the Storage and Meeting Rooms, and preserves collected inventory—raising tension dynamically while keeping the run recoverable.
- **Information-First Progression:** The final file extraction combines **three separate gates**—opening the Safe (`Fragment A + Fragment B`), knowing the `File Location Code`, and holding the **Security Panel** for 4 seconds to darken the Restricted Floor cameras for a **40-second window**—making the climax a tense race against time rather than a passive pickup.

---

## 3. User Manual & Controls
*[Core player movement, stance, hiding, distraction, and ability manual owned by Person 1 — merge below.]*

### Global UI & Mission Shortcuts (Implemented)
| Key | Action |
| :--- | :--- |
| `Tab` or `O` | Toggle **Mission Objectives** screen (all 10 challenges & clue status) |
| `G` | Open/close **Safe Access** overlay (`SafePanelUIController`, preview & safe interaction) |
| `Esc` | Toggle **Pause Menu** / close active sub-screen |
| `F` | Activate chosen **Bundle Ability** (fallback active until Player script claims input via `MissionHooks.ClaimAbilityInput()`) |
| `F1` | Toggle **UI Integration Preview Bar** (for testing HUD, audio, alarm, and Win/Lose states standalone) |

---

## 4. AI & Technical Documentation
*[Section owned by Person 2 — paste Guard FSM, NavMeshAgent, View Cone, Detection rates, Camera & Lobby Scanner specs here upon branch merge.]*

---

## 5. Environment & Lighting Documentation
*[Section owned by Person 3 — paste Zone greybox/final screenshots, lighting setup, NavMesh bake notes, and free asset credits here upon branch merge.]*

---

## 6. UI, Audio, Integration & Build Systems

### Aesthetic Direction
The UI uses a **corporate-noir slate-teal espionage** visual language harmonized with Person 4's Unity Canvas Map:
- Slate-teal panels (`#132028`, `#192933`) with crisp 9-sliced rounded tactical borders, rich teal primary buttons (`#1D7C73`), and high-contrast light typography (`#F8FBFE`, `#D8E7EE`, `#ADC5D2`).
- All UI sprites, frames, icons, and atmospheric backdrops in `Assets/Sprites/` are generated purely in C# by [GhostSpriteGenerator.cs](file:///c:/Users/dell/Ghost-in-the-suite/Assets/Editor/GhostSpriteGenerator.cs) using Unity `Texture2D` and `ImageConversion.EncodeToPNG`.
- Semantic color coding: **Mint-Teal (`#5EEAD4`)** for operative status & Calm detection, **Warm Gold (`#F6C453`)** for Suspicious detection (40–69), Safe clues & Rank badges, **Coral-Red (`#F87171`)** for Alert (70–99) & 20s Alarm states, and **Mint (`#6EE7B7`)** for completed objectives & successful extraction.

### Implemented Screens & Prefabs
| Component | Script / Asset | Purpose |
| :--- | :--- | :--- |
| **Main Menu** | `MainMenuController`, `Assets/Scenes/Main Menu.unity` | Animated Title screen (Start Mission, Settings, Quit), Level 1 Briefing dossier, and smooth transitions |
| **Bundle Selection** | `BundleSelectController`, `BundleGenerator` | Person 4's `CHOOSE YOUR LOADOUT` 3-card layout (Easy: 3 items, Medium: 2 items, Hard: 2 items from `Smoke Bomb`, `Decoy Coin`, `Medkit`, `Camera Jammer`, `Lock pick`, `EMP Charge`) + Reroll & Deploy |
| **Settings** | `SettingsPanelController`, `GameSettings` | Shared between Main Menu and Pause Menu; persists Master, Music, SFX volumes and Fullscreen via `PlayerPrefs` |
| **In-Game HUD** | `MissionHudController`, `Assets/Prefabs/UI/MissionUIRoot.prefab` | Countdown, Objective, Detection Meter (0–100 + screen vignette), 3 Chance pips, `PanelStatusText` & `[E] Hold to interact` prompt, Clue/Inventory chips, and Ability/Loadout status |
| **Safe Access Panel** | `SafePanelUIController` | Person 4's centered `SAFE ACCESS` modal (`SafeClueText`, `SafeCodeInput`, `Read Clue`, `Submit Code`, `SafeStatusText`) |
| **Objectives Screen** | `ObjectivesScreenController` | Lists all 10 challenges across `1 · INFILTRATE`, `2 · THE FILE`, and `3 · ESCAPE` with live `DONE` / `ACTIVE` / `PENDING` states |
| **Pause Menu** | `PauseMenuController`, `Assets/Scenes/Pause Menu.unity` | Suspends `Time.timeScale` and Lockdown Countdown, restores cursor on pause/resume, links Objectives, Settings, Restart, Main Menu, and Quit |
| **Quit Confirmation** | `QuitConfirmController` | Modal quit confirmation accessible from Main Menu, Pause Menu, and End/Results Menu |
| **Win / Lose Results** | `ResultsScreenController`, `Assets/Scenes/End Menu.unity` | Win screen computes `Seconds×1 + Chances×200 + UnusedDecoys×50 + 500` and S/A/B/C rank; Lose screen awards no score/rank; supports Retry, Main Menu, and Quit |
| **Audio System** | `AudioDirector`, `Assets/Resources/AudioCatalog.asset` | Auto-bootstrapped `DontDestroyOnLoad` director for Menu/Mission music crossfade, 20s Alarm loop, stance-based footsteps (`Crouch`, `Walk A/B`, `Run`), UI feedback SFX, and Win/Lose stings |
| **Transitions** | `UIAnimator`, `SceneTransitioner`, `UIHoverEffects` | Unscaled-time fades/slides (functional while paused), button hover lift & audio, and cross-scene transition curtain |

### Build & Packaging Pipeline
Located in `Assets/Editor/GhostBuildPipeline.cs` (accessible via the Unity top menu **`Ghost/`**):
- **`Ghost / Rebuild UI Scenes & Prefabs`**: Re-imports sprites, rebuilds `AudioCatalog.asset`, `MissionUIRoot.prefab`, and all 4 scenes.
- **`Ghost / Verify Score & Systems`**: Runs `ScoreRules.Verify()` against all worked examples from the mechanics sheet and checks `BundleGenerator`, `AudioCatalog`, and build scenes.
- **`Ghost / Build Windows (.exe)`**: Builds the standalone Windows 64-bit executable to `Builds/Windows/GhostInTheSuite.exe`.
- **`Ghost / Export Assets ZIP`**: Packages `Assets/`, `ProjectSettings/`, and `Packages/manifest.json` cleanly to `Builds/GhostInTheSuite_Assets.zip`.

---

## 7. Team Integration Guide

All gameplay branches (Persons 1–4) communicate with the UI and Audio layers strictly through `Ghost.MissionHooks` (`Assets/Scripts/Game/MissionHooks.cs`) without referencing UI components directly:

```csharp
// 1. Place an empty GameObject with Ghost.LevelPresent in the final level scene
//    to automatically hide the stand-in UI preview backdrop and dev bar.

// 2. Claim authority once AI/Detection & Player Ability scripts are active:
MissionHooks.ClaimAuthority();      // Disables preview detection decay
MissionHooks.ClaimAbilityInput();   // Disables HUD fallback [F] key listener

// 3. Push gameplay state changes:
MissionHooks.SetDetection(value);   // 0..100 (100 triggers NotifyCaught automatically)
MissionHooks.AddDetection(delta);
MissionHooks.NotifyCaught();        // -1 Chance, Detection=0, 20s Alarm, 0 Chances -> Lose
MissionHooks.TryUseAbility();       // Returns false if already spent this mission
MissionHooks.SpendDistraction();    // Returns false if 0 remaining
MissionHooks.PlayFootstep(MoveStance.Walk);

// 4. Objective & inventory progression:
MissionHooks.SetKeycard(true);
MissionHooks.SetClues(fragA, fragB, fileLoc);
MissionHooks.SetSafeOpen(true);
MissionHooks.SetCamerasDisabled(true);
MissionHooks.SetFile(true);
MissionHooks.CompleteChallenge(1);  // 1-based challenge index (1..10)
MissionHooks.ReachExit();           // Wins if HasFile == true, else shows Exit Locked toast
```

---

## 8. Playtesting & Balance Reference
Core balanced constants are centralized in `Assets/Scripts/Game/RuleNumbers.cs` (`CountdownStart = 600f`, `StartingChances = 3`, `StartingDistractions = 3`, `AlarmSeconds = 20f`, `TimePoint = 1`, `ChancePoint = 200`, `ToolPoint = 50`, `ClearBonus = 500`, Rank thresholds `1400 / 1100 / 800`).
