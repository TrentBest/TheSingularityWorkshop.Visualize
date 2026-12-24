# Visualize proof and sample catalog

This catalog distinguishes executable evidence from product capability. Each entry describes what the checked-in harness actually exercises and what it deliberately does not establish. Proofs are not interchangeable: deterministic SVG, package integration, software Vulkan pixel readback, and a native WPF clear/present loop establish different things.

## Shared workload and backend experiments

| Harness | Primary contract | Evidence boundary |
|---|---|---|
| [Array-first workload](../samples/ArrayFirstWorkload/README.md) | Deterministic contiguous vertex/index/instance data, fixed seed, byte counts, hashes, near/far cohorts, and common candidate profiles | Dataset generation is not a benchmark. The browser WebGPU runner's current draw path does not yet establish compute-to-render, update-trace replay, GPU timings, or native-vs-browser performance. |
| [WPF / Direct3D 12 proof](../samples/WpfD3D12Proof/README.md) | Windows native child surface, D3D12 device/queue/swap-chain lifecycle, clear/present, resize recreation | Exploratory only. No indexed geometry, array-first uploads, compute-to-render, hardware capture, or performance result. It is not a backend selection. |
| [Vulkan transfer proof](../samples/VulkanTransferProof/README.md) | Laboratories specimen identity → Visualize scene/frame/resource/workload contracts → Vulkan indexed/instanced rendering, compute-to-render, depth ordering, readback/PNG validation, manifest | Mesa lavapipe software Vulkan correctness evidence. It is not physical-GPU performance, calibrated scientific visualization, or host-window presentation. The scientific specimen is illustrative, not measurement or safety evidence. |

| [Frame sequence proof](../samples/FrameSequenceProof/README.md) | Production `VisualizerFrameSequenceExporter` → existing `SvgVisualizerBackend` → five SVG frame payloads + manifest + per-frame/sequence SHA-256 | Authored fixture and CPU/SVG only; not Experience capture, physical-GPU output, or encoded video. |

## CPU/SVG manifestation and scene contracts

| Harness | Primary contract | Evidence boundary |
|---|---|---|
| [Primitive Gallery](../samples/PrimitiveGallery/README.md) | Visualizer indexed primitives, instance buffers, line-like mesh, optional SVG animation, GUI.SVG adapter path, and camera-projected mesh study | CPU-side SVG. Animation nodes are presentation instructions, not authoritative FSM updates. GUI.SVG is not a production depth-tested 3D renderer. |
| [Environment scene proof](../samples/EnvironmentSceneProof/README.md) | Scene identity/revision continuity, stable entity IDs, deterministic repeat output, and changed output after a transform update | Illustrative fixture only; not Physics, a Gestures controller, collision state, interactive authoring, GPU execution, or MicroBundle composition. |
| [MyCity block proof](../samples/MyCityBlockProof/README.md) | Two scene revisions, stable district/parcel/building identities, near-to-distant representation detail change, deterministic SVG | Domain-neutral presentation fixture, not authoritative MyCity geography, ownership, residents, institutions, or economy. No GPU/live surface. |
| [Tactical map proof](../samples/TacticalMapProof/README.md) | Typed SVG rectangles, polygons, circles, text, stable author-supplied IDs, deterministic serialization, machine-readable manifest | Static CPU-side vector authoring model, not a live editor, authoritative encounter state, game rules engine, or GPU renderer. |

## Renderer policy and shared-frame proof

| Harness | Primary contract | Evidence boundary |
|---|---|---|
| [Renderer-selected frame proof](../integrations/RendererAdapter/Proof/README.md) | One Renderer-selected frame represented as documentation SVG, inspectable Renderer structure, and Visualize backend output; validates adaptation identity and ordering | The proof is only as strong as its selected backend. SVG output remains CPU-side; it does not imply GPU submission or host presentation. |
| [Renderer policy manifest](../samples/RendererPolicyManifest/RendererPolicyManifest.csproj) | .NET-generated observer-distance / minimum-representation policy matrix and FSM state transitions, exported as deterministic browser-consumable data | Browser consumes the generated manifest; it does not execute the .NET policy or constitute a GPU benchmark. |

## Integration proof harnesses

- [GUI.SVG proof](../integrations/GuiSvg/Proof/Program.cs) — submits a Visualizer frame through `GuiSvgVisualizerBackend`, exercising point/segment mesh resources and optional SVG route animation.
- [GUI.SVG perspective mesh proof](../integrations/GuiSvg/Proof/PerspectiveMeshProof.cs) — validates the camera-projection integration study; not a depth-tested GPU pipeline.
- [Renderer adapter proof](../integrations/RendererAdapter/Proof/Program.cs) — exercises Renderer representation selection, adaptation, identity preservation, and multiple output representations from one frame.
- [Drone Construction proof](../integrations/RendererAdapter/DroneConstructionProof/README.md) — application-facing Renderer→Visualize integration proof.
- [Capsule Clinic proof](../integrations/RendererAdapter/CapsuleClinicProof/README.md) — application-facing Renderer→Visualize integration proof.
- [GUI.SVG CityMassing proof](../integrations/GuiSvg/CityMassingProof/Program.cs) and [Extremus crowd proof](../integrations/GuiSvg/ExtremusCrowdProof/README.md) — specialized scene and crowd manifestations. Respect each manifest's CPU/GPU and simulation boundary.

## How to interpret a passing proof

1. Identify the exact source commit and workflow run. A successful earlier run is not evidence for a later changed source revision.
2. Read the proof's input fixture, manifest schema, backend identity, execution boundary, and output validation.
3. Distinguish CPU preparation, API submission, software-device execution, physical-device execution, pixel readback, and host presentation. They are separate stages.
4. Treat repeatability as correctness evidence for the tested inputs, not proof of scale or performance.
5. Do not promote illustrative fixtures into authoritative domain state. Domain owners (Renderer, Physics, MyCity, Laboratories, etc.) retain their semantics and authoritative data.

## Open evidence work

- Replay common near/far update and invalidation traces across candidate backends.
- Add same-workload correctness counters and measured CPU/GPU timings on physical target hardware.
- Prove compute-to-render synchronization and resource lifecycle across supported backends.
- Record a real host presentation path separately from offscreen readback.
- Keep proof outputs and source hashes tied to exact CI commits; do not convert a passing proof into a broader claim than its assertions support.
