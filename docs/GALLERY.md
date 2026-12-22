# Visualize Gallery

**Make the living world visible. Keep the world independent of its display.**

This is the short visual index. Each entry tells you what to look at and links to a focused document for the implementation, recipe, and evidence. The [SVG living-documentation guide](SVG_LIVING_DOCUMENTATION.md) collects the current proofs and explains the boundaries between SVG output, CPU-side projection, and GPU execution. The [per-file UML source index](UML/README.md) tracks audited C# types and explicitly lists coverage still pending.

## Start here — One observer, two worlds

A single change of observer position has two complementary views: Renderer exposes the decision as structured, inspectable frame data; Visualize and GUI.SVG manifest that decision as a picture. Follow the input through the computation and into the output rather than treating the SVG as decoration.

- **Start with the decision:** [Renderer’s observer-driven policy-to-frame proof](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/gallery/observer-driven-frame.md) shows how observer position changes representation choices in a real CPU-side `RenderFrame`.
- **See the downstream result:** this repository’s [observer-driven presentation proof](gallery/observer-driven-presentation.md) adapts two Renderer frames and generates two SVGs plus a machine-readable report.
- **Inspect the source:** [proof program](../integrations/GuiSvg/ObserverFrameProof/Program.cs) · [proof project](../integrations/GuiSvg/ObserverFrameProof/ObserverFrameProof.csproj).
- **Run it** from the Visualize repository root, with the sibling Renderer and GUI source repositories available:

```sh
dotnet run --project integrations/GuiSvg/ObserverFrameProof/ObserverFrameProof.csproj --configuration Release -- ./artifacts/observer-frame
```

The executable assertions require observer movement to change representation decisions, preserve one command per stable subject, and preserve command count, entity identity, and representation through the adapter. The resulting SVGs are the manifestation; the report records the comparison.

**Evidence boundary:** this is a deterministic CPU/SVG integration proof. Its marker geometry and index counts are fixture values. It does not submit GPU commands, measure GPU-produced pixels, establish production scheduling/cache behavior, or benchmark timing and allocations. Renderer remains independent of Visualize and GUI.SVG; the downstream adapter is optional.

## 01 — Geometry and connectivity

![Connected points and line meshes](../samples/PrimitiveGallery/generated/07-gui-svg-connected-points.svg)

**See:** how point/line geometry, materials, draw commands, and a Visualizer frame become a GUI.SVG scene.

