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

## Scope boundary

This is not yet the rendered fighter visitor scene. It does not synthesize
vessel geometry from ShipBuilder component identities (those records may say
`geometryStatus: not-provided`), produce Renderer frames, acquire a camera,
or submit GPU work. The next vertical slice must bind recorded achieved
transforms to explicitly authored visual blockout geometry, preserve vessel
and Physics source pins, create the scene through the Workshop Renderer
contract, adapt that frame through `RendererFrameAdapter`, and consume it
through Visualize's existing WebGPU runtime/backend and observer host.

Tracking: [Visualize issue #70](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/70)
and [ShipBuilder issue #11](https://github.com/TrentBest/SingularityShipBuilder/issues/11).
