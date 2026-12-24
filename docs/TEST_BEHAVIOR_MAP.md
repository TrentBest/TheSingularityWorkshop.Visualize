# Visualize test behavior map

**Audited branch:** `development`  
**Audited source revision:** `937df285a79ada39d46bff572a4c03e0634f20ac`  
**Purpose:** map checked-in automated tests to observable contracts. This is a behavior inventory, not a claim that every backend, host, workload scale, or runtime environment is covered.

## Test projects and execution surfaces

| Project / suite | What it exercises | Important boundary |
|---|---|---|
| `tests/TheSingularityWorkshop.Visualize.Tests` | Core contracts, resource snapshots, validation, planning, frame execution, SVG serialization, GPU selection and Vulkan policy helpers | Unit tests use controlled inputs and fakes where applicable; they do not by themselves prove physical GPU behavior. |
| `tests/GuiSvgIntegration.Tests` | Visualizer frame → GUI.SVG serialization and explicit animation handoff | CPU-side serialized artifact, not GPU depth testing or native host presentation. |
| `tests/CityWorld/city-world.test.mjs` | Browser-side CityWorld behavior | Separate JavaScript test surface; not part of the C# xUnit project. |

## Core Visualize test suites

| Test source | Behavior under test |
|---|---|
| `VisualizerContractTests.cs` | Resource catalog resolves geometry, materials and instance snapshots; instanced draws require instance resources; invalid index/draw/instance ranges and missing resources fail before backend submission; backend disposal is exactly once. |
| `VisualizerDrawValidationTests.cs` | Undefined representations, index ranges outside the index buffer and base vertices outside geometry are rejected before submission. |
| `VisualizerBaseVertexTests.cs` | Base vertex applies to vertex indices rather than index-buffer offsets; invalid resolved vertices and out-of-range instance/index spans are rejected; disposal is idempotent, blocks future work and waits for in-flight submission. |
| `VisualizerFailureBoundaryTests.cs` | Missing material, geometry or instance resources fail before submission; backend failure propagates after exactly one submission. |
| `VisualizerExecutionTests.cs` | Processing-group updates advance an owned frame context; cancellation of submission is observed on a later group update. |
| `VisualizerFrameContractTests.cs` | Empty command frames and finite view data are accepted; non-finite observer positions, view/projection matrices and world transforms are rejected. |
| `VisualizerFrameSequenceExporterTests.cs` | Deterministic SVG frame bytes and manifest, stable per-frame/sequence SHA-256, contiguous ordered indices, non-overlapping timing, source/renderer revision coherence, and fail-closed behavior for missing resources; output is an animatic, not playable video. |
| `VisualizerFrameResolverTests.cs` | Frame resolution snapshots referenced resources, preserves command order and rejects missing resources, invalid index/base-vertex/instance ranges and null inputs. |
| `VisualizerFrameResourcePlannerTests.cs` | Resource planning deduplicates references while preserving draw order; a resource revision changing during frame resolution is rejected. |
| `VisualizerGeometryValidationTests.cs` | Geometry rejects non-finite positions, normals, texture coordinates and colors; finite data retains snapshot semantics. |
| `VisualizerInstanceBufferValidationTests.cs` | Instance buffers reject non-finite transforms and tints and accept finite values. |
| `VisualizerBulkMemoryTests.cs` | Geometry and instance buffers expose contiguous memory for the same immutable snapshot without exposing caller-owned mutable arrays. |
| `VisualizerWorkloadEncoderTests.cs` | Encoded workload layout uses position-only vertices, 32-bit indices and 80-byte instances; non-instanced draws retain world transform/material color; invalid geometry is rejected before encoding. |
| `VisualizerProjectionRequestTests.cs` | Source rectangles remain distinct from destination viewports; coordinate, dimension, overflow, coordinate-system, viewport, transform, target-identity and uninitialized-value constraints are validated. |
| `VisualizerProjectionBatchTests.cs` | Projection batches preserve caller order, snapshot their request collection, expose read-only requests, and reject empty, duplicate (ordinal/case-sensitive) or null entries. |
| `VisualizerRetainedImageTests.cs` | Retained far images are reused only while content/source/observer revisions remain valid; composition order and back-to-front layers are enforced; any supplied composition provenance (including partial metadata) is detected; reprojection coverage handles disocclusion, nearest-depth overlap and invalid sample/transform data. |
| `VisualizerRetainedImageReprojectorTests.cs` | CPU reference pixel reprojection copies retained RGBA8 pixels using world-space coverage, respects padded source rows, resolves overlap to nearest depth, preserves disocclusion as transparent holes, leaves the source immutable, and rejects mismatched source/coverage extents; no GPU compositor or performance claim. |\n| `VisualizerRetainedImageCompositorTests.cs` | CPU reference source-over composition sorts projected layers back-to-front, blends sRGB colors in linear light, preserves transparent/disoccluded pixels, unions coverage, validates target/observer coherence, and returns immutable output; no GPU or performance claim. |
| `VisualizerRetainedImagePayloadTests.cs` | Pixel payloads defensively copy data and expose active rows; bounded dirty-rectangle patching is copy-on-write with revision advancement; stale/missing/mismatched/out-of-bounds patches fail without mutation; multi-image snapshots retain the captured immutable generation across later patches and full replacements; frame planning deduplicates payloads and preserves composition order. |
| `RendererFrameAdapterTests.cs` | Renderer adaptation preserves draw-part identity, retained-image IDs and source/content/observer/extent/layer provenance through independent resource/image mappers, plus frame source provenance; invalid mapped identities are rejected. |
| `VisualizerBucketedImageAssemblyTests.cs` | CPU retained-image planning covers 1,000 contributions across opaque source buckets, duplicate-resource reuse, observer-revision coherence, and atomic multi-image snapshot-provider selection, legacy composition metadata defaults, and acceptance of matching composition provenance and rejection of stale, repeated, or partially populated composition-to-payload provenance; no GPU compositor or performance claim. |
| `VisualizerBucketFrameSnapshotTests.cs` | Frame-level CPU snapshot classifies current, stale-fallback and missing outputs; preserves duplicate positions; rejects mixed observer revisions, mismatched bucket identity, invalid current claims, and incomplete request/output vectors. |
| `VisualizerBucketCacheTests.cs` | CPU bucket publication retains stale fallback, rejects incomplete/superseded/revision-stale candidates, isolates horizon/bucket identities, refreshes only the changed entry in a 1,000-bucket fixture and preserves the exact published payload references of neighboring buckets, and captures request-ordered multi-bucket snapshots with explicit missing and stale entries under one cache lock, and rejects mixed observer revisions. |
| `VisualizerSceneSnapshotTests.cs` | Complete scene snapshots produce deterministic multi-object SVG; identity survives increasing revisions; objects sort by layer and stable entity identity; hidden/unselected layers filter; view changes do not mutate world transforms; invalid, duplicate or cross-entity identities fail. |
| `VisualizerSvgDocumentTests.cs` | SVG serialization is deterministic, parseable and culture-invariant; duplicate IDs, invalid viewport/geometry/opacity/font/presentation values are rejected; IDs/colors are validated; primitive metadata is snapshotted; background IDs and semantic circle/text elements are handled deterministically. |
| `SvgVisualizerBackendTests.cs` | Triangle and semantic metadata output, alpha endpoints, invalid colors/alpha/index counts, cancellation, sink failure, frame-number behavior, disposed-backend rejection, serialized concurrent sink calls and disposal waiting for active sink calls. |
| `VisualizeMicroBundleTests.cs` | Stable Visualize capability identity is separate from runtime numeric identity; loading records composition without allocating graphics resources; activation requires host resources and transfers backend disposal to Visualizer; no arbitration occurs without a composition change. |
| `MyCityBlockPipelineTests.cs` | Empty scene is a valid empty artifact while absent frame is invalid; missing geometry/material and invalid draw ranges fail; geometry index snapshots validate; representation changes preserve city entity identity. |

