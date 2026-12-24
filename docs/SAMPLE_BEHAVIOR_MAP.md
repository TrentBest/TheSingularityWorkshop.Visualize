# Sample and integration behavior map

**Audited branch:** `development`  
**Audited source revision:** `8b3acb52c6df0ce2d409edd6c2766dadf189eb3e`  
**Purpose:** describe the actual executable sample surfaces, their upstream inputs, and the limits of the evidence they produce. These are experiments and presentation fixtures, not interchangeable production backends.

## Browser WebGPU workloads

### ArrayFirstWorkload — Renderer trace and array-first upload

**Sources**
- `samples/ArrayFirstWorkload/Generator/Program.cs`
- `samples/ArrayFirstWorkload/workload.json`
- `samples/ArrayFirstWorkload/WebGpuRunner/index.html`
- `samples/ArrayFirstWorkload/WebGpuRunner/renderer-trace.mjs`
- `samples/ArrayFirstWorkload/WebGpuRunner/renderer-trace.test.mjs`

The .NET generator emits a deterministic workload manifest and array data. The browser runner reads the manifest, validates records, fetches typed-array payloads, creates GPU buffers and renders the Near/Far cohorts. Its trace validator consumes the stable Renderer trace subset: schema/workload identity, frame count and ordering, strictly increasing timestamps, Near/Far horizon, bucket identity and refresh/reuse flags.

The test file validates accepted and rejected trace shapes. It does not exercise a WebGPU adapter, command submission, physical GPU timing, or the visual result. The browser runner does request a WebGPU adapter/device and uses GPU buffers and a render loop; its reported timings are local observations, not calibrated cross-device benchmarks.

### SoldierField — observer policy, procedural exoskeleton, and research simulation

**Sources**
- `samples/SoldierField/WebGpuRunner/index.html`
- `observer-api.mjs`, `observer-api.test.mjs`
- `renderer-policy.json`, `renderer-policy.test.mjs`
- `soldier-geometry.js`, `soldier-geometry.test.mjs`
- `soldier-cut-sheet.mjs`, `soldier-cut-sheet.test.mjs`
- `soldier-research-simulation.mjs`, `soldier-research-simulation.test.mjs`
- `soldier-geometry.json`, `soldier-part-records.json`
- `research-demonstrations.json`, `research-demonstrations.schema.json`, `research-trial.schema.json`

This is a multi-layer laboratory, not just a mesh viewer:

1. **Observer API:** validates stable scene/observer/coordinate-space identity, finite position, normalized quaternion, perspective projection and positive viewport. It freezes snapshots, maintains multiple observer identities, fails closed until the host marks the renderer ready, and maps the camera pose into a GPU uniform. Orthographic projection is explicitly unsupported.
2. **Renderer policy fixture:** a generated manifest describes eight representation horizons. The policy test verifies a 45-entry matrix (nine distance probes × five minimum-representation ranks), the FSM-state/representation correspondence, cadence/frame intervals and the attention override. The HTML consumes that matrix to select active work; stress mode intentionally draws all horizon workloads.
3. **GPU workload:** WebGPU creates a render pipeline, depth target, camera/thermal uniform buffers, instanced storage buffers, and a procedural specimen view. The selected policy controls horizon refresh/draw work and dust instance budgets. The page reports upload/update/reuse/policy-skip observations.
4. **Procedural semantic geometry:** 38 stable component IDs build deterministic position+colour triangle-list data. Selected parts can be isolated; impact overlays are visible geometry localized to box-part faces.
5. **Cut sheets:** a stable part record is transformed into a machine-readable cut-sheet object. Missing physical specifications remain explicit unknowns; nominal render-blockout dimensions are not fabrication-ready.
6. **Research loop:** a deterministic state machine models catalog purchase, setup, firing, cooling research, damage and thermal history. Trial records retain versioned IDs and stable part identity.

The tests cover observer validation and basis conventions, independent observer snapshots, policy matrix correctness, stable geometry identity and deterministic finite vertex data, part-local damage overlays, cut-sheet unknowns, and versioned fictional trials.

**Evidence boundary:** credits, setup durations, impacts, integrity, temperatures and cooling improvements are explicitly fictional simulation values. Rendered damage overlays are not volumetric fracture or a validated materials model. This is not a weapons effectiveness model, certified engineering analysis, fabrication package, or measured thermal study. The WebGPU page can exercise a real browser GPU path when supported, but its local timings are not a calibrated benchmark.

### Starbase 01 — exterior survey and arrival previsualization

**Sources**
- `samples/Starbase01/WebGpuRunner/index.html`
- `starbase-geometry.mjs`
- `starbase-arrival-camera.mjs`
- `starbase-arrival-camera.test.mjs`
- `starbase-geometry.test.mjs`

