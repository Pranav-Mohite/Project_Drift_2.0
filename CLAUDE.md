# CLAUDE.md — Project Drift

> Context file for Claude Code. Read this fully before touching code. Update the **Status** section at the end of every working session.

## 1. What this game is

**Project Drift** is an **arcade touge drift racer** from Nullborne Games, built in Unity 6 with URP (direction changed from rally on 2026-12-19). Inspired by Initial D: drifting down mountain passes to Eurobeat.

- **Arcade, not sim.** Drifting is the main mechanic, the player controls it, and the handbrake is the player's best friend.
- **Wide, forgiving roads** (18 m by default since 2026-12-25, at Pranav's request; was 16 m, and 20 m before that), not realistic narrow passes.
- The game generates a mountain and a downhill pass. Players can later edit and share it.
- **Music:** the level lasts as long as the song, and the track lights react to the beat. No beat-timing bonus. An endless mode is planned.
- **Never ship or commit Initial D songs, names or logos** (copyright). Use original or licensed Eurobeat, and rename the AE86 before release.

Sections 5 to 9 were written for the rally version. Where they disagree with this section or section 10, this section and section 10 win.

**Art direction: pixel-art 3D, for the whole game including the road editor and UI** (decided 2026-12-18; reference: `Docs/pixel-look-reference.png`, style reference only, not our asset):

- Low-poly shapes with chunky, hard-edged texture pixels
- Dark outlines and saturated, mostly flat colours
- Textures: small (32×32 or so), **Point filter, no compression**
- Not built yet: try a low URP render scale with nearest-neighbour upscaling before writing a custom pass

The old pencil-sketch and blueprint style is dropped. Don't bring it back.

## 2. What already exists (don't rewrite without asking)

| System | State | Notes |
|---|---|---|
| Car controller | ✅ Feel approved 2026-12-19: original script, one fix; drift circle clamp added 2026-12-20, not yet driven by Pranav | Custom Rigidbody physics, **no WheelColliders**. Tune again after playtests |
| Beat lights | ✅ In `Song_Pass`, on the guardrails | `Music/BeatLights.cs` + `Song` asset. Also a switched-off `Beat Lights` object in `Test.unity`, with a generated placeholder loop |
| Combo scoring | ❌ To build | Old wall-distance scoring removed 2026-12-18; a new system replaces it |
| Modular gymkhana track pieces | ⚠️ Not in this repo | Prefabs are in the old `Project_Drift` project (`Assets/Prefabs/Track Parts`) |
| Pixel-art look | 🟡 Started | Terrain textures done. Outlines and low-resolution rendering still to build. The old `Project_Drift` has `Assets/Shaders/Outline.shadergraph`, which may be reusable |
| Terrain generation | ✅ Built (first version) | Seeded island, see section 5 |
| Mountain pass generation | ✅ Built (first version) | Scene `Mountain_Pass.unity`, see section 10 |
| Road/track editor | ❌ To build | Edits `RoadPath` points |
| Surface-aware physics | ❌ To build | Connects roads to the car controller |
| Save/load tracks | ❌ To build | |

Existing scripts are in `Assets/Scripts` (no namespace, from the old project):

- `Car_Script_2.cs`: car physics, drift, suspension. Tunables are serialized fields on the prefab `Assets/_Project/Prefabs/AE86.prefab`. **Tune the prefab**, so every scene gets the change.
- The car, `Camera Parent` and `Controller Inputs` prefabs in `Assets/_Project/Prefabs` are all a scene needs to drive.
- `Vehicle_SFX_2.cs`: engine and skid audio.
- `Camera_Follow.cs`: camera rig. Needs the `camFollow` tag; the car needs the `Player` tag.
- `Controller_Mapping_NIS.cs`: gamepad input (New Input System). Must be in every scene with the car.

**Car feel, settled with Pranav (don't change without asking):**

- `Car_Script_2.cs` and the AE86 prefab values are Pranav's **original** (restored 2026-12-19 at his request), with one fix: `maxSteerValue` changes side when the car swings into the opposite slide, so counter-steering keeps its weight there. `oppositeSlideWeight` 0.6 was approved as just right (0.1 felt weightless, 1 too heavy). Pranav also set `latFriction` to 0.175 (original 0.125). Don't rework them. Only the unused Visual Scripting import and the `GameManager` call are left out, because this project has neither.
- **Drift circle clamp** (2026-12-20, at Pranav's request): `driftCircle` (metres, 0 = off) and `maxAngleOfDrift` on the AE86 prefab, in `ClampDriftCircle()`. It leaves grip and counter-steering alone. Measured: 18 gives a steady 16 m circle at 48° from 20 or 32 m/s, the same at any stick position.
- **Small circles are slower** (2026-12-25, at Pranav's request): the car kept about 22 m/s in any circle. `maxDriftPull` (35 m/s², 0 = off) on the AE86 prefab, also in `ClampDriftCircle()`, caps the sideways pull, so speed falls with the circle: 15 m/s at 5, 17 at 7.5, 21 at 12, and 24 at 18 (unchanged). It takes off at most 8 m/s², as without that limit a hairpin drift dropped from 30 to 19 m/s in half a second.
- Tuned versions were tried and dropped; the last one is in Git at `4c0567b`.
- Drifts start with the handbrake, or in the original car by themselves above 45 m/s at full steering. With the clamp off, holding the stick spins the car.
- **Keyboard steering** (2026-12-24, at Pranav's request; the stick is untouched): a drift ends after about 0.7 s of exactly zero steering, added up over the whole drift, so letting go between key taps ended it. In a drift, `SteerFromKey()` now moves the steering gradually (`keySteerSpeed` and `keyReleaseSpeed`, both 3 per second on the AE86 prefab). The 0.7 s counts from letting go of the key, and each tap restarts it, so taps never end a drift but letting go ends it as fast as the stick (Pranav found a slower exit wrong). Simulated: a tapping player holds 10 of 10 s (before about 2 s); drift ends 0.68 s after letting go, the same as the stick. Outside drifts the keys work as before.
- Pranav has since changed the prefab (seen 2026-12-24): `latFriction` 0.125, `driftCircle` 2, `maxDriftPull` 15, `maxAngleOfDrift` 80 (these three seen 2026-12-25), `oppositeSlideWeight` 1. The prefab wins over the numbers above.
- Top speed about 48 m/s.
- **Weight shift copy** (2026-12-25, at Pranav's request; the original must stay untouched): `Car_Script_3.cs` on `Prefabs/AE86_WeightShift.prefab`, in `Assets/Scenes/Weight_Shift.unity` (a copy of `Free_Roam`; not in the Build Settings). Since 2026-12-25 the three mountain levels (`Mountain_Pass_Morning`, `MidDay`, `Night`) and `Free_Roam` use it too, at Pranav's request; `Menu`, `Song_Pass`, `Random_Terrain` and `Test` keep the original. Best times saved before that day were driven with the original car.
  - The original fakes weight with a constant push on the wheels (`maxSteerValue`, `constTurnForce...`). The copy has none. `ShiftWeight()` leans the body against its acceleration, so the springs load the tyres on that side (`wheelLoads`). In a drift the loaded rear tyre pushes harder (keeps the slide going), and the tyres hold where the weight is: lifting off or braking moves it forward and turns the car in, the throttle moves it back.
  - Tune on the prefab: `weightHeight` 0.14 (lean; from about 0.2 the inside wheels lift and the turn stutters) and `weightEffect` 0.5 (at 1 counter-steering is slow). Wheel pushes act level with the centre of mass (`Level()`), or they tip the car the wrong way.
  - **Quicker turns** (2026-12-25; Pranav drove it and found it heavy): without the constant push it had half the original's turning force, so on its prefab `turnSpeed` is 7 (was 5), `driftTurnSpeed` 10 (5) and `maxDriftTurnSpeed` 14 (7). Measured on the same input: slides out as fast as the original, similar donut (11 m/s, 255°/s), crosses to the other side in 1.1 s (original 1.75), and turns about 17% quicker outside drifts. 14/18 is quicker still, but whips round harder than the original. Pranav has since tuned it (seen 2026-12-25): `driftTurnSpeed` 7, `maxDriftTurnSpeed` 10, `weightHeight` 0.1, `weightEffect` 2. The prefab wins over the numbers above.
  - **Scandinavian flick** (2026-12-26, at Pranav's request), `Flick()` in `Car_Script_3`. **The handbrake is the hero** (Pranav): pull or tap it and steer away from the corner, then steer hard into it, and the car swings round (`flickKick`). **Only the handbrake starts a drift in this car** (2026-12-26): lifting or braking used to set up a flick too, and the original's own drift above 45 m/s at full steering counted every key tap. Pranav got random drifts at speed, so both are gone here.
    - On the prefab, all set by Pranav: `flickKick` 2 (rad/s; 0 = off; higher = quicker), `flickSpeed` 20 m/s (slowest speed), `flickTime` 1 s (time to snap back, and how long a handbrake tap counts).
    - The swing builds up and fades over `flickSmooth` (1 s, set by Pranav), as a kick in one step looked like a push to Pranav. Counter-steering stops it. One pull of the handbrake gives one flick.
    - The handbrake starts a drift at once, so the flick also works in a drift, but only while the slide is under 25° and with over 90% steering. Past that, steering the other way is counter-steering and must never kick. A full counter-steer very early in a handbrake drift (under 25°) does count as a flick.
    - It measures the sideways pull, not `wheelLoads`, which are tiny at Pranav's `weightHeight` of 0.05. Simulated on flat ground: 45° slide about 0.9 s after the snap (handbrake alone: 1.2 s).
  - Pranav's tuning seen 2026-12-26: `turnSpeed` 7, `driftTurnSpeed` 7, `maxDriftTurnSpeed` 12, `weightHeight` 0.05, `weightEffect` 1.5, `maxDriftPull` 20.
  - **Weight display** (2026-12-25, at Pranav's request), bottom right in `Weight_Shift` only: `Race/WeightDisplay.cs` on `Race Screen` moves a red circle over Pranav's `Assets/Assets/Textures/Car_Silhouette.png` (top = front) to the middle of `wheelLoads`. `exaggerate` (1.5; 1 = the true place) makes small shifts easier to see. The wheel places in the picture are constants in the script, so update them if the picture changes. Look: `#weight` in `Drift.uss`.
  - The camera, sounds, lights and race screen read either car through `AnyCar.cs`. `DriftFlow` (`Song_Pass`) still only knows the original.
- Camera values are the ones Pranav set in the Test scene, now on the prefab: 7 m back, 4 m up, `followSmooth` 12, turn speed 8, 3 in drifts.
- **Wider view in drifts** (2026-12-25, at Pranav's request): in a drift the view widens by `driftFov` (20°, set by Pranav; 0 = off; on `Camera Parent`) for a feeling of speed, on top of the widening with speed (`speedFov`). It eases in and out over about 1.5 s (`driftFovTime` 0.6), as a quick change felt sudden to Pranav. The camera moves in to match, so the car stays the same size on screen.
- Known: lifting off takes about 0.7 s to act (`throttleSpeed` 1.5), which makes corners run wide.
- Test track: `Test Track` in `Assets/Scenes/Test.unity`, 1.7 km, 20 m wide, with 28–34 m hairpins.
- **Free roam** for players to learn the controls (2026-12-21): `Assets/Scenes/Free_Roam.unity`, a copy of `Mountain_Pass_MidDay` (same sky, fog, sun, post-processing) without the mountain. A flat 300 m asphalt lot (`FreeRoamGround.mat`, 4 m per tile like the road; was 600 m, Pranav found it too big), guardrails on all four sides with slippery invisible walls behind them, 17 striped pillars (`Stripes.mat`): a donut pillar in the middle, a figure-eight pair at z = 70, a turnaround at z = 118, a 7-pillar drift slalom down the left side and a 6-pillar ring (22 m radius) on the right, plus 6 slalom cones in front of the start that can be knocked over. Outside the walls: 1,003 of the mountain's trees (static GameObjects, scale 5 × height 1.4, 7 m apart, a 36 m band) on a mossy grass floor (`FreeRoamGrass.mat`). Measured: 163K triangles at most, about 60 fps in the Editor. Backspace (the car's own reset) returns the car to its start.

**Menu, timer and saved times** (2026-12-22). Open `Assets/Scenes/Menu.unity` and press Play. It is first in the Build Settings.

- `Race/Menu.cs` + `UI/Menu.uxml`: random mountain, set seed, completed levels, free roam, quit. Morning, Day and Night are the three `Mountain_Pass_*` scenes; each button is named after its scene. The seed (up to 15 digits) goes over in `IslandGenerator.MenuSeed`, a `long`. The generators take an `int`, so longer seeds are wrapped with `% int.MaxValue`; the full number is what is shown and saved. It is 0 when a mountain scene is opened directly, which shows the old seed/width test panel; from the menu that panel is hidden.
- **Road width slider** (2026-12-25, at Pranav's request) on the seed and time of day page: 10 to 30 m, starting at `width` in `MountainRoad.asset` (`road` on `Menu`). It goes over in `IslandGenerator.MenuWidth` (0 = the asset's width) and doesn't change the route. Each width has its own best time, and a replay from the list uses the saved width. Times from before this have no width and count as 16 m.
- **Completed levels list** (2026-12-24, at Pranav's request): the D-pad or left stick moves the selection and the list follows; the right stick only scrolls (`scrollSpeed` on `Menu`). For that, the right stick was removed from `UI/Navigate` in `Assets/InputSystem_Actions.inputactions`, which the pause menu uses too. No horizontal scroll: rows are as wide as the list.
- `Race/RaceScreen.cs` + `UI/Race.uxml`: on `Race Screen` in the mountain scenes and `Free_Roam` (no `island` there = pause menu only). The clock starts when the car moves and stops at the finish line where the last turning circle begins: a checkered line on the road (`FinishLine.mat`) under a checkered gate (`FinishGate.mat`, unlit so it shows in shade and at night). Both use Pranav's `Textures/Road/Finish.png`, with 0.75 m squares. Escape or gamepad Start pauses. Restart puts the car back without rebuilding the mountain.
- **Light switch** (2026-12-23), the mountain levels and free roam: L or D-pad up turns the car's beams and the head and tail light glow off and on (`Race/CarLights.cs` on the AE86 prefab; only Night starts with the lights on, since 2026-12-24). A hint shows at the bottom left.
  - The beams are `Prefabs/Headlights.prefab` (2026-12-24), a child of the car in the AE86 prefab, so every scene has them; the `Headlights` object is switched off in Morning, MidDay, `Free_Roam` and `Menu`. If they get deleted, drag the prefab onto the car prefab and set it as `Headlights` on `CarLights`. They are low beams: two spots with the beam pattern `Textures/LowBeam.png`: brightest just below the horizon, higher on the left for left-hand traffic, fading out up the trees and to the sides. A hard top edge looked cut off on the trees to Pranav. The pattern is made for Pranav's 97° cone; his colour, cone and soft shadows are set on the AE86 prefab. Shadow strength is 0.6, as full strength put black bands from the guardrail across the trunks. The shadows cost about 140K triangles (811K at a hairpin).
  - **Moonlight** (2026-12-24, Pranav's idea): in the night level, `Race/Moonlight.cs` on the Directional Light brightens the moon from 0.075 to 0.15 over 2 s when the car's lights go off, like eyes getting used to the dark, and back in 0.3 s when they come on. It also softens the moon's shadows to 0.35, as the road under the trees was pitch black. **Lights off must stay harder than lights on** (Pranav: at 0.3 you saw more without lights), so the fog also turns black and thick (`darkFog` 0.03) and only the road close by shows.
- **Brake lights** (2026-12-23), every scene: `CarLights` brightens the tail lights and throws a little red on the road for the brake pedal or handbrake (`Car_Script_2.Braking`, read only; handling untouched). Reversing doesn't light them.
- **Tail light trails** (2026-12-24, from Pranav's Initial D picture), every scene: two red streaks behind each tail light in a drift, drawn by `CarLights`. After the drift they stay on the car and dim over `trailFade` (1 s). The streaks are the `Tail Light Trails` object in the AE86 prefab (`TailTrail.mat`; Time = length, Width = thickness). `showTrails` on `CarLights` turns them on or off (2026-12-25). Picture: `Docs/tail-trails.png`.
- `Race/LevelTimes.cs`: best time per seed, time of day and road width, last driven first, in `level-times.json` in `Application.persistentDataPath`. That folder uses the company and product name, so renaming either one starts an empty list. Changing the road generator or road settings makes old times unfair, as the same seed gives another road. Runs on a road whose length was changed in the test panel aren't saved. **Tools > Drift > Check Times** tests it.
- UI is UI Toolkit; the look is in `UI/Drift.uss`. `UI/PixelDrift.ttf` is our own 5×7 font (capitals, digits and basic punctuation only; lowercase shows as capitals). Keep font sizes multiples of 8.
- `Car_Script_2.ResetCheckPoints` was added so that Backspace after a restart can't jump to a place from the last run. Car feel is untouched.

**The song picks the seed** (2026-12-24, first version). Open `Assets/Scenes/Song_Pass.unity` and press Play: a copy of `Mountain_Pass_Night` where the song picks the mountain and plays during the run. It uses Remember Me (seed 73494334, 4.6 km); `Tokyo Drift.asset` (seed 645048494, 4.4 km) is there too, without a tempo.

- `Song.seed` is a hash of the song **file**, filled in by itself in the Editor when the clip changes. The same file always gives the same mountain; another encoding or changed tags give another one. `Music/SongLevel.cs` on the `Song Level` object passes it to the generator and restarts the song with the run. The song loops.
- To use another song: Create > Drift > Song, set the clip and `bpm`, and drag the asset onto **Beat Lights > Song** on `Song Level`.
- **Beat lights:** `SongLevel` builds 3 m bars with 3 m gaps on top of both guardrails, and `BeatLights` flashes them. Picture: `Docs/beat-lights.png`. With `bpm` set, the flashes follow the song's clock exactly; measure it to two decimals, plus `firstBeat`. Remember Me: 153.76 and 0.045 s, steady from start to end. With `bpm` 0 it listens for the bass, which put only 58% of flashes on the beat in this song.
- **Drifting drives the show** (2026-12-24; Pranav: the lights were just there, they want the Initial D feeling, so the music must belong to the player's driving). `Music/DriftFlow.cs` on `Song Level`: while cruising the song is muffled and quieter and the bars are dim blue. A drift (over 10°, 8 m/s) opens the song and turns the lights to full pink in 0.5 s. No beat light on the car: it was tried and Pranav had it removed. It holds 1.5 s after a drift, so linked corners keep it going, then fades in 2 s. Spins (over 100°) don't count. It only reads the car; handling is untouched. No beat-timing bonus. Picture: `Docs/drift-flow.png`.
- **Lighting** (2026-12-24): brighter than the Night level, as Pranav found it pitch black; 0.45 was then too strong. Moon 0.3 with shadow strength 0.5 (Night: 0.075 and 1), ambient light raised to a soft blue. No `Moonlight` here: Pranav wants the same light with the car's lights on or off. Only `Song_Pass`; the Night level is unchanged and keeps `Moonlight`.
- The songs in `Assets/Assets/Eurobeat` are copyrighted: the folder is in `.gitignore`, and `Song_Pass` is **not in the Build Settings**, so neither gets committed or shipped. Keep it that way until there is a licensed song. Runs there are saved, but the completed levels list hides scenes that aren't in the build.
- Not built: road length matched to the song, finding a song's tempo by itself, players adding their own file.

Keyboard driving still uses the old `Input` class, so **Active Input Handling must stay on Both**.

## 3. Tech stack and conventions

- **Unity 6.7 (6000.7.0f1) + URP.** Use only Render Graph APIs; never `Execute()`/`CommandBuffer` paths from before Render Graph.
- **Splines:** use the official `com.unity.splines` package for road paths.
- **Input:** New Input System.
- **Math-heavy generation:** use `Unity.Mathematics` plus Burst/Jobs where it pays off (terrain noise, mesh generation). Get it correct first, then optimize.
- **Data:** track and plot data are plain serializable C# classes saved as JSON. No scene-baked editor state.
- **Namespaces:** `Nullborne.Drift.<Area>` (for example `.Car`, `.World`, `.Roads`, `.Race`). Don't use `.Terrain` or `.Editor`: they hide the Unity types with those names.
- **Folders:** `Assets/_Project/{Scripts,Prefabs,Materials,Shaders,ScriptableObjects,Scenes}`.
- **ScriptableObjects for tunables:** car tuning profiles, road type definitions, terrain generation presets. Designers should never edit code to change a number.
- **Prefer composition:** small MonoBehaviours, with logic in plain C# classes where testable.
- Explain a change before making large refactors to existing systems.

## 4. Architecture overview

```
GameModeManager  (Edit <-> Drive state machine)
 ├── IslandGenerator        → builds terrain from seed + preset
 ├── StageGenerator         → start/finish squares → writes a route into RoadNetwork
 ├── TrackEditor            → tools: draw road, edit node, delete, place props
 │    ├── RoadNetwork       → graph of nodes + spline segments (pure data)
 │    ├── RoadMeshBuilder   → spline → mesh, per road type
 │    └── TerrainDeformer   → flatten/carve terrain under roads
 ├── TrackValidator         → is the track raceable? start/finish, checkpoints
 ├── RaceSession            → spawns car, timing, checkpoints, combo scoring
 └── TrackSerializer        → JSON save/load (seed + road network)
```

Key rule: **`RoadNetwork` is the single source of truth.** The stage generator and the Bezier editor both write to it. Meshes, colliders, terrain deformation and checkpoints are all *derived* from it and can be rebuilt at any time. This keeps undo/redo and save/load simple.

## 5. Terrain plot generation (Phase 1)

**Goal:** a seeded random plot of roughly 1–2 km², generated in under 2 seconds.

**Built (2026-12-18).** Scene: `Assets/Scenes/Random_Terrain.unity`, press Play. Picture: `Docs/island-seed-3.png`.

- `World/IslandShape.cs`: pure code, seed + preset → heights, texture weights, flat start spot. Same seed always gives the same island.
- `World/IslandGenerator.cs`: on the `Island` object. Builds the terrain at runtime, places the car, has a temporary seed/Reroll panel, and returns the car to the start if it drives into the sea. **Sea level is y = 0.**
- `World/TerrainPreset.cs` + `ScriptableObjects/MountainIsland.asset`: all the numbers to tune.
- `Textures/Terrain`: 32×32 point-filtered sand, grass, rock and snow. Edit the PNGs to restyle the island. Rock (and Meadow's Moss and Earth) are 128×128 since 2026-12-21, tiled every 16 m (same 12.5 cm pixels): built from shifted, flipped patches of the 32×32 originals (still in Git) so no 4 m grid shows. Gold and Rust share pictures with Earth and Moss, so their layers start at offset (8, 5).
- **Tools > Drift > Check Islands** tests 12 seeds; run it after changing the preset or noise.
- Measured: 1.2 km plot, about 0.9 km of land across, full island in about 0.7 s in the Editor.
- Known gap: some seeds (for example 2 and 5) are fairly flat. Mountain coverage is fixed in `IslandShape`, not in the preset yet.

Original plan:

- Use the Unity `Terrain` + `TerrainData` heightmap (simplest path; deformation works well with it).
- Height = layered **fBm Perlin/Simplex noise**, plus **domain warping** for natural ridges.
- `TerrainPreset` ScriptableObject: octaves, frequency, amplitude, warp strength, water level, tree density.
- Biome presets: *Forest Hills*, *Desert Canyon*, *Snow Pass*, *Coastal*.
- Features:
  - [x] Seed input + "Reroll" button (like picking a map tile in C:S)
  - [x] Water plane at water level; rivers optional later
  - [ ] Scatter trees/rocks with Poisson-disc sampling; keep them clear of roads
  - [x] Plot boundary: the sea
- **Style:** pixel-art terrain textures, small and point-filtered. The planning grid is a simple pixel-style overlay, shown only while planning or editing.

## 6. Road / track editor (Phase 2, the core)

### 6.1 Feel target: Cities: Skylines road tool
- **One Bezier tool** (like a pen tool) instead of separate Straight/Curved/Freeform modes:
  - Drag a point to move the road; drag its handles to change the curve.
  - Click on the road to insert a point; delete points; click empty land to extend or draw a new road.
  - Select a section and **reroll** it.
- Handles stay in line with each other, so the road never kinks.
- Edit from above: **height follows the land**, with a raise/lower control per point for exceptions.
- The generator outputs **few points** (about one per 60–100 m), so a 3 km stage has about 30–50 to edit.
- Other tools: Upgrade (change the surface type of a segment), Delete.
- Route finding uses the fine height data, **not** the planning grid. Roads built from grid squares look blocky.
- Starting limits: normal grade up to 12%, short stretches up to 20%; corner radius about 30 m for full-speed corners, tighter for hairpins.
- **Snapping:** grid snap, angle snap (15°), and snap to existing nodes/segments to create junctions.
- **Live preview mesh** in a see-through pixel-style material. Turn it red when invalid (too steep, too tight, crosses itself without a bridge).
- **Elevation control:** Page Up/Down or the scroll wheel raises/lowers nodes. Above-terrain spans automatically become bridges; below-terrain spans become cuts or tunnels.
- Undo/redo with a command pattern over `RoadNetwork` operations.

### 6.2 Data model
```csharp
class RoadNode    { int id; float3 position; List<int> segmentIds; }
class RoadSegment { int id; int startNode, endNode; float3 tangentA, tangentB;
                    string roadTypeId; float width; }
class RoadNetwork { List<RoadNode> nodes; List<RoadSegment> segments; }
```
Each segment is converted to a `Spline` (Bezier knots) for mesh generation and for sampling.

### 6.3 Road types (`RoadTypeDefinition` ScriptableObject)
| Type | Grip | Notes |
|---|---|---|
| Tarmac | High | Fast and clean; good for long drift chains |
| Gravel | Medium-low | Classic rally; loose, slides easily |
| Dirt / Mud | Low | Slow; adds rolling resistance |
| Snow / Ice | Very low | Drift-heavy |
| Jump ramp | — | Special piece with a launch angle |
| Bridge | Tarmac | Auto-generated when the span is elevated |
| Water splash | Low | Shallow ford with a drag zone + spray VFX |

Fields: `gripMultiplier`, `rollingResistance`, `lateralSlipMultiplier`, `width`, `material`, `cost`, `maxGradient`, `minTurnRadius`, `audioSurface`.

**Reuse the existing gymkhana modular pieces** as placeable "props/features" (donut circles, cone gates, hairpin pieces) that snap onto road nodes.

### 6.4 Road mesh generation
- Sample the spline at a fixed arc-length step (for example 1 m). Build a cross-section strip: road surface + shoulders + edge lines.
- **Conform to terrain:** raycast/sample terrain height at each sample. Blend between the road's own height profile and the terrain.
- **Bank angle** (camber) support on curves: optional, editable per segment.
- Generate a `MeshCollider` per segment (or per chunk) and tag it with a `SurfaceTag` component holding the road type.
- **Junctions:** start simple (overlapping meshes with a decal patch). Proper intersection meshes come later.

### 6.5 Terrain deformation
- When a road is committed, flatten the terrain heightmap under the road footprint plus a falloff band, using a smooth step.
- Paint the terrain alphamap under and around the road (gravel spill, dirt edges).
- Remove trees/details inside the footprint.
- Keep the original heightmap cached so deleting a road can restore the terrain (rebuild deformation from scratch over all segments; correctness beats cleverness).

### 6.6 Track logic
- **Start/Finish:** player places a Start gate and a Finish gate (or the same gate for a loop circuit).
- **Checkpoints:** auto-generated every N metres along the shortest valid path from start to finish. The player can add or move them manually.
- **Validation (`TrackValidator`):** a path from start to finish exists, no segment exceeds max gradient, min turn radius is respected, and the track length is inside min/max. Show issues as pixel-art markers on the map.
- **Budget mode (optional, very C:S):** each road type costs money per metre. Challenge mode = build the best stage under a budget.

### 6.7 Editor camera and UI
- RTS camera: WASD pan, right-drag rotate, scroll zoom, edge pan optional. Clamp to the plot bounds.
- Bottom toolbar of road types as pixel-art icons; a side panel for segment properties.
- Readouts: track length, elevation change, estimated difficulty, cost.
- **Test Drive button:** spawn the car at Start, or at the cursor position (hold Shift) for quick testing of one section.

## 7. Car ↔ surface integration (Phase 3)

- Add an `ISurfaceProvider` query to the car controller: each wheel raycasts down, reads the `SurfaceTag` on the hit collider, or falls back to the terrain alphamap when off-road.
- The car applies `gripMultiplier`, `lateralSlipMultiplier` and `rollingResistance` **per wheel** (so two wheels on gravel and two on tarmac behaves correctly).
- Off-road (raw terrain) = rough grass surface: low grip, high resistance.
- Surface also drives: tyre audio, dust/spray particles, skid mark colour.
- **Don't fork the controller.** Inject multipliers into the existing force calculations.

## 8. Car controller tuning (parallel track)

The controller works but needs tuning. Approach:

1. **Move every magic number into a `CarTuningProfile` ScriptableObject** if it isn't already: engine torque curve, grip curves (lateral vs. slip angle), drift assist strength, counter-steer assist, weight transfer, downforce, handbrake grip loss, steering speed vs. velocity.
2. **Build a debug overlay** (toggle with F1): slip angle per wheel, lateral/longitudinal force vectors (Gizmos), speed, drift angle, current surface.
3. **Live tuning:** expose the profile in a runtime debug panel so values can change while driving. Save presets: *Arcade*, *Sim-lite*, *Ice*.
4. **Tuning order:** straight-line feel (accel/brake/top speed) → turn-in response → drift initiation (handbrake/flick) → drift hold (angle stability) → drift exit/recovery → behaviour on each surface.
5. **Test track:** a fixed debug scene with a skidpad circle, a slalom, a hairpin and a long sweeper, plus each surface type side by side.
6. Get real playtesters on the itch.io build. Tuning by feel alone is unreliable.

## 9. Save / load and sharing (Phase 4)

- Track file = `{ version, terrainSeed, terrainPresetId, roadNetwork, props, startFinish, checkpoints, bestTimes }`.
- Terrain is regenerated from the seed, then deformations are replayed from the road network. **No heightmap is stored.** Files stay small.
- Later: track share codes (Base64 of the compressed JSON), so tracks can be shared in Discord without a backend.
- Ghost replay of the best lap (record transform samples at 20 Hz).

## 10. Track generation plan (steps 1 to 3 built)

**Built (2026-12-19).** Scene `Assets/Scenes/Mountain_Pass.unity`, press Play. The panel has the seed, Reroll, Back to start and a **road width slider** (10–30 m). Changing the width keeps the same route. A **road length slider** goes from the normal pass (4 to 5 km) to one that winds around the ridges (6 to 7.5 km) with as many hairpins; the `long...` fields in `MountainRoad.asset` set the long end.

- `Roads/RoadPath.cs`: the road as editable Bezier points (plain data). Everything else is built from it.
- `Roads/RouteGenerator.cs`: walks from the summit to the plain. Long runs follow the hillside, so the bends come from its ridges and valleys; hairpins come in groups of 3 to 5 where it gets steep. Routes that need cuts over `maxCut` (30 m) are rejected. When it gets stuck it goes back a little and tries another way.
- `World/IslandShape.cs` `Erode`: simulated rain carves branching ridges and valleys (`erosion`, `valleyWidth` in the terrain preset; 0 = off, as in `Random_Terrain`). The road is planned on this gentle version; `RoadGround.Blend` then swaps in much rougher land (`wildErosion`) from 60 m away from the road. Each hairpin uses about 17 m of height, so drop limits length and hairpin count. Steeper mountains look better but leave no room for a 20 m road.
- **Mountain and road look approved by Pranav (2026-12-19).** Don't change `TougeMountain.asset` or `MountainRoad.asset` without asking.
- **No regular S-bends** (Pranav, 2026-12-19: they feel unnatural). Road and terrain must go hand in hand. Real references: Irohazaka (Route 120) and Gunma Route 251.
- `Roads/RoadGround.cs`: cuts the road into the hillside from the untouched heights.
- `Roads/RoadBuilder.cs`: surface, lines, guardrails. The car slides along the slippery walls and keeps its speed.
  - Guardrails (2026-12-21) use `Textures/Road/Guardrail.png`, 32×16 pixels, made from Pranav's reference picture. Each tile covers one 2 m post spacing and the rail's full height. Alpha clip cuts out the gaps between posts. Around hairpins (Pranav's choice), the rails use the red and white `GuardrailStriped.mat`, the Road object's 4th material in each scene. `RoadBuilder.FindHairpins` marks road that turns over 135° within 100 m: 15 stretches on the scene's seed. Rails are 0.2 m thick; the stripes repeat every 8 pixels so tiles join.
  - **Turn signs** (2026-12-21, from Pranav's picture): flat yellow chevron boards (`Textures/Road/TurnSign.png`, 32×88 with the pole; mirrored for right turns) behind the outside rail of every turn of 20° or more (all turns since 2026-12-23, at Pranav's request; the striped rails stay on hairpins only), every 30 m (10 m gave too many for Pranav), facing the car coming in. `RoadBuilder.FindTurns` finds them: 24 to 37 turns a road, 87 boards on seed 344393. At night they use `TurnSignNight.mat` (`Shaders/ReflectiveSign.shader`): no glow of their own, bright only where the headlights reach (up to 60 m). `turnSign`, `turnSignWidth` (1.2 m), `turnSignSpacing` and `turnSignAngle` are on RoadBuilder. `TurnSign.mat` is glossy with a faint glow so it reads by day (the signs face away from the sun) and at night. Unity drops the material's saved `_EMISSION` keyword when Play starts (cause not found), so `BuildSigns` switches it back on.
- **Look (2026-12-20, reference from Pranav: a misty autumn forest with blocky grass).** No sea, sand or snow here: `meadow` in `TougeMountain.asset` gives a flat plain at y = 0. Ground slots on the Island object, in order: Moss, Gold, Rust, steep slopes. Pranav (2026-12-21) set the Gold layer to the brown Earth picture and Rust to green Moss; slopes steeper than `rockSlope` (41°) use `Textures/Terrain/Rock.terrainlayer`, shared with `Random_Terrain`. Rock covers about 15% of the visible ground. No trees grow on it (Pranav, 2026-12-21), so the walls show; the highest bank beside the road on the scene's seed rises 42 m. `Random_Terrain` keeps its sea.
  - The terrain uses our own `Materials/Ground.mat` (2026-12-23), a copy of URP's TerrainLit with **GPU instancing on**. Keep it on: the tiles are drawn instanced, and with URP's own material builds stripped that shader, so the ground was plain white in builds but fine in the Editor.
  - Grass tufts are Unity terrain details (`Prefabs/Grass`, `Textures/Meadow`), planted only within 140 m of the road by `IslandGenerator.PlantGrass`. `grassDensity` is on the Island object.
  - Fog is in the scene's Lighting settings (0.0028). `Shaders/MistySky.shader` uses the fog colour at the horizon.
  - **Forest (2026-12-20):** Pranav's six tree prefabs (`Assets/Prefabs`), placed by `IslandGenerator.PlantTrees` and drawn by `World/Forest.cs` with instancing (they are not terrain trees or GameObjects). `trees`, `treeScale` (4.4), `treeHeight` (1.4, extra height), `treeSpacing` (6 m) and `denseForest` (55 m) are on the Island object. About 18,000 trees (none on rock slopes over `rockSlope`), at most about 6,100 drawn in one view; branches stay 1.5 m off the road edge. Materials need GPU instancing on.
  - **Polygon budget (Pranav, 2026-12-20): under 700K, 1 million at most**, as Unity's Stats window counts them (every shadow and depth pass counts again). Measured at 22 spots: 476K on average, 614K at most. What keeps it down: trunks beyond 45 m are 8-triangle boxes (the prefabs' trunks have 76 to 117), the road mesh is cut into pieces of 24 samples, and grass stops at 80 m (the Terrain component's detail distance on Island).
  - **Sun rays:** Pranav added `Shaders/SunRays.shader` by hand, as a Full Screen Pass on `PC_Renderer`. They should look pixelated, but with no dither pattern. They read the shadow map, so they need long tree shadows. Shadow distance in `PC_RPAsset` is 200 m.
  - **Hidden things aren't drawn:** `World/Sightlines.cs` works out, for each 24 m of road, what can be seen over the terrain. The ground is 256 tiles; those never seen from the road are switched off (147 of 256 on the scene's seed). This relies on the camera staying on the road. `hideUnseen` off shows everything. Unity's baked occlusion culling can't be used, as the land is generated at Play.
  - **Pixelated skies** (Pranav, 2026-12-24): the skybox textures are imported at 1024 (cube maps at 256 a side, the same pixel size) with Point filter and no compression; the 4096 PNGs are untouched. 512 was too pixelated for Pranav. `MistySky.shader` snaps to the same grid. Give any new sky the same import settings.
  - Ambient light is a fixed gradient, so shaded leaves don't go black.
  - **Lens flare (2026-12-21):** a `Lens Flare (SRP)` component on the Directional Light, using `ScriptableObjects/SunFlare.asset`: five hard-edged hexagon and dot ghosts, hidden when trees cover the sun. Element position 0 is the sun, 0.5 the screen centre, 1 the mirror point. URP's Screen Space Lens Flare override was tried first and showed nothing visible on this sky. The skybox (`Sky_Anime_03_Day_a`) has a painted sun that doesn't turn with the light, so the flare and the painted sun can sit apart.
- **Driving down faces the sun** (Pranav, 2026-12-21): `IslandGenerator` turns its `sun` light so the start-to-finish direction points at it. The road and mountain are not changed; the sun's height (X rotation) stays as set in the scene. About two thirds of each road heads sunward; the return legs of hairpins can't.
- **No minimap** (Pranav, 2026-12-20: distracting). A whole-track map and a road-ahead strip were both tried and removed.
- **Turning circles at both ends:** `turnaroundRadius` (28 m) in `MountainRoad.asset`. `RouteGenerator.AddTurnarounds` adds the straight level stretch; `RoadEdge` in `RoadPath.cs` gives the road's sides to the mesh, walls and ground.
- `World/IslandGenerator.cs` runs it all when its `road` field is set; `Random_Terrain` leaves it empty.
- Tune `ScriptableObjects/MountainRoad.asset` and `TougeMountain.asset`, then run **Tools > Drift > Check Roads**.

**Goal:** press a button and get a new downhill mountain pass that's fun to drift, with a start and a finish.

**Road targets**

| | Target | Why |
|---|---|---|
| Width | 18 m | Pranav's choice, 2026-12-25 |
| Length | at least 4 km | Pranav wants every level to last 2 minutes or more |
| Corners | 13 to 18 hairpins in groups, with natural bends between | Like real passes |
| Hairpins | 46–58 m across | The original car needs room |
| Slope | about 4% on runs, 5.5% in hairpin groups, up to 12% | Longer road from the same height |
| Surface | Tarmac only | Other surfaces later |

The mountain is a 3 km plot with a drop of 330–400 m. A new mountain takes about 2 to 2.5 s.

**Steps**

| Step | Build | Done when |
|---|---|---|
| 1 | One hand-placed road: curve points → mesh, collider, flattened ground, guardrails | You can drift down it (new car feel is untested on slopes) |
| 2 | Touge mountain: an island preset with one tall main peak | There's room for a full pass |
| 3 | Random routes: summit start to a finish near the coast, from sweepers, 90s and hairpin chains that follow the slope | Every seed gives a complete road |
| 4 | Quality check: several routes per seed, reject overlaps and steep ones, keep the best mix of corners | 10 driven, most are fun |
| 5 | A complete run: start, finish, timer, quick restart | Ready for playtesters |

**Later:** Eurobeat and beat lights, endless mode, Bezier editing and sharing, rival ghosts, pixel-art look pass, car tuning from playtests. Save roads as editable curve points from step 1, so the editor needs no rebuild.

**Risks:** a 20 m road cuts deep into steep hillsides, so hairpins need gentler ground. Roads may feel the same; step 4 must catch that before more is built.

**Still to confirm**
- Guardrails currently let the car keep going, and the pass is downhill only. Pranav has not confirmed either yet.

## 11. Decisions and suggestions

**Decided (2026-12-18)**
- [x] 2026-12-19: arcade touge drift racer instead of rally; see section 1.
- [x] Game generates the island and the stage; the player edits it (idea 2).
- [x] Road editing is Bezier points and handles.
- [x] Build random terrain with basic textures first.
- [x] Pixel-art 3D is the only art style. No pencil sketch, no blueprint.
- [x] The car already handles normal mountain pass slopes (tested by Pranav).

**Suggested by Claude, not confirmed yet**
- [ ] Point-to-point stages first, circuits later
- [ ] Single path only, no junctions
- [ ] Time attack, then ghosts; no AI opponents
- [ ] Budget as an optional mode, later
- [ ] PC only

## 12. Rules for Claude when working on this repo

- Read the relevant existing script before proposing changes to it.
- Never replace the car physics with WheelColliders.
- Never use URP APIs from before Render Graph.
- Keep `RoadNetwork` as pure data with no `MonoBehaviour` dependencies, so it stays testable.
- New tunable values go in ScriptableObjects, not hard-coded constants.
- Write editor tooling as runtime code, because the track editor is an in-game feature, not a Unity Editor window.
- After a work session, update the **Status** section below.

## 13. Status

_Last updated: 2026-12-26_

- Current phase: **track generation**, steps 1 to 3 have a first version (section 10)
- Done: random island (first version), car feel, camera, beat lights, test track, drift circle clamp, autumn ground, fog, turning circles, forest, free roam, menu, run timer and saved times
- In progress: weight shift car, now in the mountain levels and free roam; no full run driven with it yet (section 2)
- Blockers: —
- To check: frame rate in `Mountain_Pass` (46 to 57 fps while driving through the forest, with Unity in the background; target 60. About 18 of 20 ms remain without trees, so check a build), and a full drive of a long road.
- Next up: drive full runs from the menu (section 10, step 5 is built but only tested by script), then playtesters.
