# LAST SIGNAL: Echoes of the Lost Isle

> **One island. One survivor. One last chance to be heard.**

LAST SIGNAL is a single-player, third-person survival-adventure game built in Unity 6 for the **GAMORA Gaming Buildathon**. After a crash, you wake on a remote tropical island with no signal and no rescue. Explore, collect radio parts, survive the hazards, restore the generator, repair the radio and hold out through a storm while the rescue signal transmits.

[Screenshot or GIF here: add 2 or 3 images of the island, the HUD and the final stand]

---

## Contents

- [Quick facts](#quick-facts)
- [Features](#features)
- [How to play](#how-to-play)
- [Controls](#controls)
- [Missions](#missions)
- [Survival and failure](#survival-and-failure)
- [Cinematics](#cinematics)
- [Minimap](#minimap)
- [Running the game](#running-the-game)
- [Project structure](#project-structure)
- [Technical notes](#technical-notes)
- [Known limitations](#known-limitations)
- [Credits and AI disclosure](#credits-and-ai-disclosure)

---

## Quick facts

| | |
|---|---|
| Genre | Third-person survival adventure |
| Players | Single player, offline |
| Platform | Windows PC |
| Engine | Unity 6 (6000.6.10f1) |
| Render pipeline | Universal Render Pipeline 17.6 |
| Camera | Cinemachine 6.6 orbit camera |
| Language | C# |
| Main scene | `Assets/FinalGraphics.unity` |

## Features

- Six-objective story: crash site, abandoned camp, radio parts, generator, radio repair, rescue transmission.
- **Survival health system**: fall damage, drowning, hazard zones, medkits, checkpoints and respawn.
- **Missions you can fail**: an order-based breaker puzzle that shocks you for mistakes, and a timed storm final stand with telegraphed lightning.
- **Cinematic intro and ending**: crash video, white flash, silence, "DAY 1" title card and an eyes-opening wake-up; a "SIGNAL RECEIVED" card and a helicopter rescue at the end. A live film-look overlay and skip support are included.
- **Baked minimap** in the corner plus a large full-island map.
- Survivor notes that tell the story, and a mood controller that shifts the lighting as you progress.
- Main menu, pause menu, settings with saved master volume, game-over and victory screens with run time.
- Performance work: nested canvases, text updated only on change and cached lookups.

## How to play

1. Press **Start** on the main menu. The intro plays, then you get control.
2. Follow the objective in the mission panel.
3. Watch your health. Pick up medkits and avoid hazards, deep water and big falls.
4. Reach the radio, repair it and survive the storm until the signal is sent.

## Controls

| Action | Input |
|---|---|
| Move | W A S D / arrow keys |
| Look / orbit camera | Mouse |
| Jump | Space |
| Interact | E |
| Read a survivor note | F |
| Toggle large map | M |
| Pause | Esc |
| Skip cinematic | Hold Space, Enter or Esc for 0.6 s |
| Collect parts and medkits | Walk into them |

## Missions

| # | Objective ID | Objective | Details |
|---|---|---|---|
| 1 | `inspect_wreckage` | Investigate the Crash Site | Inspect the wreckage |
| 2 | `discover_camp` | Discover the Abandoned Camp | Explore the jungle to the camp |
| 3 | `collect_radio_components` | Collect Radio Components | Circuit board, antenna cable, power module |
| 4 | `restore_power` | Restore the Power Supply | Press the breakers in the correct order; survivor notes hint at it |
| 5 | `repair_radio` | Repair the Communication Radio | Install the three collected parts |
| 6 | `transmit_signal` | Transmit the Rescue Signal | Survive the 60-second storm at the radio |

Progress is accepted only for the active objective, and collectible IDs are unique.

## Survival and failure

| Mechanic | Behaviour |
|---|---|
| Health | 100 points, shown on the HUD with a damage flash |
| Medkits | Restore 35 points when walked into; kept if health is full |
| Falls | Safe up to 4 m, then 12 damage per extra metre |
| Deep water | 20 damage per second below the drown height |
| Hazard zones | 15 damage per second; can switch off after power is restored |
| Breaker puzzle | A wrong press trips every breaker, resets the objective and deals 25 damage |
| Final stand | Stay within 12 m of the radio for 60 s. Lightning is marked on your position and lands 1.4 s later for 30 damage. Leaving the radius for 5 s fails the attempt (retry allowed) |
| Death | Game-over screen, then respawn at the last objective checkpoint |

All values are serialized in the Inspector and can be tuned.

## Cinematics

`CinematicPlayer` (on the `Cinematics` object, linked from `GameManager`) plays the intro and ending.

- **Intro:** video, white flash, silence, "DAY 1 · No signal. No rescue. One island." title card, then a wake-up where the eyelids open and close a few times before control and the first objective.
- **Ending:** world fades out, "SIGNAL RECEIVED / Rescue is on the way." card, rescue video, victory screen.
- **Film-look overlay** over the videos: grain, vignette, flicker, scratches, tint, hand-held shake, slow zoom, letterbox bars and subtitles. Every value is tunable in the Inspector.
- Without video clips assigned, the title card and wake-up still play. Clearing the `Cinematics` field on `GameManager` disables cinematics entirely.
- Video spec: 16:9, 1080p, 24 fps, H.264 MP4, about 10 to 15 s.

## Minimap

A single top-down image is baked in the editor and drawn as a UI texture, so there is no runtime camera render.

- Re-bake after changing the terrain: use the **Minimap Baker** tool in the Unity editor, which writes `Assets/Maps/MinimapTexture.png` and `MinimapData.asset`.
- The corner map rotates with the camera. **M** opens a large north-up map.
- The minimap is hidden during menus, cinematics, pause and end screens.

## Running the game

**Packaged build (Windows 10/11, 64-bit):** unzip the build folder, keep all files together and run the game executable. No installation or internet needed.

**From source:**

1. Install Unity Hub and Unity **6000.6.10f1**.
2. Clone this repository and add the folder in Unity Hub.
3. Open the project (first import takes several minutes).
4. Open `Assets/FinalGraphics.unity` and press Play.

## Project structure

```text
Assets/
├── FinalGraphics.unity          Main scene (the one in the build)
├── Scripts/
│   ├── GameManager.cs           Game states, menus, volume, win/lose, cinematics hooks
│   ├── PlayerController.cs      Movement and jump
│   ├── Missions/                MissionManager, MissionInteractable, MissionCollectible
│   ├── Interaction/             PlayerInteraction (proximity prompt, E key)
│   ├── Survival/                PlayerHealth, MedKit, DamageZone
│   ├── Challenges/              BreakerPuzzle, BreakerChallenge, TransmissionChallenge
│   ├── World/                   LoreNote, MoodController, ObjectiveReward, PlayerAnimation
│   ├── Cinematics/              CinematicPlayer (intro, ending, film-look overlay)
│   └── Map/                     Minimap, MinimapData, Editor/MinimapBaker
├── Maps/                        Baked minimap texture and data
├── Cinematics/                  Intro and ending video clips
├── Audio/                       Music and SFX
└── (third-party asset packs)
```

## Technical notes

- Systems are small `MonoBehaviour` scripts coordinated through `MissionManager.Instance` and `GameManager.Instance`.
- `GameManager` states: MainMenu, Playing, Paused, Cinematic, Won, GameOver.
- Input uses the legacy `Input` calls; the Input System package is installed but not used by gameplay.
- Master volume is stored in `PlayerPrefs` (`MasterVolume`).
- Most UI (minimap, cinematic overlay) is built at runtime from code with procedurally generated sprites, so there are few extra assets to manage.

## Known limitations

- One level, no save/load. Dying respawns at the last objective checkpoint.
- Windows only; no gamepad or key rebinding.
- Intro and ending videos are AI-generated and can show visual artefacts despite the overlay.
- One music track and a small set of sound effects; no voice acting.
- Several other scenes and unused assets remain in the repository from development.

## Credits and AI disclosure

**Team:** Yasindu Sasmitha (project lead, design, level building, integration, testing). [Add other team members and roles.]

**AI usage**
- C# systems were written and revised with Claude (Anthropic), then integrated and tested in Unity by the team.
- The intro and ending videos are AI-generated with [name the tool].
- Planning help and documentation (including this README) were drafted with Claude.

**Third-party assets:** The project uses imported asset packs, plus music and sound effects from free libraries. Their presence in this repository does not grant redistribution rights. [Fill in each pack, its source and its licence before submitting.]

| Asset | Source | Licence |
|---|---|---|
| Environment packs (Free Island Collection, Coconut Palm Tree Pack, Mountain Terrain, Swamp House, Towers, Transformer substation, Survival Tools and others) | [Source] | [Licence] |
| Character and animation | [Source] | [Licence] |
| Water (ShoreLine) | [Source] | [Licence] |
| Visual effects (Vefects) | [Source] | [Licence] |
| Music: Brian Lucas Project, "Wave and Wind 4 at Pawleys Island" | [Source] | [Licence] |
| Sound effects: Mixkit and other free sources | [Source] | [Licence] |
| Unity packages: URP, Cinemachine, Input System, TextMeshPro, Timeline | Unity Technologies | Unity package licence |

---

**Build the complete rescue journey first. Polish and expand it second.**