Procedural geometry emits metre-scale, right-handed (+X right, +Y up, +Z forward) triangle-list vertices and component ranges with stable IDs. The WebGPU page creates a render pipeline and animates a full-screen exterior survey. The separate arrival-camera helper samples a deterministic 14-second orbit-to-hangar camera previsualization from smooth keyframes.

The camera helper explicitly is not a player spawn or Physics trajectory. The tests validate camera path behavior and deterministic geometry contracts; they do not establish collision, flight dynamics, docking, multiplayer or a full interactive station interior.

### FrameSequenceProof — deterministic SVG animatic producer

**Sources**
- `samples/FrameSequenceProof/FrameSequenceProof.csproj`
- `samples/FrameSequenceProof/Program.cs`
- `samples/FrameSequenceProof/index.html`

The .NET 10 proof creates five explicitly authored scene frames, pins one fixture scene/session/source revision and renderer revision, and passes each frame through the production `VisualizerFrameSequenceExporter`. That producer snapshots logical resources, renders with the existing CPU `SvgVisualizerBackend`, emits five SVG payloads and a versioned manifest with per-frame and ordered sequence SHA-256 digests. The Pages viewer reads the generated manifest and displays the exact SVG files.

**Evidence boundary:** authored fixture data only. It is not an Experience observation, Model Railway recording, ambient viewport capture, GPU framebuffer, or playable video. It proves deterministic CPU/SVG sequence packaging and provenance validation only.

## Native and SVG proof surfaces

| Surface | What the source demonstrates | What it does not establish |
|---|---|---|
| `samples/VulkanTransferProof` | Vulkan software-device buffer transfer, offscreen rendering and readback path used by the dedicated workflow | Physical GPU performance or host-window presentation |
| `samples/WpfD3D12Proof` | WPF-hosted D3D12 clear/present and surface lifecycle experiment | General Visualize backend parity, indexed scene rendering, compute pipeline or performance |
| `samples/PrimitiveGallery` | GUI.SVG/SVG-oriented primitive and mesh presentation examples, plus API-consumption and FSM trace-replay pages | Vulkan depth correctness or a general authoring runtime |
| `samples/EnvironmentSceneProof` | Deterministic environment-scene identity/revision and static artifact path | Physics, interaction, collision or authoritative world simulation |
| `samples/MyCityBlockProof` | Domain-neutral city-block fixture with stable parcel/building identity and representation transitions | Authoritative MyCity domain data |
| `samples/TacticalMapProof` | Typed tactical-map primitives and deterministic SVG/manifest output | Live encounter rules, simulation state or GPU execution |
| `samples/RendererPolicyManifest` | Renderer policy manifest serialization for downstream inspection | Independent reimplementation or ownership of Renderer policy |

## Integration proof programs

| Harness | Boundary exercised | Evidence interpretation |
|---|---|---|
| `integrations/GuiSvg/Proof` | Visualize frame to GUI.SVG/SVG artifact | CPU-side serialization and artifact validity |
| `integrations/GuiSvg/Proof/PerspectiveMeshProof.cs` | Perspective-projected mesh presentation | Projection and SVG output, not GPU depth testing |
| `integrations/GuiSvg/ObserverFrameProof` | Observer-relative frame into GUI.SVG | Frame adaptation and visual artifact |
| `integrations/GuiSvg/CityMassingProof` | City massing data into GUI.SVG | Deterministic massing presentation |
| `integrations/GuiSvg/ExtremusCrowdProof` | Crowd fixture presentation | Scene/instance visualization, not crowd simulation authority |
| `integrations/RendererAdapter/Proof` | Renderer frame adapter to SVG | Adapter semantics and serialized output |
| `integrations/RendererAdapter/DroneConstructionProof` | Renderer-selected construction frame into Visualize | Exact-head integration workflow proof; not a production ConstructionBots runtime |
| `integrations/RendererAdapter/CapsuleClinicProof` | Renderer-selected clinic frame into Visualize | Exact-head integration workflow proof; not a clinical/medical model |

## Ownership and interpretation

- **Renderer** owns observer-relative representation selection, horizons, cadence and authoritative frame semantics. A manifest generated from Renderer is consumed as evidence/input; Visualize does not redefine its policy.
- **Visualize** owns neutral frame/resource resolution, workload encoding, backend execution, retained-image handling and evidence presentation.
- **GUI.SVG** is one CPU-side manifestation path. SVG success is not evidence of native GPU execution.
- **Browser WebGPU samples** own their browser host/device setup and demonstrate selected browser execution paths; they do not make the browser runner a replacement for the native Visualize backend.
- **StoryBuilder** owns canonical cinematic scene/beat/timing/narration/provenance and destination contracts. These sample pages are content and proof sources, not a competing cinematic schema.

## Maintenance rule

Update this map when sample behavior or proof harnesses change. Keep four kinds of evidence separate: production source contracts (UML), executable tests, sample behavior, and workflow-generated proof artifacts. State exact backend and environment whenever claiming a capability.
