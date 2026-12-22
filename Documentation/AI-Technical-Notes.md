# AI and Security Systems

This section records the AI prototype API and the current balanced values from
the Core Mechanics document. The AI test scene is separate from the player and
world scenes so it can be changed without editing the main map.

## Guard behavior

`GuardAI` requires a `NavMeshAgent` and an ordered list of
`GuardPatrolWaypoint` objects. Each waypoint stores its own pause time. The
guard uses these states and speeds:

| State | Speed | Behavior |
| --- | ---: | --- |
| Patrol | 3 units/s | Follow waypoints in order and wait at each one. |
| Investigate | 4 units/s | Move toward the last seen player position or a heard noise; wait 8 seconds after arrival. |
| Chase | 6 units/s | Follow a visible player after one continuous second in the view cone. |
| Return | 3 units/s | After losing sight for 5 seconds, investigate the last seen position; after the search wait, return to the nearest patrol waypoint. |

The default view cone is 8 units and 90 degrees. When the shared Detection
Meter reaches 70, every guard uses a 10-unit range. A wall or other collider
blocks line of sight. Guards do not see a hidden player. If an investigating or
chasing guard reaches the occupied hiding spot within 2 units, it triggers a
caught event. A chasing guard also catches a visible player within 1 unit.

## Detection Meter

`SecurityDetectionMeter` owns a shared value from 0 to 100 and exposes
`Value`, `MeterChanged`, `Suspicious`, and `Caught` for HUD and Mission code.
The AITest-only `AITestFeedbackHUD` displays this value as a prototype bar;
the final styled meter remains part of the Screens role.

| Source or condition | Meter rate |
| --- | ---: |
| Visible to an active security camera or Lobby Scanner | +15/s |
| Visible to a guard | +40/s |
| Unseen | -5/s |
| Hidden | -10/s |
| Incorrect safe code | +10 once through `AddInstantDetection` |

At 40, the nearest eligible guard investigates the player's position. At 70,
guard sight range increases from 8 to 10. At 100, the meter sets
`PlayerState.isCaught`, resets the meter, and raises `Caught`. Rates from
simultaneously active sources accumulate. Detection sources ignore a hidden or
already caught player.

## Security cameras and Lobby Scanner

`SecurityCamera` has two modes:

| Mode | Range | View angle | Sweep period | Security Panel link |
| --- | ---: | ---: | ---: | --- |
| Security Camera | 12 units | 60 degrees | 6 seconds | Yes |
| Lobby Scanner | 6 units | 45 degrees | 4 seconds | No |

The sweep moves over a configurable arc. The current test arc is 45 degrees to
each side; the mechanics document specifies the period and view cone but does
not specify a sweep arc. Cameras start enabled. During AITest, press F8 to
toggle all linked security cameras; the Lobby Scanner is not affected. A
Security Panel can call `DisableFromSecurityPanel(40f)` on linked cameras; the
Lobby Scanner refuses that request and stays active. Selected cameras show
their view bounds in the Scene view. Guard and camera detection both require a
ray to reach a player collider; a blocking collider prevents detection.

## Caught integration with Mission

On `SecurityDetectionMeter.Caught`, Mission should decrement one Chance. If no
Chances remain, Mission fails the level. Otherwise Mission selects the start
point for the player's current zone and calls
`CompleteCaughtRespawn(position, rotation)`. This resets detection and the
caught/hidden flags, returns guards to their patrol routes, and preserves the
player inventory as required by the mechanics. The Security Panel should enter
Alarm for 20 seconds, and the relevant lockdown doors should lock during that
period. The meter event is the handoff point; Chance count, zone selection,
mission failure, panel state, and door state belong to the Mission system.

## Animation hooks

`GuardAI` drives an Animator with a float named `MoveSpeed` and bools named
`IsInvestigating` and `IsChasing`. In AIPlaytest, the imported Bodyguards FBX
models use their own Humanoid Avatar and a generated `GuardAnimator` controller.
That controller blends the Player's breathing-idle, walking, and running clips
at the guard's NavMeshAgent velocity; root motion stays disabled so navigation
remains authoritative. The AITest baseline retains its capsule guard. The
Surveillance Camera model is mounted under the camera script, which sweeps its
head pivot; its LED changes material when the camera is disabled or enabled.

## AI test scene

Open `PlayerTest` and choose **Tools > AI > Create AI Test Scene**. The editor
tool copies it to `Assets/Scenes/AITest.unity`, bakes a NavMesh on the test
floor, and adds a guard route, one security camera, one Lobby Scanner, and the
shared Detection Meter and prototype HUD. During Play, F8 toggles linked
security cameras while the Lobby Scanner remains active. It also adds an
AITest-only loss prototype with 3 Chances and a 600-second countdown. A caught event removes one Chance and
respawns at the test scene's starting position while Chances remain. At zero
Chances or zero time, it freezes play and opens the Game Over overlay. Press
F10 during Play to preview the overlay. The final Mission system should replace
these test conditions and call `GameOverPrototypeUI.ShowGameOver` on its own
loss event. Save `AITest` after creation. The existing PlayerTest scene and
world map are not changed by this tool.

## Multi-floor AI playtest

Save `AITest`, then choose **Tools > AI > Create Two-Floor Playtest**. The
editor tool copies AITest into a separate `AIPlaytest` scene, adds an upper
floor, a walkable ramp with stair visuals, an additional room, and two more
guards with independent patrol routes. It rebakes the NavMesh across both
levels and leaves AITest and the main map unchanged. The playtest is intended
for movement, sight, noise, multi-guard, and camera experiments; it is not the
final mission map.

After importing the Bodyguards and Surveillance Camera assets, choose
**Tools > AI > Apply Imported Guard and Camera Models**. This replaces the
AIPlaytest capsule guards and camera placeholders, creates the guard Animator
controller if needed, creates URP material copies for the imported Standard
materials, and saves the changes in AIPlaytest only.
