# `src/GPU/VisualizerFrameWorkloadEncoder.cs` — packed multi-draw frame workload

`VisualizerFrameWorkloadEncoder.Encode(plan)` converts one coherent `VisualizerFrameResourcePlan` into a workload containing the source `VisualizerView`, three contiguous managed byte arrays, and an ordered draw-range table. The observer position, view matrix, and projection matrix pass through unchanged. Unique geometry and instance snapshots are packed once; every original draw retains its command index, semantic entity/part identity, logical resource IDs and revisions, index/vertex/instance offsets, instance count, and upstream representation.

The v1 array layouts are shared with `VisualizerWorkloadEncoder`: position-only XYZ float32 vertices (12-byte stride), uint32 indices (4-byte stride), and 80-byte instance records (16 row-major float32 matrix values followed by RGBA float32). Non-instanced draws append a private one-record transform/material-color entry. Non-finite values are rejected.

```mermaid
classDiagram
  class VisualizerFrameResourcePlan {
    View
    Geometries
    Materials
    Instances
    Draws
  }
  class VisualizerFrameWorkloadEncoder {
    Encode(plan)
    WriteVector3()
    WriteUInt32()
    WriteInstance()
  }
  class VisualizerFrameWorkload {
    VisualizerView View
    byte[] Vertices
    byte[] Indices
    byte[] Instances
    Draws
    VertexCount
    IndexCount
    InstanceCount
  }
  class VisualizerFrameDrawRange {
    CommandIndex
    Entity
    PartId
    GeometryRevision
    MaterialRevision
    InstanceRevision
    FirstIndex
    IndexCount
    VertexOffset
    FirstInstance
    InstanceCount
    Representation
  }
  VisualizerFrameResourcePlan --> VisualizerFrameWorkloadEncoder
  VisualizerFrameWorkloadEncoder --> VisualizerFrameWorkload
  VisualizerFrameWorkload o-- VisualizerFrameDrawRange
```

This is a CPU-side serialization boundary. It does not allocate native buffers, upload resources, submit Vulkan commands, render pixels, or establish a device cache. The Vulkan frame path consumes the preserved view/projection matrices as vertex-stage push constants; its row-major System.Numerics composition is documented with the backend implementation. Backends own those operations and must validate exact revision/lifetime behavior independently.
