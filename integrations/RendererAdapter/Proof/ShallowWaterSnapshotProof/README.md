# Physics shallow-water snapshot presentation proof

This proof connects the authoritative Physics snapshot to the existing Workshop presentation path:

`BathymetricShallowWaterBasin2D.CaptureSnapshot()`
→ Renderer `RenderFrame`
→ `RendererFrameAdapter.AdaptWithProvenance()`
→ Visualize `Visualizer`
→ GUI.SVG.

Physics remains the owner of the numerical model and snapshot contract. The proof builds a deterministic 3 × 2 basin through the Physics API, checks the captured depth, bed, free-surface, water-volume, schema, row-major, and coordinate-frame values, and emits one stable-identity draw command per cell.

The generated evidence contains:
- `physics-shallow-water.svg`: the six-cell presentation rendered through GUI.SVG.
- `physics-shallow-water-report.json`: authoritative model identity/version, snapshot schema and values, per-cell row-major identity, Renderer-to-Visualize source/observer/spatial provenance, and the backend boundary.

## Boundary

This is a deterministic CPU/SVG presentation proof, not GPU submission, not a live browser simulation, and not a second implementation of the shallow-water equations. It does not advance the solver or infer a world-space origin or vertical datum. The coordinate frame remains `basin-local-cell-centres`; spatial values are in metres.

## CI inputs

The proof workflow checks out current `development` sources for Physics, Renderer, FSM_API, ProtocolAi, MicroBundleDomain, and GUI. It targets .NET 10 and uses project references; it does not consume or publish a NuGet package.
