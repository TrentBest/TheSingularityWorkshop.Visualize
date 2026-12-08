# `src/GPU/VisualizerWorkloadEncoder.cs` — array-first workload serialization

`VisualizerWorkloadEncoder.Encode(resolvedDraw)` emits fresh little-endian byte arrays from resolved CPU snapshots. Layout v1 uses XYZ float32 vertices (12-byte stride), uint32 indices (4-byte stride), and 80-byte instance records (16 row-major float32 matrix values followed by RGBA float32). Non-instanced draws emit one command-transform/material-color instance; instanced draws compact the requested source range. Non-finite values are rejected.

```mermaid
classDiagram
  class VisualizerWorkloadEncoder {
    VertexStrideBytes
    IndexStrideBytes
    InstanceStrideBytes
    Encode(draw)
  }
  class VisualizerWorkloadBytes {
    byte[] Vertices
    byte[] Indices
    byte[] Instances
    VertexCount
    IndexCount
    InstanceCount
  }
  VisualizerWorkloadEncoder ..> ResolvedVisualizerDrawCommand
  VisualizerWorkloadEncoder --> VisualizerWorkloadBytes
```

The first vertex layout intentionally omits normals, texture coordinates and per-vertex color. The encoder returns managed arrays only; upload/submission are backend responsibilities.
