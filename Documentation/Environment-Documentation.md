# Ghost in the Suite — Environment & Lighting Documentation (Person 3)

This document describes the complete **MainLevel** environment (`Assets/Scenes/MainLevel.unity`), its six zones, modular prefabs, lighting moods, red alarm state, environment animations, NavMesh setup, asset provenance, and team integration anchors.

---

## 1. Floorplan & Zone Breakdown

The building (**AETHER CORP**) is laid out along the `+Z` axis from entrance (south) to extraction (north). The **Restricted Floor** sits on an elevated deck (`y = 1.76 m`) reached via a broad 8-step grand staircase (`0.22 m` rise × `0.50 m` tread), matching both the player `CharacterController.stepOffset` (`0.30 m`) and the NavMesh agent `stepHeight` (`0.40 m`).

```text
                           [z = 82]
                 +--------------------------+
                 |     ZONE 6: EXIT BAY     |  y = 1.76m | Emerald beacon + EXIT sign
                 |     (Extraction Pad)     |
                 +------------+-------------+  [z = 72] DOOR-EXIT (EmergencyLocked)
                              |
                       +------+------+
                       |   ZONE 5:   |         y = 1.76m | Ribbed pillars, flickering light
                       |    FINAL    |         CAM-FINAL-01, HIDE-FINAL-01, BEACON-FINAL
                       |  CORRIDOR   |
                       +------+------+         [z = 56] DOOR-FINAL-ENTRY (LockdownLocked)
            +-----------------+-----------------+
            |  Security  |  Server   |   Safe   |  y = 1.76m
            |  Control   |  Vault    |   Room   |  ZONE 4: RESTRICTED FLOOR
            |  (Panel)   | (Target)  |  (Safe)  |  DOOR-SEC-ROOM | DOOR-SAFE-ROOM (Keycard)
            +------------+----||-----+----------+  [z = 38] Grand Staircase (8 steps)
                              ||                   [z = 34]
+-------------+---------------+----------------+-------------+
|   ZONE 3W:  |  West  |   Central   |  East   |   ZONE 3E:  |
|  Office W   |  Corr  |    Hall     |  Corr   |  Office E   |  y = 0.00m
|  (Cubicles) |        |  (Pillars)  |         | (Conf Room) |  ZONE 2: CORRIDORS
+-------------+--------+---+-----+---+---------+-------------+  [z = 16] 3 Doors
              |         ZONE 1: LOBBY          |  y = 0.00m
              |   Reception / AETHER Sign      |  CAM-LOBBY-SCAN, Player Spawn
              +--------------------------------+  [z = 0] Glass Entrance Facade
```

| Zone | Bounds (X / Z) | Elevation / Height | Lighting Mood | Key Contents |
| --- | --- | --- | --- | --- |
| **1. Lobby** | `-12..12` / `0..16` | `0.00 m` / `4.6 m` | Cold corporate blue-white (`#CCE6FF`) | Glass entrance facade, reception desk, `AETHER` wall logo, turnstiles, sofas, plants, Lobby Scanner, `Player Spawn` |
| **2. Corridors** | `-12..12` / `16..34` | `0.00 m` / `3.8 m` | Dim cool slate (`#99B3D6`) + dark corners | Central hall + West/East flanking corridors, cross-doors, cover pillars, 2 flickering lights, 2 alarm beacons, Grand Staircase |
| **3. Office Wing (W & E)** | `-26..-12` & `12..26` / `16..34` | `0.00 m` / `3.8 m` | Warm tungsten-fluorescent pools (`#FFDBA8`) | Cubicle islands, desks with monitors/chairs, conference table, break sofa, filing cabinets, hiding lockers, cameras |
| **4. Restricted Floor** | `-14..14` / `38..56` | `1.76 m` / `3.8 m` | Cool tech teal (`#52E0CC`) + amber/warm focal spots | Security Control Room (`SECURITY-PANEL`), Server Vault (6 animated racks + `TARGET-FILE`), Executive Safe Room (`SAFE-MAIN`) |
| **5. Final Corridor** | `-4.5..4.5` / `56..72` | `1.76 m` / `3.6 m` | Dramatic high-contrast dark slate + green exit bleed | Steel cover ribs, flickering light, alarm beacon, camera, hiding locker, overhead `EXIT` sign |
| **6. Exit (Extraction)** | `-7..7` / `72..82` | `1.76 m` / `4.0 m` | Crisp emerald green (`#3DF28F`) | Illuminated `EXIT` sign, roll-up shutter, `EXTRACTION-ZONE` trigger pad |