**Recipe and evidence:** [Connected geometry → SVG](gallery/connected-geometry-svg.md) · [Primitive Gallery guide](../samples/PrimitiveGallery/README.md) · [C# proof source](../integrations/GuiSvg/Proof/Program.cs)

## 02 — Primitive scale

![One point](../samples/PrimitiveGallery/generated/01-one-point.svg)

![100-point cloud](../samples/PrimitiveGallery/generated/02-point-cloud-100.svg)

**See:** the same kind of primitive contract at small and larger counts. These are correctness illustrations, not throughput benchmarks.

**Recipe and evidence:** [Primitive-scale recipe](gallery/primitive-scale.md) · [Primitive Gallery guide](../samples/PrimitiveGallery/README.md) · [Visual primitives](PRIMITIVES.md)

## 03 — Normals and light

![Hemisphere normals preview](assets/hemisphere-normals-preview.svg)

**See:** indexed surface geometry, normal direction, and a CPU-side lighting study. This is not a production GPU shader.

**Recipe and evidence:** [Normals and light recipe](gallery/normals-and-light.md) · [Lighting and shadows](LIGHTING_AND_SHADOWS.md)

## 04 — Perspective mesh

The CI proof turns an indexed octahedron into a perspective-projected SVG using CPU transforms and painter ordering.

**See:** [Perspective mesh recipe and evidence limits](gallery/perspective-mesh.md). Download `visualize-svg-primitive-proof` from the [proof workflow](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/39369513107).

## 05 — City massing: the cross-repository proof

The city fixture sends a real Renderer `RenderFrame` through `RendererFrameAdapter`, into Visualize, and then through the optional GUI.SVG path. Three material skins make the same command stream easier to inspect.

**See:** [City massing recipe, adapter assertions, and limits](gallery/city-massing.md). Download `visualize-city-massing-proof` from the [proof workflow](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/39369513107).

## MyCity block — a focused city-scene slice

The [MyCity block fixture](../samples/MyCityBlockProof/README.md) creates two districts, eight parcels, and four buildings from stable semantic IDs. Two complete scene revisions use the same geometry/material resource catalog: near representations include roof detail; distant representations reduce the building draw count while preserving entity identity.

**Run it** from the repository root:

```sh
dotnet run --project samples/MyCityBlockProof/MyCityBlockProof.csproj --configuration Release -- ./artifacts/mycity-block
```

CI uploads `visualize-mycity-block-proof`. This is a deterministic CPU/static-SVG presentation proof, not authoritative MyCity data, an interactive city, or GPU execution.

## 06 — Observer-driven frame: the world responds to movement

Two generated frames run the actual Renderer distance policy at observer X=0 and X=50, preserve entity identity and representation through `RendererFrameAdapter`, and draw the resulting detail choices through Visualize and GUI.SVG. This is an executable CPU/SVG integration proof, not GPU output or a performance benchmark.

**See:** [Observer-driven presentation recipe and evidence boundary](gallery/observer-driven-presentation.md). CI uploads `visualize-observer-driven-presentation-proof`.

## 07 — Crowd instances

The deterministic crowd fixture makes instance data visible as a generated artifact. It is a contract illustration, not a measured GPU crowd renderer.

**See:** [Crowd-instance recipe and evidence boundaries](gallery/crowd-instances.md). Download `visualize-extremus-crowd-proof` from the [proof workflow](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/39369513107).

## 08 — GUI.SVG feature language

Gradients, clipping, patterns, markers, symbols, animation, filters, and lighting definitions demonstrate the expressiveness of the optional SVG manifestation path.

**See:** [GUI.SVG feature-gallery recipe](gallery/gui-svg-features.md); download `gui-svg-feature-gallery` from the [proof workflow](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/39369513107).

## 09 — Tactical map authoring primitives

The [Tactical Map Authoring Proof](../samples/TacticalMapProof/README.md) demonstrates Visualize-owned semantic SVG primitives for authored maps and structured illustrations: rectangles, circles, and accessible text alongside the existing polygon primitive. Stable location, door, token, and objective identities are emitted as inspectable `data-entity-id` metadata.

**See:** [sample source and authoring boundaries](../samples/TacticalMapProof/README.md). CI uploads `visualize-tactical-map-authoring-proof`.

**Evidence boundary:** this is deterministic CPU-side SVG generation from a typed C# source model. It is not an interactive editor, authoritative game state, or GPU rendering.

## 10 — Physics shallow water: two real solver snapshots

The shallow-water slice now captures an initial Physics state, applies a cell-aligned `RainfallRateField2D` through the Physics API, advances the solver once, and captures the next state. Both immutable snapshots become independent Renderer frames and GUI.SVG outputs. The machine-readable report keeps step/time, water volume, depth/free-surface fields, cell identities, and source/observer/spatial provenance together.

**See:** [Physics shallow-water proof and evidence boundary](../integrations/RendererAdapter/Proof/ShallowWaterSnapshotProof/README.md) · [proof source](../integrations/RendererAdapter/Proof/ShallowWaterSnapshotProof/Program.cs) · [tracking issue #38](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/38) · [observer presentation workflow](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/workflows/observer-presentation-proof.yml).

**Evidence boundary:** the two snapshots are produced by the real Physics solver and rendered through Renderer → Visualize → GUI.SVG, but the presentation backend is CPU/SVG. This is not a browser-hosted simulation, GPU submission, or physical-world water model.

## What “alive” means here

SVG animation can make a picture feel alive, but animation alone is not a live simulation. A genuinely living Visualize proof must show a real input changing the frame or submitted work, with reproducible measurements and explicit backend status. See [Performance and benchmark rules](PERFORMANCE.md) and the [SVG living-documentation guide](SVG_LIVING_DOCUMENTATION.md).

---

[Architecture](ARCHITECTURE.md) · [GPU backend strategy](GPU_BACKEND_STRATEGY.md) · [Implementation roadmap](IMPLEMENTATION_ROADMAP.md)
