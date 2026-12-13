# Starbase 01 — WebGPU Exterior Survey

A first executable 3D proof for the orbital-station world archetype. This is a standalone Visualize-owned presentation sample; raWWar remains the owner of Starbase 01's world identity, mission, narrative, and experience progression.

## Run

From the repository root:

```sh
python -m http.server 8080
```

Open `http://localhost:8080/samples/Starbase01/WebGpuRunner/` in a current browser with WebGPU enabled. The sample requires localhost or HTTPS; it does not download models, textures, or libraries.

## What is rendered

- A deterministic 180-point starfield, generated from a fixed seed as crossed 3D quads; it is a visual backdrop, not physical celestial bodies. The field remains fixed in world orientation during idle subject turntable rotation and moves across the viewport only when the inspection camera changes orientation.
- A planetary backdrop with deterministic latitude/coast color bands; this is authored visual geometry, not a Physics body.
- A rotating habitat torus, structural spokes, and central service spine.
- Four lower-hub docking arms, approach collars, berths, and navigation beacons.
- A spatially connected primary hangar bay with an open +Z threshold, floor markings, service rails, structural ribs, catwalks, and overhead luminaires.
- Shuttle 07 placeholder geometry with stable hull, wing, engine, airlock, pilot-seat, and console component identities.
- Port and starboard solar wings with individual panel ribs.
- Communications mast and dish.
- Circumferential running lights.
- A deterministic triangle-list mesh rendered through WebGPU with depth testing, a perspective camera, and a lit material response.
- A 14-second orbit-to-hangar camera previsualization with deterministic keyframes, smooth interpolation, replay, manual-interaction cancellation, and a reduced-motion instant-arrival path.
- A host-controlled observer-frame API: `window.starbase01.setObserver({ position, target, up, verticalFovRadians, near, far, viewportWidth, viewportHeight })`. The host supplies pose, projection, and drawing-buffer viewport in `starbase-01.world`; Visualize computes the view-projection matrix and executes the scene. `window.starbase01.enterHangar()` selects the deterministic interior observer preset, and `returnToSurvey()` restores the standalone orbit survey.
- A bounded first-person observer walkabout inside Hangar Bay 01: WASD or arrow keys move, and click-drag looks around. Movement is horizontal, diagonal speed is normalized, frame-delta spikes are capped, and the observer remains within the authored hangar envelope. This is camera navigation only—not Physics locomotion or collision.

Choose **Play arrival** to watch the camera move from a planet-dominant establishing view toward the hangar-facing station view. Drag to orbit or scroll to interrupt the sequence and take manual control. Automatic turntable rotation affects only the station subject, never the inspection camera or celestial background; pause it or reset the subject and view independently. Choose **Enter hangar** to switch to the bounded first-person observer; use WASD/arrow keys to move and drag to look. **Exit hangar** returns to the exterior survey. The geometry generator returns stable component IDs and vertex ranges alongside the mesh. Its coordinate identity is `starbase-01.world`, right-handed, metres, +Y up, +Z forward.

## Tests

```sh
node --test samples/Starbase01/WebGpuRunner/starbase-geometry.test.mjs samples/Starbase01/WebGpuRunner/starbase-arrival-camera.test.mjs samples/Starbase01/WebGpuRunner/starbase-observer.test.mjs
```

The tests verify coordinate identity, finite triangle-list data, stable unique component identities, contiguous component ranges, station/hangar/shuttle assembly membership, the authored starfield and planetary backdrop, deterministic rebuilds, camera-path endpoints/bounds/continuity, host observer pose/projection/viewport validation, walkabout direction conventions, movement bounds, diagonal-speed normalization, suspended-frame delta capping, and look rotation.

## Honest boundary

This is an exterior survey plus an inhabitable-interior geometry and bounded camera-walkabout slice, not a completed station simulation or the full raWWar cinematic. The walkabout does not implement Physics locomotion, collision/contact, docking traffic, shuttle operations, persistence, Physics authority, Renderer observer/bucket selection, a live Renderer-to-WebGPU frame path, VR interaction, a player spawn, blink/observer handoff, or production asset/material quality. It does not claim measured GPU performance. The station remains authored render geometry; physical behavior must be owned by Physics and proven through its real contracts.

Next: consume the stable station/hangar/shuttle identities through a real Renderer-selected frame and validated raWWar host observer handoff; then add collision/contact and airlock/cabin transitions through their owning domain contracts. Replace this procedural blockout progressively rather than claiming it is already a finished cinematic asset.
\n\n## Reusable model-preview direction\n\nThe Starbase sample now separates its subject turntable transform from its inspection camera: idle rotation applies to station geometry only, while the starfield and planetary backdrop retain world orientation. This is the first bounded step toward a reusable **Live Model Preview Builder (LMPB)**. The broader contract—catalogue selection outside Visualize core, stable subject bounds/pivot, shared orbit/zoom/pan/fit/reset behavior, and a second non-starbase subject—is tracked in [Visualize issue #59](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/59). The current sample is not yet a general-purpose model catalogue or LMPB implementation.\n
## Subject turntable and inspection camera

The sample keeps three responsibilities separate:

- **Celestial environment:** the deterministic starfield and planetary backdrop remain outside the subject transform.
- **Subject turntable:** the optional idle rotation is applied in the vertex shader only to vertices at or after the first station component. Background stars and planet vertices are excluded. The current Starbase fixture uses the world origin as its subject pivot.
- **Inspection observer:** drag/orbit changes camera yaw and pitch; zoom changes camera distance. These inputs do not mutate the subject transform. Reset restores the survey camera and subject angle independently.

The regression suite syntax-checks the extracted inline module and asserts that the shader uses the vertex index, subject-rotation uniform, and subject-start boundary. The geometry, arrival-camera, observer, walkabout, and inline-module tests are run by the Visualize build and Pages workflows.

**Abstraction boundary:** this proves subject-only rotation for the Starbase fixture; it is not yet the reusable Live Model Preview Builder (LMPB). A generic preview-session contract, declared bounds/pivots for multiple subjects, and a second distinct subject plus catalogue composition remain future work tracked in [issue #59](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/59). The current sample is still a procedural WebGPU presentation, not a live raWWar world snapshot, Renderer-selected frame, or Physics-driven object.
