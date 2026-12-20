# CLAUDE.md — Project Drift

> Context file for Claude Code. Read this fully before touching code. Update the **Status** section at the end of every working session.

## 1. What this game is

**Project Drift** is an **arcade touge drift racer** from Nullborne Games, built in Unity 6 with URP (direction changed from rally on 2026-12-19). Inspired by Initial D: drifting down mountain passes to Eurobeat.

- **Arcade, not sim.** Drifting is the main mechanic, the player controls it, and the handbrake is the player's best friend.
- **Wide, forgiving roads** (16 m by default since 2026-12-20, at Pranav's request; was 20 m), not realistic narrow passes.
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
| Beat lights | ✅ Built, switched off | `Music/BeatLights.cs` + `Song` asset. `Beat Lights` object in `Test.unity`, with a generated placeholder loop |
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
- Tuned versions were tried and dropped; the last one is in Git at `4c0567b`.
- Drifts start with the handbrake, or by themselves above 45 m/s at full steering. With the clamp off, holding the stick spins the car.
- Top speed about 48 m/s.
- Camera values are the ones Pranav set in the Test scene, now on the prefab: 7 m back, 4 m up, `followSmooth` 12, turn speed 8, 3 in drifts.
- Known: lifting off takes about 0.7 s to act (`throttleSpeed` 1.5), which makes corners run wide.
- Test track: `Test Track` in `Assets/Scenes/Test.unity`, 1.7 km, 20 m wide, with 28–34 m hairpins.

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
- `Textures/Terrain`: 32×32 point-filtered sand, grass, rock and snow. Edit the PNGs to restyle the island.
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
- **Look (2026-12-20, reference from Pranav: a misty autumn forest with blocky grass).** No sea, sand or snow here: `meadow` in `TougeMountain.asset` gives a flat plain at y = 0 and moss, gold, rust and earth ground. `Random_Terrain` keeps its sea.
  - Grass tufts are Unity terrain details (`Prefabs/Grass`, `Textures/Meadow`), planted only within 140 m of the road by `IslandGenerator.PlantGrass`. `grassDensity` is on the Island object.
  - Fog is in the scene's Lighting settings (0.0028). `Shaders/MistySky.shader` uses the fog colour at the horizon.
  - **Forest (2026-12-20):** Pranav's six tree prefabs (`Assets/Prefabs`), placed by `IslandGenerator.PlantTrees` and drawn by `World/Forest.cs` with instancing (they are not terrain trees or GameObjects). `trees`, `treeScale` (4.4), `treeHeight` (1.4, extra height), `treeSpacing` (6 m) and `denseForest` (55 m) are on the Island object. About 19,000 trees, at most about 6,100 drawn in one view; branches stay 1.5 m off the road edge. Materials need GPU instancing on.
  - **Polygon budget (Pranav, 2026-12-20): under 700K, 1 million at most**, as Unity's Stats window counts them (every shadow and depth pass counts again). Measured at 22 spots: 476K on average, 614K at most. What keeps it down: trunks beyond 45 m are 8-triangle boxes (the prefabs' trunks have 76 to 117), the road mesh is cut into pieces of 24 samples, and grass stops at 80 m (the Terrain component's detail distance on Island).
  - **Sun rays:** Pranav added `Shaders/SunRays.shader` by hand, as a Full Screen Pass on `PC_Renderer`. They should look pixelated, but with no dither pattern. They read the shadow map, so they need long tree shadows. Shadow distance in `PC_RPAsset` is 200 m.
  - **Hidden things aren't drawn:** `World/Sightlines.cs` works out, for each 24 m of road, what can be seen over the terrain. The ground is 256 tiles; those never seen from the road are switched off (147 of 256 on the scene's seed). This relies on the camera staying on the road. `hideUnseen` off shows everything. Unity's baked occlusion culling can't be used, as the land is generated at Play.
  - Ambient light is a fixed gradient, so shaded leaves don't go black.
- **No minimap** (Pranav, 2026-12-20: distracting). A whole-track map and a road-ahead strip were both tried and removed.
- **Turning circles at both ends:** `turnaroundRadius` (28 m) in `MountainRoad.asset`. `RouteGenerator.AddTurnarounds` adds the straight level stretch; `RoadEdge` in `RoadPath.cs` gives the road's sides to the mesh, walls and ground.
- `World/IslandGenerator.cs` runs it all when its `road` field is set; `Random_Terrain` leaves it empty.
- Tune `ScriptableObjects/MountainRoad.asset` and `TougeMountain.asset`, then run **Tools > Drift > Check Roads**.

**Goal:** press a button and get a new downhill mountain pass that's fun to drift, with a start and a finish.

**Road targets**

| | Target | Why |
|---|---|---|
| Width | 16 m | Pranav's choice, 2026-12-20 |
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

_Last updated: 2026-12-20_

- Current phase: **track generation**, steps 1 to 3 have a first version (section 10)
- Done: random island (first version), car feel, camera, beat lights, test track, drift circle clamp, autumn ground, fog, turning circles and forest
- In progress: —
- Blockers: —
- To check: frame rate in `Mountain_Pass` (46 to 57 fps while driving through the forest, with Unity in the background; target 60. About 18 of 20 ms remain without trees, so check a build), and a full drive of a long road.
- Next up: section 10, step 5 (start, finish, timer, quick restart).
