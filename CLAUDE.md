# CLAUDE.md — Project Drift

> Context file for Claude Code. Read this fully before touching code. Update the **Status** section at the end of every working session.

## 1. What this game is

**Project Drift** is a drift/rally racer from Nullborne Games, built in Unity 6 with URP. The new direction combines **Cities: Skylines-style building with rally racing**:

1. The player starts on a **randomly generated terrain plot** (hills, rivers, forest, flat areas).
2. They **build their own rally stage** by drawing roads of different surface types across the terrain, like zoning roads in Cities: Skylines.
3. They hit **Test Drive** and race their car on the track they built, then go back to editing. The loop is **build → drive → tweak**.

**Visual identity (keep it):** "a concept sketch driving through its own engineering drawing." The pencil-sketch car sits in a blueprint-schematic world. The editor should feel like **drafting on blueprint paper**: grid overlays, dimension lines, and annotation-style UI. Edit mode and drive mode can share one look because the whole world is a drawing.

## 2. What already exists (don't rewrite without asking)

| System | State | Notes |
|---|---|---|
| Car controller | ✅ Built, **needs tuning** | Custom Rigidbody physics, **no WheelColliders**. Handles drift. |
| Combo scoring | ❌ To build | Old wall-distance scoring removed 2026-12-18; a new system replaces it |
| Modular gymkhana track pieces | ⚠️ Not in this repo | Prefabs are in the old `Project_Drift` project (`Assets/Prefabs/Track Parts`) |
| Pencil-sketch render pipeline | ⚠️ Not in this repo | `ScriptableRendererFeature` on the Unity 6 **Render Graph API** (`RecordRenderGraph`, `ContextContainer`, `AddRasterRenderPass`) |
| Toon/Moebius shaders | ⚠️ Not in this repo | Inverted-hull outlines, crosshatch, Roberts Cross edges |
| Terrain generation | ❌ To build | |
| Road/track editor | ❌ To build | **Main focus** |
| Surface-aware physics | ❌ To build | Connects roads to the car controller |
| Save/load tracks | ❌ To build | |

Existing scripts are in `Assets/Scripts` (no namespace, from the old project):

- `Car_Script_2.cs`: car physics, drift, suspension. Tunables are serialized fields on the `AE86` object in `Assets/Scenes/Test.unity`.
- `Vehicle_SFX_2.cs`: engine and skid audio.
- `Camera_Follow.cs`: camera rig. Needs the `camFollow` tag; the car needs the `Player` tag.
- `Controller_Mapping_NIS.cs`: gamepad input (New Input System). Must be in every scene with the car.

Keyboard driving still uses the old `Input` class, so **Active Input Handling must stay on Both**.

> TODO (Pranav): where does the pencil-sketch renderer feature live? No script for it was found in the old `Project_Drift` project.

## 3. Tech stack and conventions

- **Unity 6.7 (6000.7.0f1) + URP.** Use only Render Graph APIs; never `Execute()`/`CommandBuffer` paths from before Render Graph.
- **Splines:** use the official `com.unity.splines` package for road paths.
- **Input:** New Input System.
- **Math-heavy generation:** use `Unity.Mathematics` plus Burst/Jobs where it pays off (terrain noise, mesh generation). Get it correct first, then optimize.
- **Data:** track and plot data are plain serializable C# classes saved as JSON. No scene-baked editor state.
- **Namespaces:** `Nullborne.Drift.<Area>` (for example `.Car`, `.Terrain`, `.Editor`, `.Roads`, `.Race`).
- **Folders:** `Assets/_Project/{Scripts,Prefabs,Materials,Shaders,ScriptableObjects,Scenes}`.
- **ScriptableObjects for tunables:** car tuning profiles, road type definitions, terrain generation presets. Designers should never edit code to change a number.
- **Prefer composition:** small MonoBehaviours, with logic in plain C# classes where testable.
- Explain a change before making large refactors to existing systems.

## 4. Architecture overview

```
GameModeManager  (Edit <-> Drive state machine)
 ├── PlotGenerator          → builds terrain from seed + preset
 ├── TrackEditor            → tools: draw road, edit node, delete, place props
 │    ├── RoadNetwork       → graph of nodes + spline segments (pure data)
 │    ├── RoadMeshBuilder   → spline → mesh, per road type
 │    └── TerrainDeformer   → flatten/carve terrain under roads
 ├── TrackValidator         → is the track raceable? start/finish, checkpoints
 ├── RaceSession            → spawns car, timing, checkpoints, combo scoring
 └── TrackSerializer        → JSON save/load (seed + road network)
```

Key rule: **`RoadNetwork` is the single source of truth.** Meshes, colliders, terrain deformation and checkpoints are all *derived* from it and can be rebuilt at any time. This keeps undo/redo and save/load simple.

