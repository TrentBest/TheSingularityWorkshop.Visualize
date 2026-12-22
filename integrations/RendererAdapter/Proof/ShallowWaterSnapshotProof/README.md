# Physics shallow-water snapshot presentation proof

This proof connects the authoritative Physics snapshot to the existing Workshop presentation path:

`BathymetricShallowWaterBasin2D.CaptureSnapshot()`
→ Renderer `RenderFrame`
→ `RendererFrameAdapter.AdaptWithProvenance()`
→ Visualize `Visualizer`
→ GUI.SVG.

Physics remains the owner of the numerical model and snapshot contract. The proof builds a deterministic 3 × 2 basin through the Physics API and captures its initial state. It then applies a cell-aligned `RainfallRateField2D` forcing through the Physics API, advances the basin exactly one solver step, and captures the next immutable state. It checks that step/time, water volume, and depth values change as expected, while retaining the same model, grid, and coordinate contracts. Both captures produce stable-identity Renderer draw commands and are adapted and rendered independently through Visualize and GUI.SVG.

The generated evidence contains:
- `physics-shallow-water.svg`: the initial six-cell presentation rendered through GUI.SVG.
- `physics-shallow-water-step-1.svg`: the next real Physics state, rendered through the same path.
- `physics-shallow-water-report.json`: both snapshots' step/time/volume/field values, per-cell reports, Renderer-to-Visualize source/observer/spatial provenance, and the backend boundary.

## Boundary

This is a deterministic CPU/SVG presentation proof of two successive Physics snapshots, not GPU submission, not a live browser simulation, and not a second implementation of the shallow-water equations. Physics owns the rainfall forcing and solver advance; Visualize only presents the captured states. The proof does not infer a world-space origin or vertical datum. The coordinate frame remains `basin-local-cell-centres`; spatial values are in metres.

## CI inputs

The proof workflow checks out current `development` sources for Physics, Renderer, FSM_API, ProtocolAi, MicroBundleDomain, and GUI. It targets .NET 10 and uses project references; it does not consume or publish a NuGet package.
