![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg)

# ✳️ 00 The Singularity Workshop — Visualize

> **Interactive Pages experience:** [Visualize Laboratory Console](docs/experience/VISUALIZE_LAB_CONSOLE.md) — five selectable experiments, execution profiles, and evidence boundaries.

[![Build Status](https://img.shields.io/github/actions/workflow/status/TrentBest/TheSingularityWorkshop.Visualize/build.yml?branch=development&style=flat-square&logo=github)](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/workflows/build.yml)
[![Coverage](https://img.shields.io/codecov/c/github/TrentBest/TheSingularityWorkshop.Visualize/development?style=flat-square&logo=codecov)](https://codecov.io/gh/TrentBest/TheSingularityWorkshop.Visualize/branch/development)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=flat-square)](LICENSE)

![](docs/assets/dividers/star-gold.svg)

[![Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/workflows/sith-policy.yml/badge.svg?branch=master)](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/workflows/sith-policy.yml)
> **Make the living world visible. Keep the world independent of its display.**

## Hyper-Detailed Visualization Pipeline

## Bucketed image assembly

Visualize is being developed as an incremental image-assembly pipeline, not a conventional full-scene renderer that recomputes every object each display frame. Renderer assigns work to Event Horizons and named buckets; Visualize materializes those buckets and composes newly produced output with still-valid cached results. The display image stays current while distant ingredients can remain cached until a real invalidation or freshness condition requires work. The CPU reference now includes a deterministic retained-image compositor that orders reprojected layers, blends RGBA8 in linear light, unions coverage, and preserves source provenance; it is a correctness/reference seam, not GPU composition or a depth-tested production scene. See the [Bucketed Image Assembly architecture](docs/BUCKETED_IMAGE_ASSEMBLY.md), [Bucket Cache Publication](docs/BUCKET_CACHE_PUBLICATION.md), and the source-backed [retained-image compositor contract](docs/UML/VisualizerRetainedImageCompositor.cs.md).

**Our ambition is not merely high-definition rendering. It is hyper-detailed visualization: spend computation where the observer can perceive the detail, and let the nearby world resolve into extraordinary visual richness.**

Renderer assigns work to observer-relative Event Horizons and named processing buckets, and exposes the bucket's due/valid/invalidated state. It does not prescribe the visual treatment. Visualize decides how bucket contents become geometry, materials, lighting, particles, volumes, retained resources, and the final image. The pipeline preserves economical distant bucket outputs while concentrating extraordinary visual computation near the observer.

This is not simply mesh LOD or a higher texture setting. It is a **perceptually allocated, interaction-responsive visual pipeline**. A footprint can disturb loose soil and produce a localized dust puff; a broom can lift a dense cloud of particles that becomes visible as light crosses it; smoke can expand through a volume, catch illumination, obscure what lies behind it, and disperse; and a face viewed at arm's length should have room to resolve into extremely fine surface detail—including pores—when the source assets, representation, and hardware budget support it. At distance, those same phenomena retain their important shape, motion, lighting, and scene meaning without paying for every microscopic element.

The goal is not to simulate every microscopic physical process everywhere. Domain systems provide authoritative events and physical fields where required; Renderer classifies work into Event Horizons and named buckets; Visualize manifests those contents and assembles the image using bounded, reusable workloads. A cheaper distant approximation must never change gameplay or physical truth. Fine detail is a presentation capability, not permission for Visualize to take ownership of Physics.

**Status:** this is the target description and engineering direction, not a claim that the complete pipeline is implemented. Current proofs establish bounded CPU/SVG and software-Vulkan capabilities; localized volumetric effects, contact-driven environmental particles, face-scale microdetail, and their integrated near/far transitions still require implementation and evidence. See [Visual effects and GPU domain](docs/VISUAL_EFFECTS_AND_GPU_DOMAIN.md), [Architecture](docs/ARCHITECTURE.md), and [GPU backend strategy](docs/GPU_BACKEND_STRATEGY.md).

**[Bucketed Image Assembly](docs/BUCKETED_IMAGE_ASSEMBLY.md)** — the incremental image-assembly architecture · **[Gallery](docs/GALLERY.md)** — short visual index · [Vulkan proof](samples/VulkanTransferProof/README.md) — Laboratories-backed semantic scene-to-pixel evidence · [MicroBundle delivery](docs/MICROBUNDLE.md) — capability identity and FSM_COS composition boundary · [SVG authoring model](docs/SVG_AUTHORING_MODEL.md) — typed authored vector scenes · [FSM_API boundary](docs/FSM_API_BOUNDARY.md) — direct vs. integration dependency · [Visualize-owned SVG backend](docs/STATIC_SVG_BACKEND.md) · [Detailed SVG proof guide](docs/SVG_LIVING_DOCUMENTATION.md) · [GUI panel handoff](docs/GUI_PANEL_HANDOFF.md) — panel routing boundary and staged multi-panel plan

## Laboratories-backed scientific scene-to-pixel proof

The [shared Scientific Scene Specimen](https://github.com/TrentBest/TheSingularityWorkshop.SingularityLaboratories/tree/development/samples/ScientificSceneSpecimen) connects a Laboratories-owned, versioned educational experiment fixture to Visualize's existing Vulkan indexed-instancing proof. The Visualize harness reads the shared specimen.json; it does not copy the scientific values into a second fixture or reimplement the Physics equations.

The proof validates the specimen's schema and educational-model classification, checks its expected observation, and consumes Laboratories' graphics-free exact-byte source projection (facility/experiment/model/instrument/channel identities plus SHA-256 source revision). It builds two source-provenanced Renderer `RenderFrame` snapshots using the real `ObserverDistance.Select` event-horizon policy at observer X=0 and X=50, verifies the `Interactive/Near/Distant` → `Distant/Distant/Near` representation change, and preserves Renderer entity/part IDs and source provenance through the Visualize-owned `RendererFrameAdapter`. The selected frame resolves through `VisualizerFrameResolver` and `VisualizerWorkloadEncoder` before the existing offscreen Vulkan indexed renderer. Interactive/Near/Distant use separate geometry resource IDs and 9/6/3-index fixture budgets; the total selected work changes from 18 to 12 indices after observer movement. Geometry/material/instance resource IDs remain presentation identities, separate from scientific semantic IDs.

[Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226) passed all four jobs. Its Vulkan job 146328220089 verified the three semantic entities through the public scene/frame/resource path, indexed-instanced pixels, same-queue compute-to-render, and order-independent depth occlusion on Mesa lavapipe.

**Evidence boundary:** this is a deterministic educational-model identity-to-pixel integration proof using illustrative scene geometry and fixed presentation colors. The fixture's expected 24 W demand and 120 J thermal transfer are regression expectations supplied by Laboratories; Visualize does not calculate or validate the physical model. This is not physical telemetry, calibrated instrumentation, a validated engineering prediction, physical-GPU performance, a live host camera/scene integration, or AnyApp/WPF host presentation. It is a deterministic Renderer-selected contract proof on software Vulkan using fixture observer/subject positions and repeated-triangle workload budgets, not production LOD geometry. See the [Vulkan proof guide](samples/VulkanTransferProof/README.md) and [native Vulkan status](docs/GPU_NATIVE_VULKAN_DEVICE_PROOF.md).
The current development harness writes a source-pinned SHA-256 manifest and raw RGBA pixel readbacks. Exact-head development run [47763296527](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47763296527), Vulkan job `146442598506`, passed the specimen execution, manifest validation, and artifact-upload steps; GitHub lists `laboratory-scene-pixel-proof` (artifact ID `16035323306`, 3,501 bytes). This earlier checkpoint confirms upload and artifact listing, not a fresh download/content inspection. The evidence remains Mesa lavapipe software-Vulkan correctness only. The Renderer-selected Laboratories extension is now verified on development head `a6ba5b0229c7fd66f3a945eb37a39cfa378b6dc6`: exact-head [Build and test #49441796030](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796030), [observer proof #49441796247](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796247), [Capsule Clinic #49441796061](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796061), and [Sith Policy #49441796035](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49441796035) passed. The `laboratory-scene-pixel-proof` artifact (ID `16833666560`) was downloaded and inspected: its manifest, three 64×64 RGBA readbacks, and three PNGs are present; file hashes match the manifest. The manifest records `SOFTWARE_VULKAN_ONLY`, source commit, exact specimen SHA-256, observer selection (18 → 12 indices), semantic/entity/part/resource mappings, and workload digest. This remains deterministic fixture evidence—not production LOD geometry, physical-GPU performance, a validated scientific measurement, or live host-scene integration.

## Deterministic environment-scene proof

The [environment-scene fixture](samples/EnvironmentSceneProof/README.md) builds a floor, platform, box, ball, and articulated placeholder through the public scene snapshot contract. CI renders two revisions, verifies repeatable output and stable semantic identities after the ball moves, and uploads the CPU/static-SVG artifacts. The articulated figure is illustrative geometry—not a Gestures controller or physics simulation.

## Deterministic MyCity block proof

The [MyCity block fixture](samples/MyCityBlockProof/README.md) adds a focused two-district, eight-parcel, four-building scene. It creates two complete revisions through `VisualizerSceneSnapshot` and Visualize's direct `SvgVisualizerBackend`, preserving stable semantic IDs while reducing building detail for the distant representation. CI checks deterministic repeat output, identity continuity, representation change, and the explicit CPU/static-SVG boundary. This is a presentation fixture, not MyCity's authoritative domain model or a GPU renderer.

## Living visual showcase

Visualize owns a direct SVG artifact backend for `VisualizerFrame` plus its geometry/material resources. This is the default path for general scene-to-SVG output and does not depend on GUI.Core or GUI.SVG. The [static SVG backend contract](docs/STATIC_SVG_BACKEND.md) documents the supported indexed-triangle path, validation behavior, and explicit CPU/not-presented limitations.

The connected-geometry image below is retained as a separate **optional interoperability proof** for cases where a Visualizer frame is intentionally converted into a semantic GUI tree before GUI.SVG manifestation. It demonstrates GUI-node semantics and SVG-only motion, but it is not the ownership path for general visual-scene serialization.

[![Optional animated connected geometry interoperability proof through Visualizer → GUI.SVG](samples/PrimitiveGallery/generated/07-gui-svg-connected-points.svg)](samples/PrimitiveGallery/README.md)

This image is generated by the C# proof program in `integrations/GuiSvg/Proof/Program.cs`. It builds real `VisualizerGeometry`, material resources, draw commands, and a `VisualizerFrame`; the optional `GuiSvgVisualizerBackend` consumes that frame through the Visualizer API, builds neutral GUI nodes, and delegates SVG serialization to the reusable `TheSingularityWorkshop.GUI.SVG` adapter.

The old rectangle is gone: four differently colored point meshes connect through four segment meshes, and the motion trail follows an irregular closed route that explicitly returns to its start. The three marker pulses and moving dashed trace are explicit SVG animation nodes. The motion is presentation-only—not an FSM update loop or a production GPU renderer.

### Follow the color-coded API handoff

- 🟦 **Scene and contract data** — geometry, per-point materials, segment draws, and the `VisualizerFrame`.
- 🟩 **Your API is consumed here** — `new Visualizer(...)` and `await visualizer.RenderAsync(frame)`.
- 🟨 **Optional GUI interoperability** — the integration backend maps submitted triangles to GUI nodes and calls `SvgGuiRenderer.Render(scene.Build())`; animation is expressed as SVG nodes, not handwritten HTML behavior. For general SVG artifacts, use `SvgVisualizerBackend` directly instead.

```csharp
// 🟦 integrations/GuiSvg/Proof/Program.cs — the real scene enters a frame.
var frame = new VisualizerFrame(
    new VisualizerView(Vector3.Zero, Matrix4x4.Identity, Matrix4x4.Identity),
    commands);

// 🟩 The public Visualizer API consumes that frame and its resource catalog.
await using var visualizer = new Visualizer(
    new GuiSvgVisualizerBackend(output, animateConnectedPoints: true),
    catalog);
var result = await visualizer.RenderAsync(frame);

// 🟨 integrations/GuiSvg/GuiSvgVisualizerBackend.cs — GUI.SVG emits the SVG.
var svg = _renderer.Render(scene.Build(), width: 320, height: 180);
File.WriteAllText(_outputPath, svg);
```

[Open the scene builder](integrations/GuiSvg/Proof/Program.cs) · [Open the GUI.SVG Visualizer backend](integrations/GuiSvg/GuiSvgVisualizerBackend.cs) · [Open the reusable SVG renderer](https://github.com/TrentBest/TheSingularityWorkshop.GUI/blob/development/src/SVG/SvgGuiRenderer.cs) · [Inspect the color-coded presentation](samples/PrimitiveGallery/api-consumption.html)

The [Renderer → Visualize tri-view proof](integrations/RendererAdapter/Proof/README.md) emits three inspectable outputs from one canonical Renderer frame: GUI.SVG documentation output, a structured Renderer JSON projection, and Visualize's own CPU/SVG backend output. It verifies identity, resource mapping, representation, command order, and draw-count parity. This remains a CPU-side integration proof—not the complete bucket/scheduling pipeline. The separate Laboratories Vulkan harness now exercises the Renderer adapter into the offscreen software-Vulkan workload, but does not yet prove the complete bucket/scheduler pipeline or live host presentation.

This is an **optional integration proof**, not the default Visualize-owned SVG artifact path or the complete rendering ambition. GUI.SVG remains useful when the input is a semantic GUI tree and GUI-specific SVG features are desired. The integration sample uses a deliberately simple XY projection unless its explicit camera-projection option is enabled; it is not depth-tested production rendering and should not be presented as such.

### First perspective-projected 3D proof—and the boundary stays explicit

The C# proof now submits an indexed octahedron through Visualizer's geometry, material, draw-command, and frame contracts, then uses the frame's world, view, and perspective-projection matrices to produce **08 · Perspective-projected 3D mesh**. The same CI proof set emits **09 · GUI.SVG feature gallery**, including advanced filter and lighting definitions. Both outputs are generated from the C# code path, not redrawn in browser JavaScript; CI uploads them with the other generated SVG proofs.

This is a perspective-projection proof, not a finished 3D renderer: the sample uses a convex opaque mesh and painter ordering, while the GUI.SVG backend remains a CPU-side manifestation adapter without GPU depth testing, general clipping, or production lighting. Keeping that boundary visible is part of the proof, not a disclaimer to hide.


Development CI checks out the GUI repository's `development` branch and tests this integration against the actual GUI.SVG project. GUI.SVG remains an independently owned package proof. Visualize itself is non-packable: hosts acquire its versioned MicroBundle artifact through the repository/host boundary and compose it through FSM_COS. The Visualize build workflow does not pack or publish a Visualize NuGet capability.

The larger [living SVG illustration](docs/assets/living-showcase.svg) shows the direction for documentation visuals. The [interactive SVG Primitive Lab source](samples/PrimitiveGallery/index.html) is the browser-only sandbox for changing primitive type, count, positions, colour, and spread; it is intentionally a separate execution path. The generated GUI.SVG feature gallery now includes a real SVG anchor from its title to the [adapter guide](https://github.com/TrentBest/TheSingularityWorkshop.GUI/blob/development/docs/SVG_ADAPTER.md), so navigation can be part of the manifested scene without hand-written browser event code. The GUI.SVG package also carries its own package README, adapter guide, and checked-in generated gallery snapshot; CI regenerates and compares that snapshot before packaging. The [Primitive Gallery guide](samples/PrimitiveGallery/README.md) puts the contract-backed output, browser experiment, and their evidence boundaries side by side. The [SVG living-documentation guide](docs/SVG_LIVING_DOCUMENTATION.md) consolidates the executable proof ladder from primitive frames through Renderer-to-GUI.SVG city output.

Next, we will replace more illustrative motion with behavior and scene data controlled by the Workshop's own code, keeping the SVG surface subordinate to your state and composition rules. Consumer-specific scenes, such as raWWar's soldier and exoskeleton, belong in the consuming Experience and should exercise Visualize through its public contracts, not define Visualize's own sample identity.

TheSingularityWorkshop.Visualize is the presentation-execution project for The Singularity Workshop. It turns observer-aware presentation data from [TheSingularityWorkshop.Renderer](https://github.com/TrentBest/TheSingularityWorkshop.Renderer) into visual output without making a particular windowing toolkit or graphics API the definition of the world. The direct SVG artifact backend is CPU-only. An optional Vulkan backend now proves offscreen indexed instancing, depth occlusion, and same-queue compute-to-render on Mesa lavapipe; a production GPU renderer, physical-hardware validation, and host presentation remain separate milestones.

The first desktop host is **AnyApp on WPF**. **No production graphics API has been selected.** The next milestone is to connect the Workshop's array-first data model to a backend without binding world meaning to one display technology. A real Experience such as raWWar should provide the domain-specific scene and demonstrate consumption of Visualize; this repository's examples should stay small, neutral, and contract-focused.

## 🟦 01 What

![](docs/assets/dividers/blue.svg)

Visualize owns the execution of presentation work: GPU resource descriptions, backend execution, frame submission, cache reuse, bucket composition, and diagnostics. It consumes Renderer’s Event Horizon and bucket classification; it does not create a competing observer policy or let Renderer dictate its visual implementation.

The GPU holds disposable projections of the world. GPU buffers, pose samples, visibility lists, and render targets must be reconstructable from authoritative state and presentation inputs.

## 🟣 02 Why

![](docs/assets/dividers/violet.svg)

A rendering architecture becomes difficult to evolve when world meaning, observer-relative detail, graphics execution, and window lifecycle are tangled together. Visualize gives GPU-facing execution a focused boundary so hosts and graphics backends can evolve without becoming the authority over the world.

The Workshop's central performance hypothesis is to reduce unnecessary computational detail before drawing, then execute the remaining parallel presentation work efficiently. Array-first data layouts, bulk transfer, instancing, and GPU compute are candidates to measure—not performance claims by themselves.

## 🔺 03 How

![](docs/assets/dividers/triangle-red.svg)

The responsibility flow is deliberate:

- **Experience / raWWar** owns world meaning and authoritative state.
- **FSM_API** supplies stateful behavior and scheduling.
- **[Gestures](https://github.com/TrentBest/TheSingularityWorkshop.Gestures)** defines reusable procedural motion and CPU reference evaluation.
- **Renderer** assigns work to observer-relative Event Horizons and named buckets; it supplies classification and refresh/validity signals, not visual implementation.
- **Visualize** manifests bucket contents, reuses valid outputs, assembles the current image, and produces pixels through a selected backend and host surface.
- **AnyApp, WebPage, and other hosts** own host lifecycle and choose which Experience to compose.
- **FSM_COS** composes capabilities; it is not a graphics API, renderer, visualizer, or game loop.

### 🟢 Current implementation status

![](docs/assets/dividers/green.svg)

This repository has backend-neutral frame contracts, revisioned geometry/material resources, immutable instance buffers with explicit source-range selection, and a CPU retained-image compositor with deterministic layer order, linear-light source-over blending, coverage union, and provenance retention. The compositor's seven contract tests pass in [Build and test #2200](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49479450672) on commit [3c0aaaec](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/3c0aaaec262e6c3ac691d44b4c971d552ba10ca9). A narrow adapter maps Renderer output into `VisualizerFrame`, preserving entity/part identity and retained-image provenance. The Laboratories Vulkan proof builds Renderer observer-selected frames and carries selected commands through the adapter, resource resolver, and workload encoder. The optional Vulkan adapter performs fence-completed staging transfers, indexed instanced drawing, depth-tested offscreen rendering, and same-queue compute-to-render using the same 80-byte instance buffer; Mesa lavapipe readback verifies transform, instance range, depth ordering, and compute-written magenta tint in [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521). These are software-Vulkan correctness and CPU reference results—not physical-GPU performance, asynchronous compute, GPU-resident retained-image composition, AnyApp/WPF host presentation, or a live host-driven Renderer scene.

### What is real, what is illustrative, and what remains to build

To keep the living documentation honest, examples use these distinctions:

- **Implemented contract:** code and tests in this repository establish the behavior explicitly described by the contract. A passing contract test does not prove GPU execution.
- **Browser experiment:** an HTML/SVG/WebGPU page may animate or render its own demonstration logic. Unless a documented bridge says otherwise, it must not be described as executing the C# Visualize or FSM_API implementation.
- **Concept / proposed integration:** an architectural direction or illustrative behavior that still needs implementation and verification. It is intent, not a capability claim.
- **Hardware-verified:** reserve this for a path actually exercised on identified hardware/browser or host—not merely one that compiles or passes CI.

In particular, the interactive Primitive Gallery and lighting lab are browser-side experiments; the SVG proof harness exercises the C# Visualizer CPU/SVG path; and the native Vulkan proof exercises the optional C# Vulkan adapter offscreen on Mesa lavapipe. They are separate execution paths with separate evidence. Likewise, the intended FSM_API → motion/pose → Renderer policy → Visualize presentation flow is an architectural direction wherever an end-to-end, tested connection has not yet been demonstrated. We should promote a claim from concept to implementation only when the corresponding code and evidence exist.

An isolated WPF/Direct3D 12 clear-and-present experiment exists under `samples/WpfD3D12Proof`. It compiles in Windows CI, but a real hardware/runtime capture has not yet been recorded. It draws no geometry, uses correctness-first per-frame synchronization, and is **not a selected backend**.

## 🟢 04 See the work and explore it

![](docs/assets/dividers/green.svg)

The illustration above is the no-launch overview. For deeper inspection, the documentation links below take you directly to the implementation and the current visual experiments. GitHub displays this README and its SVG artwork in place; the browser labs are separate HTML/WebGPU or SVG experiments, not embedded executions of the C# assembly.

- **[Array-first GPU workload contract](samples/ArrayFirstWorkload/README.md)** — deterministic shared inputs and evidence limits for native/browser comparisons.
- **[Array-first dataset generator](samples/ArrayFirstWorkload/Generator/README.md)** — create contiguous vertex, index, and instance arrays with a SHA-256 manifest.
- **[Shared-data WebGPU runner](samples/ArrayFirstWorkload/WebGpuRunner/README.md)** — browser indexed-instancing proof that consumes the generated arrays and optional Renderer trace.
- **[Starbase 01 WebGPU exterior + hangar interior](samples/Starbase01/WebGpuRunner/README.md)** — deterministic metre-scale station, Hangar Bay 01, and Shuttle 07 geometry with stable semantic assemblies, a host-controlled observer-frame API, and bounded first-person camera walkabout; still not a live Renderer-selected frame, Physics-authoritative locomotion/collision, or a complete raWWar Experience.
- **[Soldier Field WebGPU research lab](samples/SoldierField/WebGpuRunner/README.md)** — a 38-part procedural soldier with part-level damage and research experiments; browser-side evidence only, not a hardware-validated production renderer.
- **[Primitive Gallery source and guide](samples/PrimitiveGallery/README.md)** — the interactive point/line progression and what each step demonstrates.
- **[Primitive Gallery page](samples/PrimitiveGallery/index.html)** — inspect the experiment's actual HTML, SVG, and JavaScript.
- **[Surface Normals & Light lab](samples/NormalLightingLab/index.html)** — change light direction, ambient contribution, diffuse strength, sample density, and normal overlays in a live SVG study.

To run the current .NET test suite, you need the **.NET 10 SDK**. From the repository root:

```powershell
dotnet restore TheSingularityWorkshop.Visualize.slnx
dotnet build TheSingularityWorkshop.Visualize.slnx --configuration Release
dotnet test TheSingularityWorkshop.Visualize.slnx --configuration Release
```

The tests verify the current contracts. To explore the first visible SVG sequence, run `py -m http.server 8080` from the repository root and open [Primitive Gallery](http://localhost:8080/samples/PrimitiveGallery/); it steps from one point through 10,000 points and connected/independent lines. The gallery's [README](samples/PrimitiveGallery/README.md) lists expected observations and explains the timing counter. The showcase remains deliberately neutral. Domain-specific scene and workload demonstrations should live with their consuming Experience—for example, raWWar—and call Visualize through its supported contracts.

## 🟪 05 Available documentation and theory

![](docs/assets/dividers/purple.svg)

- [Architecture](docs/ARCHITECTURE.md) — follow data from authoritative state to the host surface and understand which layer owns each decision.
- [Visual primitives](docs/PRIMITIVES.md) — start with the [interactive SVG Primitive Gallery](samples/PrimitiveGallery/index.html), then explore [surface normals and live diffuse lighting](samples/NormalLightingLab/index.html), and distinguish each browser experiment from the current C# contracts.
- [Gestures and procedural motion](docs/GESTURES_AND_POSE_PIPELINE.md) — see how physical procedures become evaluated pose data without making Visualize the owner of motion semantics.
- [GPU backend strategy](docs/GPU_BACKEND_STRATEGY.md) — compare backend responsibilities and the intended native/browser directions, with array-first execution as a constraint.
- [Isolated WPF/Direct3D 12 experiment](samples/WpfD3D12Proof/README.md) — inspect the exploratory native-surface proof and its limitations.
- [Implementation roadmap](docs/IMPLEMENTATION_ROADMAP.md) — see the engineering milestones and their current boundaries.
- [Singularity City rendering handoff](docs/integrations/SINGULARITY_CITY_RENDERING_HANDOFF.md) — coordinate the Renderer / Visualize vertical slice with WebPage, from city plan view toward street-level exploration.
- [Performance and benchmark rules](docs/PERFORMANCE.md) — understand how performance evidence must be collected and reported.
- [Environment and scene composition](docs/ENVIRONMENT_AND_SCENE_COMPOSITION.md) — define the composable scene across surfaces, volumetric media, weather, sound, haptics, persistence, and staged proofs. The first implemented [complete scene snapshot contract](docs/ENVIRONMENT_AND_SCENE_COMPOSITION.md#9-implemented-first-scene-snapshot-contract) documents stable object identity, deterministic full replacement, visibility/layers, and camera separation.
- [Formation field presentation](docs/FORMATION_FIELD_PRESENTATION.md) — define the isometric drill-field concept, row-by-row Fall In, orderly Fall Out, and visual scaling from soldiers to squads and platoons.
- [Physics-based lighting, shadows, and extensible math](docs/LIGHTING_AND_SHADOWS.md) — understand physical light-source meaning, independent horizon work buckets, MicroBundle arbitration, cache invalidation, and the staged plan for optional math optimizations.
- [Open questions](docs/OPEN_QUESTIONS.md) — review unresolved design decisions.
- [Rotating spacecraft armor research note](docs/RESEARCH_NOTES.md) — a concept-only trade study with explicit thermal, exposure, structural, and mass/power caveats.
- [Visual effects and GPU domain](docs/VISUAL_EFFECTS_AND_GPU_DOMAIN.md) — distinguish image-producing responsibilities, event/field contracts, GPU suitability, and the proof ladder.
- [GPU surface lifecycle plan](docs/GPU_SURFACE_LIFECYCLE_PLAN.md) — define GPU resource ownership and evidence levels without prematurely selecting a graphics API.
- [Native Vulkan GPU proof](docs/GPU_NATIVE_VULKAN_DEVICE_PROOF.md) — first device-backed execution, offscreen pixel verification, and the later AnyApp surface handoff; implementation is tracked in [#54](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/54).
- [Universe scale journey](docs/UNIVERSE_SCALE_JOURNEY.md) — a conceptual storyboard from cell 42 to the living Workshop moniker, not a live renderer.
- [Decision records](docs/decisions/README.md) — follow architectural choices and their rationale.

## 🟢 Build and test

![](docs/assets/dividers/green.svg)

The commands above use the solution file and the installed .NET 10 SDK. CI also collects Cobertura coverage and uploads build, test, and package artifacts for review.

## 🟣 Release discipline

![](docs/assets/dividers/violet.svg)

The package is not ready for NuGet merely because its contracts compile. A selected and supported GPU backend, host integration, tests, documented device requirements, performance evidence, package review, and dependency/license audit are required. Any NuGet publishing workflow must remain disabled by default and may only be enabled with explicit approval.

---

---

<p align="center">
  <a href="https://github.com/TrentBest/FSM_API">
    <img src="https://raw.githubusercontent.com/TrentBest/FSM_API/master/Documentation/Branding/TheSingularityWorkshop.png" alt="The Singularity Workshop" height="180">
  </a>
</p>


The focused lighting/shadow resource-handoff regression is `tests/TheSingularityWorkshop.Visualize.Tests/LightingShadowBucketHandoffTests.cs`. It proves independent Lighting and Shadows cache publication and gates combined frame readiness on both current outputs; it is a CPU contract test, not a GPU lighting/shadow pixel proof.