---

## 2. Placed Gameplay Elements & Integration Guide

All level-placed anchors use existing project scripts or lightweight metadata components under `Assets/Scripts/Level/` so Persons 1, 2, 4, and 5 can plug in cleanly without editing `MainLevel.unity` geometry.

### Person 1 — Player (Already Integrated)
- **Prefab**: `Assets/Prefabs/Player/Player.prefab` placed at `Lobby` spawn `(0, 0, 2.4)` facing `+Z` toward reception.
- **Camera**: `Main Camera` created and wired to `ThirdPersonPlayerController.cameraTransform`.
- **Doors**: Every door uses the existing `DoorInteractable` component on `Door_Hinge`.
- **Hiding Spots**: Every locker uses the existing `HidingSpot` component with `Interaction Point`, `Hide Point`, `Exit Point`, and green floor marker.

### Person 2 — Guards & Cameras
- **Guard Patrol Routes** (`PatrolRoute` components under `MainLevel_Root/Patrol_Routes`):
  - `PATROL-LOBBY` (4 waypoints)
  - `PATROL-CORRIDORS` (4 waypoints)
  - `PATROL-OFFICE-W` (4 waypoints)
  - `PATROL-OFFICE-E` (4 waypoints)
  - `PATROL-RESTRICTED` (4 waypoints)
- **Camera Mounts** (`CameraMountAnimator` under `MainLevel_Root/Security_Cameras`):
  - `CAM-LOBBY-SCAN` (Lobby Scanner variant, `isLobbyScanner = true`)
  - `CAM-CORR-N`, `CAM-CORR-W`
  - `CAM-OFFW-01`, `CAM-OFFE-01`
  - `CAM-RESTR-S`, `CAM-RESTR-N`
  - `CAM-FINAL-01`
  - Attach detection cones/raycasts to `CameraMountAnimator.LensPivot` and drive LED state via `SetVisualState(Active | Disabled | Alert)`.
- **NavMesh**: Baked via `NavMeshSurface` (`com.unity.ai.navigation 2.0.15`) under `MainLevel_Root/Navigation`. Door hinges carry `NavMeshModifier (ignoreFromBuild = true)` so doorways remain walkable.

### Person 4 — Objectives, Doors & Alarm
- **Door Lock Metadata** (`LevelDoorMetadata` alongside each `DoorInteractable`):
  - Unlocked: `DOOR-LOBBY-WEST`, `DOOR-LOBBY-MAIN`, `DOOR-LOBBY-EAST`, `DOOR-CORR-W1/W2/E1/E2`, `DOOR-OFFICE-W`, `DOOR-OFFICE-E`, `DOOR-SEC-ROOM`
  - `KeycardLocked`: `DOOR-SAFE-ROOM`
  - `LockdownLocked`: `DOOR-FINAL-ENTRY`
  - `EmergencyLocked`: `DOOR-EXIT`
  - Call `SetLockType(...)` to update the dual keycard-reader LEDs (green = unlocked, blue = keycard, red = lockdown, amber = emergency).
- **Searchable & Objective Anchors** (`SearchableSpotMarker` under `MainLevel_Root/Searchable_And_Objectives`):
  - **11 Searchable Spots**: `SEARCH-LOBBY-01`, `SEARCH-CORR-01/02`, `SEARCH-OFFW-01/02/03`, `SEARCH-OFFE-01/02/03`, `SEARCH-RESTR-01/02`
  - **Safe**: `SAFE-MAIN` (`AnchorCategory.Safe`) in East Restricted Room
  - **Security Panel**: `SECURITY-PANEL` (`AnchorCategory.SecurityPanel`) in West Security Control Room
  - **Target File**: `TARGET-FILE` (`AnchorCategory.TargetFile`) in Server Vault
  - **Extraction Zone**: `EXTRACTION-ZONE` (`AnchorCategory.ExtractionZone`) with trigger `BoxCollider` in Exit Bay
- **Red Alarm State**: Call `ZoneLightingController.Instance.SetAlarmState(true)` / `TriggerAlarm()` / `ClearAlarm()`.

### Person 5 — UI, Build & Audio
- `MainLevel.unity` is automatically added to **Editor Build Settings** by `MainLevelSceneBuilder`.
- Optional debug preview hotkey inside Play Mode: press **`F9`** to toggle the red alarm lighting state.

---

## 3. Lighting & Environment Animations

