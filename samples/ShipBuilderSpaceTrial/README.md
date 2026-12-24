# ShipBuilder Space-Trial Consumer

This sample is the Visualize-side CPU contract boundary for ShipBuilder's versioned
`singularity.shipbuilder.space-trial-replay.v1` export.

## Contract and playback

- `shipbuilder-space-trial.mjs` parses JSON or an already parsed document.
- It fails closed on an unknown schema, invalid or stale vessel revision pins,
  non-finite body-origin state/evidence, non-normalized orientation, inconsistent
  fixed-step timestamps, non-contiguous step indices, or an achieved state that
  does not match the last recorded frame.
- The returned replay is detached and immutable.
- `createSpaceTrialPlayback` exposes deterministic play, pause, seek, and
  single-recorded-step advance. It has no wall-clock timer, interpolation, or
  physics integrator: every displayed state comes from ShipBuilder's recorded
  Physics-backed run.

## Run the contract tests

From the Visualize repository root:

```sh
node --test samples/ShipBuilderSpaceTrial/shipbuilder-space-trial.test.mjs
```

The same test is included in the existing Visualize build workflow. `generated-replay-excerpt.json` is the first recorded step retained from the actual 250-step ShipBuilder CI artifact (run [51493628352](https://github.com/TrentBest/SingularityShipBuilder/actions/runs/51493628352), artifact `vessel-space-trial-replay`, SHA-256 `4f9eb83bed509d88833e3cc4371e280579964e95cb5f7afcdcd099999ff21cf4`). The excerpt keeps the original source pins, vessel identity, propulsion selection, environment, initial state, and an unchanged achieved step; it is not a hand-authored motion fixture.

## Fighter visitor page

Open the **Fighter Space Trial** instrument from the Visualize Pages landing
console, or open `index.html` directly. The page has a **Load bundled proof
replay** action so the generated fixture can be viewed immediately; it also
accepts a full ShipBuilder replay JSON upload. The bundled excerpt is one
recorded step (for a fast smoke proof), while the linked
[ShipBuilder CI artifact](https://github.com/TrentBest/SingularityShipBuilder/actions/runs/51493628352)
contains the complete 250-step run.

The visitor uses the existing `createVisualizerBrowserRuntime` and Visualize
WebGPU backend. It displays an authored fighter blockout, orbital-station ring,
and distant planet; the exterior chase and cockpit cameras follow the recorded
body-origin pose. The HUD reads elapsed time, speed, acceleration, and net
force from the replay. Space toggles playback, Left/Right step through recorded
frames, C selects chase, and V selects cockpit when the viewport has focus.
No browser-side flight solver is involved.

The browser bridge builds a versioned Visualize v1 submission envelope from
the validated replay and explicitly authored preview geometry. It carries the
vessel/profile/propulsion/Physics pins, run and step identity, world-frame
identity, and monotonic frame/observer revisions. It does **not yet** create
the frame through the C# `RendererFrameAdapter`; that source-side Renderer
frame production and provenance bridge remain the next integration step.
Component identity records are not treated as mesh geometry.

## Scope boundary

This is a working browser-side WebGPU visitor and replay consumer, not yet the
complete Renderer-owned world path. It does not synthesize CAD geometry from
ShipBuilder component identities (those records may say
`geometryStatus: not-provided`), and it does not claim a full shipyard,
production cockpit controls, or an authoritative physical simulation inside
Visualize. Renderer frame creation, adapter provenance, observer-host lifecycle
and richer scene assets remain the next vertical slices.

Tracking: [Visualize issue #70](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/70)
and [ShipBuilder issue #11](https://github.com/TrentBest/SingularityShipBuilder/issues/11).
