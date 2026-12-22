# Player Controls - Prototype

This page describes the current controls in the PlayerTest prototype. Movement and noise values now match the current Core Mechanics document; bundle-specific resources and final input bindings can still change during integration.

## Controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move | WASD or arrow keys | Left stick |
| Look | Mouse | Right stick |
| Sprint | Hold Left Shift | Press left stick |
| Crouch | Hold C | East face button |
| Interact / pick up / drop | Aim at a door or object and press F | West face button |
| Hide / exit hiding spot | Press E near the green marker | North face button |
| Move the ground target | Mouse wheel up/down | Not mapped yet |
| Throw a distraction | G | Right shoulder |

## Player movement

The game uses a third-person camera. The player can walk, sprint, and crouch. While moving, the character smoothly turns to face the movement direction, including when moving backward relative to the camera. The CharacterController handles collision with the test scene walls and props. Hold C to crouch; releasing it returns the player to standing when there is enough room.

The current speeds are 4 units/s walking, 8 units/s sprinting, and 2 units/s crouching. The controller reports a noise radius through PlayerState.noiseRadius: 4 while walking, 8 while sprinting, 2 while crouching, and 0 while idle.

## Animation hookup

The Mixamo setup tool is available from Tools → Player → Configure Mixamo Character. It configures the Ch33_nonPBR avatar, creates a locomotion Animator Controller, and installs the character on the Player prefab. The controller supplies MoveSpeed (float), IsCrouching (bool), IsSprinting (bool), and IsGrounded (bool). The test Animator uses Breathing Idle, Walking, Running, Crouched Sneaking Left, and Crouched Walking; the cover and stair clips are imported but are not yet selected contextually.

## Distraction

The yellow ground marker shows the target point, starting 5 meters ahead. Scroll up to move it farther away or down to bring it closer; each wheel step changes the distance by 0.5 meters, within a 1.5 to 10 meter range. Press G to throw toward the marker. The prototype starts with three charges. A thrown object emits a NoiseLanded(position, radius) event on its first impact and disappears 20 seconds later.

The event is available for the guard AI to subscribe to, but guard investigation is not connected yet. Final charge counts and noise radius should come from the selected bundle.

## Doors, stairs, and carrying objects

When the center of the camera view is aimed at a nearby test door or blue pickup object, a small prompt appears. Press F to open or close the door, or pick up the object; press F again to drop it in front of the player. The gray steps are ordinary colliders and can be climbed and descended with the movement controls. This is a PlayerTest prototype, not yet the final mission interaction system.

## Not in this prototype yet

The PlayerTest scene has a basic hiding prototype: approach the test spot within 1 meter and press E to hide; press E again to exit. It sets PlayerState.isHidden and suppresses movement/noise while keeping camera look active. It does not yet implement peeking, guard detection/compromise rules, or the production hide-spot interface. Searching, the selected mission ability, the weapon action, and character animations are not yet connected. Those controls and behaviors may change as the mission and team interfaces are agreed.

