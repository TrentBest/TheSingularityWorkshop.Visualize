# Starbase 01 — WebGPU Exterior Survey

A first executable 3D proof for the orbital-station world archetype. This is a standalone Visualize-owned presentation sample; raWWar remains the owner of Starbase 01's world identity, mission, narrative, and experience progression.

## Run

From the repository root:

```sh
python -m http.server 8080
```

Open `http://localhost:8080/samples/Starbase01/WebGpuRunner/` in a current browser with WebGPU enabled. The sample requires localhost or HTTPS; it does not download models, textures, or libraries.

## What is rendered

- A rotating habitat torus, structural spokes, and central service spine.
- Four lower-hub docking arms, approach collars, berths, and navigation beacons.
- Primary hangar and two industrial modules.
- Port and starboard solar wings with individual panel ribs.
- Communications mast and dish.
- Circumferential running lights.
- A deterministic triangle-list mesh rendered through WebGPU with depth testing, a perspective camera, and a lit material response.

Drag to orbit, scroll to change survey distance, pause automatic rotation, or reset the view. The geometry generator returns stable component IDs and vertex ranges alongside the mesh. Its coordinate identity is `starbase-01.world`, right-handed, metres, +Y up, +Z forward.

## Tests

```sh
node --test samples/Starbase01/WebGpuRunner/starbase-geometry.test.mjs
```

The tests verify coordinate identity, finite triangle-list data, stable unique component identities, contiguous component ranges, expected station systems, and deterministic rebuilds.

## Honest boundary

This is the first exterior geometry/rendering slice, not a completed station simulation. It does not yet include a walkable interior, docking traffic, shuttle operations, persistence, Physics authority, Renderer observer/bucket selection, a live Renderer-to-WebGPU frame path, VR interaction, or production asset/material quality. It does not claim measured GPU performance. The station remains authored render geometry; future physical behavior must be owned by Physics and proven through its real contracts.

Next: connect the stable component identity to live Renderer selection and actual frame/backend execution, then build approach, docking, and the interior as separately testable experience slices. Replace this procedural blockout progressively rather than claiming it is already a finished cinematic asset.