## 5. Terrain plot generation (Phase 1)

**Goal:** a seeded random plot of roughly 1–2 km², generated in under 2 seconds.

- Use the Unity `Terrain` + `TerrainData` heightmap (simplest path; deformation works well with it).
- Height = layered **fBm Perlin/Simplex noise**, plus **domain warping** for natural ridges.
- `TerrainPreset` ScriptableObject: octaves, frequency, amplitude, warp strength, water level, tree density.
- Biome presets: *Forest Hills*, *Desert Canyon*, *Snow Pass*, *Coastal*.
- Features:
  - [ ] Seed input + "Reroll" button (like picking a map tile in C:S)
  - [ ] Water plane at water level; rivers optional later
  - [ ] Scatter trees/rocks with Poisson-disc sampling; keep them clear of roads
  - [ ] Plot boundary (fence or cliff) so the car can't leave
- **Style:** terrain renders as blueprint contour lines plus a grid. Add a contour-line pass to the sketch shader using height bands from world-space Y.

## 6. Road / track editor (Phase 2, the core)

### 6.1 Feel target: Cities: Skylines road tool
- Click to place the start node, move the mouse to preview the curve live, click to place the next node. The road keeps chaining until right-click or Esc.
- **Tool modes:** Straight, Curved (with a control point), Freeform (auto-smoothed), Upgrade (change the surface type of an existing segment), Delete, Move Node.
- **Snapping:** grid snap, angle snap (15°), and snap to existing nodes/segments to create junctions.
- **Live preview mesh** in a ghost/blueprint material. Turn it red when invalid (too steep, too tight, crosses itself without a bridge).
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
- **Validation (`TrackValidator`):** a path from start to finish exists, no segment exceeds max gradient, min turn radius is respected, and the track length is inside min/max. Show issues as blueprint-style annotations on the map.
- **Budget mode (optional, very C:S):** each road type costs money per metre. Challenge mode = build the best stage under a budget.

### 6.7 Editor camera and UI
- RTS camera: WASD pan, right-drag rotate, scroll zoom, edge pan optional. Clamp to the plot bounds.
- Bottom toolbar of road types drawn as pencil icons; a side panel for segment properties.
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

## 10. Phased roadmap

| Phase | Deliverable | Done when |
|---|---|---|
| 0 | Car tuning profile + debug overlay | All values in an SO; overlay shows slip/forces |
| 1 | Seeded terrain plot | Reroll gives varied, drivable terrain in under 2 s |
| 2a | Road drawing (straight + curve), one road type | Can draw a connected road and drive on it |
| 2b | Terrain deformation + road types + snapping | Roads flatten terrain; 4+ surface types |
| 2c | Edit ↔ Drive loop, start/finish, checkpoints, timer | Full build → race → tweak loop works |
| 3 | Per-wheel surface physics + VFX/audio | Surfaces feel distinct |
| 4 | Save/load + share codes | Tracks persist and can be shared |
| 5 | Polish: undo/redo, validation UI, budget mode, bridges, ramps | Feels like a real editor |
| 6 | Trailer + playtest build on itch.io | 60–90 s trailer captured |

**Vertical slice target:** finish Phases 0 → 2c first. One biome, three road types, a working loop. That slice is enough for the trailer and pitches.

## 11. Open questions (decide before building)

- [ ] Circuit only, point-to-point only, or both?
- [ ] Junctions/branching roads allowed, or a single path only (much simpler)?
- [ ] Is budget a core mechanic or an optional challenge mode?
- [ ] Plot size: one fixed size, or unlockable larger plots?
- [ ] Is there an AI opponent or just time attack + ghosts? (Time attack is recommended for scope.)
- [ ] Platform: PC only? (It affects editor controls.)

## 12. Rules for Claude when working on this repo

- Read the relevant existing script before proposing changes to it.
- Never replace the car physics with WheelColliders.
- Never use URP APIs from before Render Graph.
- Keep `RoadNetwork` as pure data with no `MonoBehaviour` dependencies, so it stays testable.
- New tunable values go in ScriptableObjects, not hard-coded constants.
- Write editor tooling as runtime code, because the track editor is an in-game feature, not a Unity Editor window.
- After a work session, update the **Status** section below.

## 13. Status

_Last updated: 2026-12-18_

- Current phase: **0 (tuning setup) / 1 (terrain)**
- Done: Git set up; old track editor, scoring, `GameManager` and LeanTween removed; car test scene kept (`Assets/Scenes/Test.unity`)
- In progress: —
- Blockers: —
- Next up: Choose generator-first or editor-first, then create `CarTuningProfile` and start `PlotGenerator`.