## GPU abstraction and Vulkan policy tests

| Test source | Behavior under test |
|---|---|
| `GpuBufferDescriptorTests.cs` | Buffer descriptors validate positive sizes and known usage flags; upload/readback ranges handle exact-fit, zero-length, out-of-range and overflow cases; readback requires transfer-source usage and guards managed-array length; optional device diagnostics may remain unknown. |
| `GpuSystemDetectorTests.cs` | Host and all provider adapters are enumerated; raw IDs and unknown details are preserved; software adapters remain visible; one backend failure does not suppress other providers; provider mislabelling is rejected; cancellation propagates; runtime/process architecture is captured. |
| `VulkanBufferUsageMapperTests.cs` | Individual and combined usage flags map without dropping flags; empty and unknown usage is rejected. |
| `VulkanMemoryTypeSelectorTests.cs` | Preferred properties are selected when available, required properties provide fallback, compatibility masks are honored, and impossible/invalid masks fail. |
| `VulkanOffscreenColorFormatSelectorTests.cs` | RGBA is preferred over BGRA when both satisfy required features; BGRA fallback works; missing features/null candidate collections fail. |
| `VulkanOffscreenDepthFormatSelectorTests.cs` | D32 is preferred over D16 when supported; D16 fallback works; candidates without depth-attachment support and null collections fail. |
| `VulkanQueueFamilySelectorTests.cs` | Queue selection requires all requested capabilities; graphics-only work can use graphics queues, while compute-to-render cannot; empty requirements/null capabilities fail. |

## Integration and browser tests

- `GuiSvgVisualizerBackendTests.cs`: a Visualizer frame is serialized through GUI.SVG and animation is explicit rather than silently implied.
- `city-world.test.mjs`: validates stable building-to-parcel identity and provenance; rejects missing parcel identity; selects Renderer representation horizon and cadence; builds finite WebGPU vertex data with source provenance; verifies per-entity cadence caching, immediate rebuild on horizon transition, entity-isolated scheduler state, invalid cadence/frame rejection, and scheduled geometry reuse. These tests exercise the JavaScript model/geometry/scheduler layer, not an actual browser GPU device or host presentation.

## Evidence boundaries and remaining gaps

The current tests strongly exercise input validation, immutable snapshots, resource identity/revision, deterministic serialization, frame ordering, failure boundaries, disposal/cancellation, and selected GPU capability/format/queue policies.

They do **not**, by this inventory alone, establish:
- physical-GPU throughput, calibrated timing, or comparative backend performance;
- real host-window/swap-chain presentation on target hardware;
- browser WebGPU parity with native Vulkan or WPF/D3D12;
- broad compute-to-render correctness across all backends and devices;
- long-running concurrency, memory-pressure, device-loss, driver-reset or multi-adapter stress behavior;
- production-scale scene/entity counts or measured frame budgets;
- full browser interaction coverage for every HTML/JavaScript/shader sample;
- complete test coverage of every nested integration proof harness and sample executable.

The dedicated workflow proofs and `docs/PROOF_CATALOG.md` complement these unit tests. Always bind claims to the exact commit, workflow, backend and artifact; do not promote a test fixture into an authoritative domain model or a software-device pass into physical-GPU evidence.

## Maintenance rule

When a test file or behavior changes, update this map in the same change. Keep tests as executable specifications, production UML as source-contract documentation, and proof catalogs as evidence-boundary documentation. They answer related but different questions.
