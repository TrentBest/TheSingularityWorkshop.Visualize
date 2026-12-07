# Starbase 01 — WebGPU Exterior Survey

A first executable 3D proof for the orbital-station world archetype. This is a standalone Visualize-owned presentation sample; raWWar remains the owner of Starbase 01's world identity, mission, narrative, and experience progression.

## Run

From the repository root:

```sh
python -m http.server 8080
```

Open `http://localhost:8080/samples/Starbase01/WebGpuRunner/` in a current browser with WebGPU enabled. The sample requires localhost or HTTPS; it does not download models, textures, or libraries.

## What is rendered

- A deterministic 180-point starfield, generated from a fixed seed as crossed 3D quads; it is a visual backdrop, not physical celestial bodies.
- A planetary backdrop with deterministic latitude/coast color bands; this is authored visual geometry, not a Physics body.
- A rotating habitat torus, structural spokes, and central service spine.
- Four lower-hub docking arms, approach collars, berths, and navigation beacons.
- Primary hangar and two industrial modules.
- Port and starboard solar wings with individual panel ribs.
- Communications mast and dish.
- Circumferential running lights.
- A deterministic triangle-list mesh rendered through WebGPU with depth testing, a perspective camera, and a lit material response.
- A 14-second orbit-to-hangar camera previsualization with deterministic keyframes, smooth interpolation, replay, manual-interaction cancellation, and a reduced-motion instant-arrival path.

Choose **Play arrival** to watch the camera move from a planet-dominant establishing view toward the hangar-facing station view. Drag to orbit or scroll to interrupt the sequence and take manual control; pause automatic station rotation or reset the view. The geometry generator returns stable component IDs and vertex ranges alongside the mesh. Its coordinate identity is `starbase-01.world`, right-handed, metres, +Y up, +Z forward.

## Tests

```sh
node --test samples/Starbase01/WebGpuRunner/starbase-geometry.test.mjs samples/Starbase01/WebGpuRunner/starbase-arrival-camera.test.mjs
```

The tests verify coordinate identity, finite triangle-list data, stable unique component identities, contiguous component ranges, the authored starfield and planetary backdrop, expected station systems, deterministic rebuilds, and camera-path endpoints, bounds, monotonic approach, and continuity.

## Honest boundary

This is an exterior geometry/rendering slice and camera-path previsualization, not a completed station simulation or the full raWWar cinematic. It does not yet include a walkable interior, docking traffic, shuttle operations, persistence, Physics authority, Renderer observer/bucket selection, a live Renderer-to-WebGPU frame path, VR interaction, a player spawn, blink/observer handoff, or production asset/material quality. It does not claim measured GPU performance. The station remains authored render geometry; future physical behavior must be owned by Physics and proven through its real contracts.

Next: connect stable component identity to live Renderer selection and actual frame/backend execution; then replace the camera previsualization with the validated raWWar observer handoff and build approach, docking, and the interior as separately testable experience slices. Replace this procedural blockout progressively rather than claiming it is already a finished cinematic asset.
