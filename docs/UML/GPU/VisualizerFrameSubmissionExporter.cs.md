# UML — `VisualizerFrameSubmissionExporter.cs`

**Source:** [`src/GPU/VisualizerFrameSubmissionExporter.cs`](../../../src/GPU/VisualizerFrameSubmissionExporter.cs)  
**Tests:** [`VisualizerFrameSubmissionExporterTests.cs`](../../../tests/TheSingularityWorkshop.Visualize.Tests/VisualizerFrameSubmissionExporterTests.cs)

## Responsibility

Validate and serialize one immutable backend-neutral Visualizer frame, the logical resource snapshots referenced by its ordered draw commands, and generic source provenance into the versioned `visualize.browser-submission.v1` JSON envelope.

## Contract

- Calls `VisualizerFrameResolver.Resolve` before producing output.
- Preserves draw-command order and semantic entity/part IDs.
- Emits each referenced geometry, material, and instance resource once per logical ID, including its caller-managed revision.
- Emits an optional per-instance identity sidecar (`entityId`, `partId`, `representation`) only when frame commands cover every instance exactly once with one instance per command. Grouped commands, overlapping ranges, or incomplete coverage omit the sidecar rather than inventing per-instance identity.
- Preserves full-width semantic IDs as exact decimal strings when they exceed JavaScript's safe integer range; smaller IDs remain JSON numbers.
- Encodes geometry as position-only XYZ float32 and uint32 indices.
- Encodes material base color in linear RGBA and retains the double-sided flag.
- Encodes instance transforms as 16 row-major float32 values followed by linear RGBA.
- Preserves retained-image composition identity and revision metadata without pretending to include the retained pixel payload.
- Keeps source provenance outside the backend-neutral frame contract.

## Wire convention

Matrices are serialized in System.Numerics row-major `M11..M44` order. A WebGPU consumer that uploads these values as a WGSL column-major `mat4x4` and uses column-vector multiplication obtains the transpose needed to preserve System.Numerics row-vector semantics. The wire contract names the vertex, index, and instance layouts explicitly.

## Evidence boundary

This is a CPU-side transport/export contract. It is not a WebGPU device, canvas backend, shader pipeline, GPU upload cache, pixel/readback proof, browser host lifecycle, or physical-GPU performance result. Image composition metadata does not include image pixels. Starbase 01 remains an independent procedural sample until it consumes the envelope.

