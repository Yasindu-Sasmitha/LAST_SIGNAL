# LAST SIGNAL: Echoes of the Lost Isle

> **One island. One survivor. One last chance to be heard.**

LAST SIGNAL is a single-player third-person survival-adventure game set on a mysterious, isolated tropical island. After an accident leaves the protagonist stranded, the player must explore the island, investigate the crash site and an abandoned camp, recover missing communication equipment, restore power, repair a damaged radio, and transmit a rescue signal.

This README is the project's central development document. It records the game brief, the current implementation found in the repository, the intended gameplay and technical architecture, the remaining work, and the workflow for continuing development.

---

## Contents

- [Project at a glance](#project-at-a-glance)
- [Game concept and official brief](#game-concept-and-official-brief)
- [Story and setting](#story-and-setting)
- [Core gameplay loop](#core-gameplay-loop)
- [Mission plan](#mission-plan)
- [Implementation status](#implementation-status)
- [Current technical architecture](#current-technical-architecture)
- [Repository structure](#repository-structure)
- [Technology and project configuration](#technology-and-project-configuration)
- [Environment and art direction](#environment-and-art-direction)
- [Controls and interaction](#controls-and-interaction)
- [Development roadmap](#development-roadmap)
- [Testing and acceptance checklist](#testing-and-acceptance-checklist)
- [How to open the project](#how-to-open-the-project)
- [Git and asset workflow](#git-and-asset-workflow)
- [Known issues and important follow-up work](#known-issues-and-important-follow-up-work)
- [Scope boundaries](#scope-boundaries)
- [Credits and asset licensing](#credits-and-asset-licensing)

---

## Project at a glance

| Item | Details |
|---|---|
| Project name | LAST SIGNAL: Echoes of the Lost Isle |
| Repository | [Yasindu-Sasmitha/LAST_SIGNAL](https://github.com/Yasindu-Sasmitha/LAST_SIGNAL) |
| Genre | Single-player survival adventure |
| Camera | Third-person |
| Setting | Mysterious isolated tropical island |
| Primary objective | Restore a damaged communication system and transmit a rescue signal |
| Target platform | Windows PC |
| Game engine | Unity 6 |
| Unity editor version in repository | 6000.6.10f1 |
| Render pipeline | Universal Render Pipeline (URP) 17.6.0 |
| Camera package | Cinemachine 6.6.0 |
| Main development language | C# |
| Repository default branch | `main` |

### Current development snapshot

This documentation is based on the repository's default branch, `main`, as inspected on **3 December 2026**. The repository also has a `dev` branch with one additional commit at the time of inspection. Check that branch before assuming `main` contains every latest experimental asset change.

The project has moved beyond a blank prototype: it has a third-person player controller, island environment and water setup, mission UI and progression scripts, proximity-based interaction, crash-site and camp interactions, and three radio-component pickups. The generator, radio repair and rescue transmission stages are still planned implementation work.

---

## Game concept and official brief

The game follows the official project topic: the player is stranded on an isolated island after an accident. The island contains abandoned locations, environmental obstacles and clues that lead towards a damaged communication system. The player explores, finds the required equipment, restores power, repairs the radio and sends a signal to the outside world.

The core experience should focus on:

1. **Exploration** — moving through a tropical island and discovering relevant locations.
2. **Investigation** — inspecting the crash wreckage, abandoned camp and old equipment.
3. **Collection** — finding the missing parts required by the communication system.
4. **Problem solving** — restoring power and completing the radio repair.
5. **Progression** — completing objectives in a controlled sequence.
6. **Payoff** — transmitting the rescue signal and completing the mission.

The radio and rescue signal are the central purpose of the game. Additional activities should support that purpose rather than distract from it.

## Story and setting

### Premise

The protagonist wakes up stranded on an unfamiliar tropical island after an accident. The immediate surroundings reveal a damaged crash site, but there is no reliable way to contact help. As the player explores, they discover evidence of an abandoned camp and equipment left behind by previous occupants.

A damaged communication system offers the only realistic chance of contacting the outside world. Its components are missing, and its power supply is inactive. The player must locate the missing parts, restore power and bring the radio back online.

### World locations

The following locations form the intended level layout. Some are already represented in the project; others are planned set pieces to be built or refined.

| Location | Gameplay purpose | Status |
|---|---|---|
| Crash site / wreckage | Starting investigation and first objective | Implemented in the mission scene |
| Abandoned campsite | Exploration and second investigation objective | Implemented in the mission scene |
| Jungle paths and island terrain | Connect locations and create an exploration route | Environment work in progress |
| Storage / equipment area | Possible location for one or more radio components | Placement and dressing to be finalised |
| Generator station | Restore the island's power supply | Planned |
| Communication station / radio location | Install components and transmit the rescue signal | Planned |
| Coastline and surrounding ocean | Establish the isolated-island setting | Environment and water setup implemented |

The exact positions of component pickups can change during level design. The required item IDs and mission sequence should remain stable unless the mission design is deliberately revised.

## Core gameplay loop

The intended gameplay loop is:

1. Explore the island and follow the current objective.
2. Approach an important object or location.
3. Investigate it using the interaction prompt, or collect a required component by entering its pickup trigger.
4. Read the updated mission objective and progress.
5. Use the recovered information or components to reach the next objective.
6. Complete the generator and radio tasks.
7. Transmit the rescue signal.

### Gameplay rules

- The player can move around the environment and jump.
- Interactable mission objects are detected by proximity, not by aiming the camera at them.
- The player sees an interaction prompt when a valid object is close enough.
- Pressing **E** activates the nearest available mission interaction.
- Radio components are collected automatically when the player enters their trigger collider.
- An objective only accepts progress while it is the active objective.
- Required collectible IDs are unique; collecting the same ID again does not add progress.
- Completing an objective advances the mission to the next entry in the mission sequence.

The current mission system is objective-specific. It is not yet a general inventory, crafting or save system.

---

## Mission plan

The mission sequence is already declared in `MissionManager.cs`. The first three objectives have working scene content and have been tested during development. The remaining objectives are part of the design but still need their gameplay implementation.

### Mission 01 — The Awakening

#### Objective 1: Investigate the Crash Site

**Objective ID:** `inspect_wreckage`

**Player task:** Inspect the damaged wreckage and search for useful equipment.

**Expected behaviour:**
- The player approaches the wreckage.
- The interaction prompt appears.
- The player presses E.
- The mission records the interaction and advances to the next objective.

**Repository implementation:**
- `MissionInteractable.cs` handles the interaction.
- `MissionManager.cs` accepts progress only when `inspect_wreckage` is active.
- The mission scene contains an interactable configured for this objective.

**Status:** Implemented and reported working in Play Mode.

#### Objective 2: Discover the Abandoned Camp

**Objective ID:** `discover_camp`

**Player task:** Explore the island and investigate the abandoned campsite.

**Expected behaviour:**
- The player reaches the abandoned camp.
- The interaction prompt appears.
- The player presses E.
- The objective completes and the component-collection objective becomes active.

**Repository implementation:**
- A `MissionInteractable` is configured with objective ID `discover_camp`.
- It uses the same proximity prompt and E-key interaction system as the crash site.

**Status:** Implemented and reported working in Play Mode.

#### Objective 3: Collect Radio Components

**Objective ID:** `collect_radio_components`

**Player task:** Find the three missing communication components.

The required item IDs are deliberately exact and should be kept consistent between `MissionManager`, `MissionCollectible` components and scene/prefab instances.

| Item ID | Display name | Intended purpose |
|---|---|---|
| `circuit_board` | Circuit Board | Electronic control component |
| `antenna_cable` | Antenna Cable | Radio antenna connection |
| `power_module` | Power Module | Radio power component |

**Expected behaviour:**
- The objective becomes active after the abandoned camp is investigated.
- Each item is represented by a pickup object.
- The player enters its trigger area.
- `MissionCollectible` asks `MissionManager` to validate the item ID.
- A valid pickup is counted, its sound effect is played when assigned, and the pickup object is removed.
- The objective completes after all three unique item IDs have been collected.

**Repository implementation:**
- `MissionCollectible.cs` contains trigger-based collection, player detection, optional pickup audio, and visual rotation/bobbing.
- `MissionManager.cs` stores the required item IDs and tracks unique collected IDs.
- `Assets/Prefabs/Collectible_CircuitBoard.prefab` is the reusable collectible prefab.
- `Assets/Mission2.unity` contains scene instances named `Collectible_CircuitBoard`, `Collectible_AntennaCable` and `Collectible_PowerModule`.
- The mission HUD displays component progress and the collected/uncollected state of each required item.

**Status:** Implemented and reported working in Play Mode. The three pickups should be retested from a fresh mission start after significant scene or script changes.

#### Objective 4: Restore the Power Supply

**Objective ID:** `restore_power`

**Player task:** Find the generator and restore its power.

**Planned gameplay implementation:**
1. The player locates an abandoned generator station.
2. The generator is initially inactive.
3. The player activates three separate breaker switches.
4. Each breaker contributes one unit of mission progress.
5. After all three breakers have been activated, the generator becomes active.
6. The environment gives clear feedback that power has been restored: generator audio, indicator lights and/or restored area lighting.
7. The mission advances to repairing the communication radio.

**Planned scene structure:**

```text
Generator_PowerStation
├── GeneratorBody
├── Breaker_01
├── Breaker_02
└── Breaker_03
```

Each breaker will have a collider and `MissionInteractable` component configured with objective ID `restore_power`. Each one should contribute one progress point and only be usable once.

**Required mission setting:** Change the active scene's Restore the Power Supply objective to require **3 interactions**, not the current single interaction. Because the objective list is serialized in scenes, verify the value on the `MissionManager` component in the actual working scene as well as the default list in the script.

**Status:** Mission objective exists in code. Generator station, breakers, activation feedback and three-step gameplay have **not** been implemented yet.

#### Objective 5: Repair the Communication Radio

**Objective ID:** `repair_radio`

**Player task:** Install the missing components and repair the transmitter.

**Planned gameplay implementation:**
1. The player reaches the communication station after power has been restored.
2. The radio or transmitter is visibly damaged or incomplete.
3. The player installs the circuit board, antenna cable and power module into the appropriate locations.
4. Each successful installation receives visual and/or audio feedback.
5. The radio changes to a repaired/ready state.
6. The mission advances to transmitting the rescue signal.

The three components collected earlier should be used as mission requirements, not treated as three unrelated pickups that have no effect on the radio. The implementation can use component sockets or a dedicated radio-repair controller. The final approach should preserve the existing objective sequence and avoid creating a second conflicting inventory system.

**Status:** Objective definition exists. Radio installation interactions, component socket visuals and repaired-radio state are **not implemented yet**.

#### Objective 6: Transmit the Rescue Signal

**Objective ID:** `transmit_signal`

**Player task:** Activate the repaired radio and contact the outside world.

**Planned gameplay implementation:**
1. The radio must have been repaired.
2. The player approaches the transmitter.
3. The player activates the transmit control.
4. A transmission sequence plays, with suitable sound, animation, radio effects or UI feedback.
5. The game confirms that the rescue signal was transmitted.
6. The mission displays a clear completion state.

**Status:** Objective definition exists. The transmitter interaction, signal sequence and final ending/completion presentation are **not implemented yet**.

---

## Implementation status

This table separates what exists in the repository from what has been tested or is still planned.

| Feature | Repository evidence | Development status |
|---|---|---|
| Unity 6 project | `ProjectSettings/ProjectVersion.txt` | Implemented |
| URP rendering | `Packages/manifest.json` | Configured |
| Third-person movement | `PlayerController.cs` | Implemented; movement tested |
| Camera-relative movement | `PlayerController.cs` | Implemented |
| Jumping and ground check | `PlayerController.cs` | Implemented; adjusted during testing |
| Character visual replacement | Character assets and current mission scene | Implemented; character movement/animation tested |
| Island environment | Imported environment assets and scenes | Implemented / ongoing polish |
| Ocean and water surface | ShoreLine package and scene setup | Implemented and reported working |
| Mission HUD | `MissionManager` scene references | Implemented |
| Mission progress tracking | `MissionManager.cs` | Implemented |
| Proximity interaction | `PlayerInteraction.cs` | Implemented and reported working |
| Crash-site investigation | Mission scene + `MissionInteractable` | Implemented and reported working |
| Abandoned-camp investigation | Mission scene + `MissionInteractable` | Implemented and reported working |
| Three radio-component pickups | `MissionCollectible.cs` + `Mission2` scene | Implemented and reported working |
| Generator and three-breaker puzzle | Not present as a completed system | Planned |
| Power-restoration feedback | Not present as a completed system | Planned |
| Radio component installation | Not present as a completed system | Planned |
| Rescue transmission sequence | Not present as a completed system | Planned |
| Mission ending / final presentation | Only completion handling in `MissionManager` | Planned polish |
| Persistent mission save/load | Not implemented | Future work |
| Full inventory UI | Not implemented | Not currently required |
| Survival meters or crafting | Not implemented | Not part of the current essential scope |

A feature listed as implemented in source code is not automatically considered fully tested. The Play Mode status above also uses the development test results reported during the project.

---

## Current technical architecture

The project uses small `MonoBehaviour` scripts with a central mission manager. The mission system should continue to be extended incrementally rather than replacing the working first objectives.

### Player controller

**File:** `Assets/Scripts/PlayerController.cs`

Responsibilities:
- Reads horizontal and vertical movement input.
- Converts input into camera-relative movement when a camera is assigned.
- Moves the Rigidbody while preserving vertical velocity.
- Rotates the player towards the movement direction.
- Handles jumping and a downward ground-check ray.
- Enables/disables player control through `SetControlEnabled`.
- Calls `GameManager` to play the jump sound when available.

The player root is expected to own the Rigidbody and main collider. The visible character model should remain a child of the player root so the model can be adjusted without breaking movement and camera references.

### Mission manager

**File:** `Assets/Scripts/Missions/MissionManager.cs`

Responsibilities:
- Holds the ordered list of mission objectives.
- Exposes the active manager through `MissionManager.Instance`.
- Determines whether an objective ID is currently active.
- Accepts ordinary interaction progress through `AddProgress`.
- Accepts unique collectible IDs through `TryCollectItem`.
- Prevents inactive objectives and duplicate item IDs from adding progress.
- Updates the title, description, progress and notification UI.
- Advances automatically when an objective is completed.

**Important current behaviour:** `MissionManager.Start` resets the current objective index and clears the in-memory progress lists. Progress is not saved between scene reloads or application restarts.

### Mission interactables

**File:** `Assets/Scripts/Missions/MissionInteractable.cs`

Responsibilities:
- Represents a world object that can progress a mission objective.
- Has an objective ID, interaction prompt and progress amount.
- Exposes `CanInteract` so the player interaction system can ignore inactive objectives.
- Calls `MissionManager.AddProgress` when used.
- Marks itself as already used after a successful interaction.
- Can optionally disable its GameObject after use.

Mission-interactable colliders should be normal, non-trigger colliders. The player's proximity trigger detects them.

### Player interaction

**File:** `Assets/Scripts/Interaction/PlayerInteraction.cs`

Responsibilities:
- Tracks `MissionInteractable` objects entering and leaving the player's trigger zone.
- Accounts for more than one collider on an interactable.
- Selects the nearest currently available interactable.
- Shows a prompt such as **[E] Inspect the wreckage**.
- Calls `TryInteract` when the player presses E.
- Clears the prompt when there is no valid target or gameplay is paused.

The current interaction design is intentionally proximity-based. It does not depend on a camera raycast or the player looking directly at an object.

### Mission collectibles

**File:** `Assets/Scripts/Missions/MissionCollectible.cs`

Responsibilities:
- Detects the player entering the pickup trigger.
- Sends the objective ID and item ID to `MissionManager.TryCollectItem`.
- Removes the pickup only when the manager accepts it.
- Plays an optional pickup sound through `GameManager`.
- Rotates and gently bobs a visual child.

**Important setup rule:** The visible model should be assigned to Visual Root. Keep the trigger collider on the root collectible object. If Visual Root is left unassigned, the script falls back to animating the root transform, which can move the collider.

### Game manager and prototype systems

**Files:**
- `Assets/Scripts/GameManager.cs`
- `Assets/Scripts/Coin.cs`
- `Assets/Scripts/FinishZone.cs`

`GameManager` currently manages the main menu, pause state, settings panel, player/camera input, timer, audio sources, volume setting, coin score and the old coin-based victory condition. It also exposes reusable jump and pickup sound methods.

`Coin.cs` and `FinishZone.cs` belong to the earlier Coin Collector prototype. They may be retained temporarily while the new mission game is developed, but the final game should use the LAST SIGNAL mission completion flow rather than a separate coin-count victory condition.

---

## Repository structure

The following are the main paths verified in the repository. The project also contains imported third-party asset folders and Unity-generated metadata files.

```text
LAST_SIGNAL/
├── Assets/
│   ├── Scripts/
│   │   ├── PlayerController.cs
│   │   ├── GameManager.cs
│   │   ├── Coin.cs
│   │   ├── FinishZone.cs
│   │   ├── Missions/
│   │   │   ├── MissionManager.cs
│   │   │   ├── MissionInteractable.cs
│   │   │   └── MissionCollectible.cs
│   │   └── Interaction/
│   │       └── PlayerInteraction.cs
│   ├── Prefabs/
│   │   └── Collectible_CircuitBoard.prefab
│   ├── Scenes/
│   │   └── MainLevel.unity
│   ├── Missions.unity
│   ├── Mission2.unity
│   ├── Free Island Collection/
│   ├── Mountain Terrain rocks and tree/
│   ├── HardArtcore/
│   │   └── ShoreLine/
│   ├── RFA/
│   └── [other imported models, materials, textures and audio]
├── Packages/
│   └── manifest.json
├── ProjectSettings/
│   ├── EditorBuildSettings.asset
│   └── ProjectVersion.txt
├── .gitattributes
├── .gitignore
└── README.md
```

### Scene notes

The repository contains more than one scene from the development process:

- **`Assets/Mission2.unity`** contains the mission manager, player interaction setup and the three radio-component prefab instances. It is the latest mission scene found during this repository inspection.
- **`Assets/Missions.unity`** also contains the mission manager, player interaction setup, crash-site and camp interactions.
- **`Assets/Scenes/MainLevel.unity`** is a separate scene and should not automatically be assumed to be the latest mission scene.
- **`Assets/Scenes/SampleScene.unity`** is also present.

Keep one clearly identified scene as the authoritative playable mission scene. When changes are made to that scene, test and commit that exact scene rather than an older backup.

---

## Technology and project configuration

### Unity packages

The committed `Packages/manifest.json` includes:

| Package | Version | Purpose |
|---|---:|---|
| Universal Render Pipeline | 17.6.0 | Rendering pipeline |
| Cinemachine | 6.6.0 | Camera system |
| Input System | 1.20.1 | Unity input package |
| Unity UI (uGUI) | 2.6.0 | UI components |
| Timeline | 6.6.0 | Timeline/cinematic support |
| Unity Test Framework | 1.8.0 | Test framework |
| AI Inference | 2.6.1 | AI inference package |
| Unity AI Assistant | 2.22.0-pre.1 | Editor assistant package |

Some installed packages may not yet be used by the game. Do not add new dependencies unless a feature actually needs them.

### Rendering

- The project uses URP.
- The project is configured for Linear colour space.
- The ShoreLine water package has been imported and its water-mesh creation tool has been used.
- The water and island environment have been reported working together in the current scene.

### Physics and interaction

- Player movement is Rigidbody-based.
- Player mission detection uses a trigger volume.
- Mission objects use Collider components.
- Collectibles use trigger colliders.
- Ordinary mission-interactable objects use non-trigger colliders.
- The player root must remain correctly tagged and have the `PlayerController` component so the mission scripts can identify it.

### Audio

`GameManager` has AudioSource references for music and sound effects. It supports jump sounds and a reusable `PlayPickupSound` method. Individual collectible pickup sounds are optional. Generator, breaker, radio and transmission-specific sound design remains future work.

---

## Environment and art direction

The intended art direction is a believable, isolated tropical island with a sense of abandonment and mystery. The player should be able to read the environment naturally: the crash site introduces the emergency, the camp suggests previous human activity, and the generator/radio locations lead the player towards the rescue objective.

### Imported or used asset groups

The repository includes environment and character asset folders such as:

- **Free Island Collection** — island/environment content.
- **Mountain Terrain rocks and tree** — terrain dressing, rocks and vegetation.
- **HardArtcore / ShoreLine** — stylised water and water-mesh tools.
- **RFA** — an imported character asset package retained in the project.
- Other imported models, materials, textures and audio used for the island, wreckage and props.

The player character visual has been replaced during development with a rigged humanoid character model. The movement controller remains on the PlayerCharacter root; the model is a visual child.

### Environment tasks still to do

- Refine the playable route between the crash site, camp, component locations, generator and radio.
- Make objectives discoverable through landmarks, lighting, prop placement and environmental storytelling.
- Check terrain collision and walkable slopes across the full route.
- Check that the water surface, shoreline and island terrain do not leave visible gaps.
- Add appropriate ambient audio and location-specific sound.
- Optimise vegetation, shadows, materials and large meshes for a stable Windows build.
- Use consistent scale and lighting between all imported asset packages.

---

## Controls and interaction

The current player script reads the standard horizontal and vertical input axes and the Space key. The mission interaction script listens for E.

| Input | Action |
|---|---|
| W / A / S / D | Move relative to the camera |
| Arrow keys | Move if mapped to the configured horizontal/vertical axes |
| Space | Jump |
| E | Interact with the nearest available mission object |
| Escape | Pause the game while `GameManager` is in Playing state |

The exact control labels should be confirmed in the final options/help screen. The project includes the newer Input System package, while the current `PlayerController` code uses the classic `Input.GetAxisRaw` API. If input behaves differently on another machine, check **Project Settings → Player → Active Input Handling** and keep it compatible with the current controller until the input code is deliberately migrated.

---

## Development roadmap

The order below is intentional. Complete and test each stage before adding dependent systems.

### Phase 1 — Stabilise the project foundation

- [x] Establish Unity 6 project.
- [x] Configure URP and project settings.
- [x] Implement Rigidbody-based third-person movement.
- [x] Connect the player camera and movement direction.
- [x] Add jumping and ground checking.
- [x] Replace the temporary player visual with the chosen humanoid model.
- [x] Establish the island terrain and water.
- [ ] Select one authoritative gameplay scene.
- [ ] Remove or archive obsolete scene duplicates after confirming they are not needed.
- [ ] Update Build Settings so the actual mission scene is included and is the intended first scene.
- [ ] Verify a clean clone opens without missing assets or broken references.

### Phase 2 — Complete the first mission sequence

- [x] Create the `MissionManager` and ordered objective list.
- [x] Create `MissionInteractable`.
- [x] Create `PlayerInteraction` and proximity-based prompt detection.
- [x] Implement crash-site investigation.
- [x] Implement abandoned-camp investigation.
- [x] Implement unique radio-component collection.
- [x] Add three component pickup objects to the mission scene.
- [ ] Align the circuit-board prefab display name with the `MissionManager` display name.
- [ ] Add final placement, visibility and sound polish to all pickups.
- [ ] Run a complete fresh-start test from the first objective through collecting all three components.

### Phase 3 — Restore the generator power

- [ ] Create and dress the generator station.
- [ ] Create three separate breaker/switch objects.
- [ ] Add `MissionInteractable` to each breaker.
- [ ] Set the active scene's `restore_power` objective to three interactions.
- [ ] Ensure each breaker can be activated only once.
- [ ] Add switch movement, light or indicator feedback.
- [ ] Add generator start-up audio and visual feedback.
- [ ] Advance the mission only after all three breakers are activated.
- [ ] Test activation order, duplicate activation and leaving/re-entering the area.

### Phase 4 — Repair the radio

- [ ] Build the communication station and radio prop.
- [ ] Create a radio repair controller or equivalent focused system.
- [ ] Require the three collected components.
- [ ] Add clear component installation interactions and feedback.
- [ ] Prevent radio repair before the generator objective is complete.
- [ ] Change the radio's visual/audio state when fully repaired.
- [ ] Advance the mission only after successful repair.
- [ ] Test missing-component and out-of-order cases.

### Phase 5 — Transmit the rescue signal

- [ ] Add a transmit control to the repaired radio.
- [ ] Require the radio-repair objective to be complete.
- [ ] Implement the transmission interaction.
- [ ] Add transmission audio, visual effects and UI feedback.
- [ ] Display the final rescue confirmation and mission-complete state.
- [ ] Stop or transition gameplay cleanly after completion.
- [ ] Test the entire six-objective sequence from a fresh start.

### Phase 6 — World, story and presentation polish

- [ ] Improve environmental storytelling around the wreckage and abandoned camp.
- [ ] Improve landmarks and navigation without making the island feel like a checklist.
- [ ] Add location-specific ambience, music transitions and interaction sounds.
- [ ] Improve lighting, fog, vegetation density and water presentation.
- [ ] Add readable objective notifications and consistent UI styling.
- [ ] Add a brief opening and ending presentation if time and scope allow.
- [ ] Check model scale, animation transitions, foot placement and camera clipping.
- [ ] Review accessibility: text size, contrast, volume control and control instructions.

### Phase 7 — Quality assurance and Windows release

- [ ] Confirm the correct scene is in Build Settings.
- [ ] Build and launch a Windows development build.
- [ ] Test from a clean save state and after restarting the application.
- [ ] Test every objective in sequence.
- [ ] Test missed pickups, repeated interactions and locked-objective interactions.
- [ ] Check Console for errors and warnings.
- [ ] Check collision, slopes, falls, water edges and player respawn behaviour.
- [ ] Profile performance in the busiest environment areas.
- [ ] Remove prototype-only UI and unused coin victory logic.
- [ ] Verify asset licences and repository contents before distribution.
- [ ] Tag a stable release commit.

---

## Testing and acceptance checklist

Use this checklist whenever a new mission system is added.

### Mission progression

- [ ] The game starts at Objective 1.
- [ ] Only the active objective can add progress.
- [ ] Completing an objective advances exactly once.
- [ ] The HUD title, description and progress match the active objective.
- [ ] Notifications appear at the correct time.
- [ ] A fresh scene start resets mission progress as expected.

### Proximity interaction

- [ ] The prompt appears when entering the player's proximity zone.
- [ ] The prompt disappears when leaving the zone.
- [ ] The nearest available target is selected when more than one is nearby.
- [ ] Pressing E activates only the displayed target.
- [ ] Used or inactive objectives do not show a misleading prompt.
- [ ] Pausing clears or hides the interaction prompt.

### Collectibles

- [ ] Each pickup has a trigger collider.
- [ ] The visible model is assigned to Visual Root.
- [ ] Each item has the exact required objective ID and item ID.
- [ ] Pickups are rejected before the collection objective becomes active.
- [ ] Each valid item is counted only once.
- [ ] The object disappears only after a successful collection.
- [ ] HUD progress reaches 3/3 and the mission advances.

### Full mission

- [ ] Generator cannot be used before the component objective is complete.
- [ ] Radio cannot be repaired before power is restored.
- [ ] Rescue signal cannot be transmitted before the radio is repaired.
- [ ] The final signal produces a clear completion state.
- [ ] No legacy coin/finish logic accidentally ends the mission early.

---

## How to open the project

1. Clone the repository using Git.
2. Make sure Git LFS is installed before downloading LFS-managed assets.
3. Open Unity Hub.
4. Choose **Add → Add project from disk**.
5. Select the cloned `LAST_SIGNAL` folder (the folder containing `Assets`, `Packages` and `ProjectSettings`).
6. Open the project with **Unity 6000.6.10f1**.
7. Allow Unity to import assets and resolve packages.
8. Open the intended mission-development scene. The latest mission scene found in the repository is `Assets/Mission2.unity`.
9. Check the Console and missing-reference warnings before entering Play Mode.

Do not delete the Library folder while Unity is open. Unity can regenerate Library, but the first re-import may take time.

### Build Settings warning

The committed `ProjectSettings/EditorBuildSettings.asset` currently lists these enabled scenes:

1. `Assets/Scenes/SampleScene.unity`
2. `Assets/Scenes/MainLevel.unity`

The mission scenes `Assets/Missions.unity` and `Assets/Mission2.unity` are not currently listed there. Before making a Windows build, decide which scene is the final playable level, add it to Build Settings, put the correct starting scene first, and remove unused sample/backup scenes from the build list.

---

## Git and asset workflow

### Branches

- **`main`** is the repository's default branch.
- **`dev`** is used for development work.
- Keep feature work on the intended branch and merge reviewed changes into `main` when stable.
- The README is maintained on the default branch so it appears on the repository landing page.

Before starting a new feature:

1. Pull the latest changes from the branch being used.
2. Confirm Unity has finished importing assets.
3. Check the scene and script versions before editing.
4. Make one focused feature change at a time.
5. Test the feature in Play Mode.
6. Save the scene and all changed assets.
7. Commit the scripts, scene, prefabs and relevant metadata together.

### Unity files that should be committed

Commit:
- Assets and their accompanying `.meta` files.
- Scenes, prefabs, scripts, materials, textures and audio.
- `Packages/manifest.json` and `Packages/packages-lock.json` when present.
- ProjectSettings needed to reproduce the project.
- Documentation such as this README.

Do not commit generated folders such as `Library`, `Temp`, `Obj`, `Logs`, `Build` or `UserSettings`. The current `.gitignore` excludes these common generated folders and IDE files.

### Git LFS

The repository's `.gitattributes` configures Git LFS for several large binary file types, including FBX, Blend, PSD, TGA, TIF/TIFF, EXR, WAV, MP3, MP4 and MOV.

Install Git LFS and run its setup before cloning/pulling the full project. If a model, texture, video or audio file appears as a tiny text pointer instead of a usable asset, check whether the LFS object was downloaded successfully.

---

## Known issues and important follow-up work

These are repository findings, not assumptions about what the next feature should be.

1. **Mission scene is not in Build Settings.** `Mission2` contains the latest mission setup found in the repository, but the current Build Settings list only `SampleScene` and `MainLevel`. This must be resolved before a meaningful standalone build.
2. **More than one scene contains mission-system data.** `Missions.unity` and `Mission2.unity` both contain mission setup. Treat one as authoritative and avoid maintaining duplicate mission scenes unintentionally.
3. **Generator objective is still configured for one interaction.** The proposed three-breaker implementation requires the active scene's `restore_power` objective to be changed to three interactions.
4. **Circuit-board naming should be made consistent.** The collectible prefab's serialized display name currently reads "Circuit Box", while the mission requirement list uses "Circuit Board".
5. **Old Coin Collector logic remains in GameManager.** Coin count, finish-zone victory, coin UI and related messages should be removed or repurposed once the new mission-completion flow is ready.
6. **Saved master volume is currently cleared on every launch.** `GameManager.Start` contains a `PlayerPrefs.DeleteKey("MasterVolume")` call before loading the saved setting. Remove that temporary debugging line so the saved preference can persist.
7. **Start-game message is outdated.** `GameManager.StartGame` still displays the message "Collect all 6 coins and reach the finish!" Update it to match the LAST SIGNAL mission.
8. **Mission progress is not persistent.** `MissionManager` resets progress on Start. A save/checkpoint system can be considered after the main mission works reliably.
9. **Scene and project size need release review.** The repository contains large imported assets and multiple scene variants. Remove only confirmed-unused files, and do so carefully because scene/prefab references can break.
10. **Asset licensing must be reviewed.** The repository is currently public and includes third-party assets. Check the applicable Unity Asset Store and model-provider terms before redistributing the project or its source assets.

---

## Scope boundaries

The essential game is about exploration, investigation, collecting communication parts, restoring power, repairing a radio and transmitting a rescue signal.

Possible enhancements include:
- Optional hidden locations or clues.
- Additional environmental challenges.
- More detailed generator or radio puzzles.
- Extra ambience and environmental storytelling.
- A more polished ending sequence.

These are enhancements, not reasons to delay completion of the six core objectives.

The current project does **not** require a large survival simulation, combat system, crafting system, hunger/thirst meters or complex NPC AI to satisfy its central objective. Such systems should only be considered if they clearly improve the game and fit the available development time.

---

## Credits and asset licensing

LAST SIGNAL includes third-party Unity assets and imported models, textures, materials, sounds and tools. Their presence in this repository does not make them open-source or grant permission to redistribute them.

Before publishing a build or sharing the repository:
- Keep a record of every asset source and its licence.
- Check whether the licence allows use in a competition submission, team repository, public GitHub repository and standalone game build.
- Do not redistribute original asset packages or source files unless the applicable licence permits it.
- Keep required attribution where the asset provider requests it.
- Confirm that every team member who needs access has the appropriate licence or access rights.

---

## Project principle

**Build the complete rescue journey first. Polish and expand it second.**

Every major feature should help the player understand the island, make progress towards restoring communication, or make the final rescue transmission feel earned.