| Script | Purpose |
| --- | --- |
| `ZoneLightingController.cs` | Tracks all zone lights, emissives, flickering fixtures, and alarm beacons. Smoothly blends between per-zone normal moods and a pulsing red alarm state (`#FF241F`). |
| `FlickeringLight.cs` | Perlin-noise fluorescent flicker + brief dropout events on `Corr_Light_C1`, `Corr_Light_W`, and `Final_Light_S` (auto-suppressed during Alarm state). |
| `ExitSignAnimator.cs` | Breathing emerald glow + micro-jitter on both illuminated `EXIT` signs. |
| `AlarmBeacon.cs` | Rotating dual-spotlight red emergency beacons (`BEACON-CORR-C`, `BEACON-CORR-W`, `BEACON-RESTR-VAULT`, `BEACON-RESTR-SEC`, `BEACON-FINAL`). |
| `CameraMountAnimator.cs` | Ping-pong sweeping gimbal + status LED color switching for security cameras and the Lobby Scanner. |
| `ServerRackAnimator.cs` | Independent animated LED arrays on all 6 server racks in the Server Vault. |
| `DoorInteractable.cs` *(existing)* | Smooth hinged door swing animation away from the approaching player. |

**Light Baking & Reflection Settings:**
- All architectural floors, walls, ceilings, columns, and static structural trim carry `ContributeGI | OccluderStatic | OccludeeStatic | ReflectionProbeStatic`.
- Baked `ReflectionProbe` per major zone (`Lobby`, `Corridors`, `OfficeW`, `OfficeE`, `Restricted`, `Exit`) at `128` resolution.
- `Lightmapping.bakedGI = true`, `lightmapResolution = 12`, `lightmapMaxSize = 1024`, Ambient Occlusion enabled (`maxDistance = 1.5`).
- Ceiling point lights use `Realtime` bake mode so they can transition cleanly and instantaneously to the pulsing red Alarm state with zero stale colored bounce.

---

## 4. Assets, Provenance & License Credits

All environment geometry, URP PBR materials, and procedural textures generated for Person 3 are **100% original in-project assets** — no unlicensed third-party models, textures, or packs were imported.

| Asset / Folder | Source | License |
| --- | --- | --- |
| `Assets/Prefabs/Level/*.prefab` (18 modular prefabs) | Original procedural Unity primitives & scripts (`LevelPrefabFactory.cs`) | Project-owned (Team) |
| `Assets/Materials/Level/*.mat` | Original URP Lit & Emissive materials (`LevelMaterialLibrary.cs`) | Project-owned (Team) |
| `Assets/Textures/Level/*.png` (`tile_*`, `sign_exit.png`, `sign_aether.png`) | Procedurally generated in-project PNGs (`LevelMaterialLibrary.cs`) | Project-owned (Team) |
| `Assets/Characters/Player/Model/Ch33_nonPBR.fbx` & animations *(existing Person 1 asset)* | Adobe Mixamo | Mixamo free license (royalty-free for games; credit Adobe Mixamo) |

---

## 5. How to Build, Bake & Capture Screenshots in Unity (`6000.6.5f1`)

Menu items added under **`Tools → Level`**:
1. `Tools/Level/1. Build Materials & Prefabs` — generates all materials, textures, and prefabs.
2. `Tools/Level/2. Build Main Level Scene (No Bake)` — builds `MainLevel.unity` and bakes the NavMesh quickly.
3. `Tools/Level/3. Build Complete Main Level (NavMesh + Lighting)` — builds scene + bakes NavMesh + bakes GI lighting & Reflection Probes.
4. `Tools/Level/4. Re-bake NavMesh` — re-bakes `NavMeshSurface` in the open scene.
5. `Tools/Level/5. Re-bake Lighting` — re-bakes lightmaps & probes in the open scene.
6. `Tools/Level/6. Capture Environment Screenshots` — renders all 7 PNG screenshots (`1280×720`) into `Documentation/Screenshots/`.

### Screenshot Index (`Documentation/Screenshots/`)
1. `01_overview_topdown.png` — Top-down architectural overview of all 6 zones (ceilings hidden).
2. `02_lobby_cold.png` — Cold-lit AETHER CORP Lobby, reception desk, and logo sign.
3. `03_corridors_dim.png` — Dim main corridor looking up the Grand Staircase.
4. `04_office_wing.png` — West Office Wing cubicles, desks, hiding locker, and searchable spots.
5. `05_restricted_floor.png` — Restricted Floor Server Vault looking toward the Target File pedestal.
6. `06_final_corridor_exit.png` — Final Corridor framed toward the glowing emerald `EXIT` bay.
7. `07_alarm_state.png` — Red Alarm State preview inside the Restricted Floor Server Vault.
