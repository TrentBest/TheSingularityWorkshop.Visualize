# Visualize GPU Vulkan Adapter

This optional adapter package implements `IGpuAdapterProvider` using Silk.NET.Vulkan 2.23.0 and includes explicit logical-device creation, dedicated native buffer allocation, bounded staging transfers, offscreen image management, and a software-Vulkan indexed-draw pixel proof.

## Current scope

- Creates a minimal Vulkan 1.0 instance through the installed Vulkan loader.
- Enumerates every physical device exposed by the loader.
- Reports Vulkan device name/type, raw vendor and device IDs, raw driver-version bits, API version, memory-heap totals, and graphics/compute/transfer queue availability.
- Creates a logical device only when the caller explicitly selects an adapter ID returned by the inventory.
- Selects a graphics-capable queue family by capability and retains queue index zero.
- Creates a command pool for the selected queue family and records one-time transfer command buffers.
- Translates every API-neutral `GpuBufferUsage` value into Vulkan buffer creation flags.
- Selects memory types by required and preferred flags; device buffers prefer device-local memory while staging allocations require host-visible memory and prefer host-coherent memory.
- Creates buffers, queries memory requirements, allocates dedicated memory blocks, and binds allocations.
- Uploads through host-visible staging buffers, flushes non-coherent mapped memory, submits a buffer copy, publishes transfer writes to subsequent device accesses, and waits on a fence.
- Reads back through host-visible staging buffers, submits a source-to-staging copy, waits on a fence, invalidates non-coherent mapped memory, and returns an independent managed byte array.
- Serializes device operations under a lifetime lock. Submitted work is fence-completed before temporary staging resources are reclaimed or cancellation is reported.
- Tracks child buffers and destroys them before the command pool and logical device.
- Queries the selected physical device's optimal-tiling format features and exposes deterministic offscreen color-format selection through `VulkanGpuDevice.SelectOffscreenColorFormat()`. The selector requires color-attachment, transfer-destination, and transfer-source support, preferring `R8G8B8A8_UNORM` and falling back to `B8G8R8A8_UNORM`.
- Creates device-local 2D offscreen color images with color-attachment, transfer-destination, and transfer-source usage, binds dedicated device-local memory, and creates color image views. `VulkanOffscreenImage` is owned by its creating device and is destroyed in view → image → memory order.
- Tracks each offscreen image's last fence-completed layout and submits explicit, fenced transitions for `UNDEFINED → COLOR_ATTACHMENT_OPTIMAL`, `COLOR_ATTACHMENT_OPTIMAL → TRANSFER_SRC_OPTIMAL`, and the reverse transfer-source-to-color-attachment transition. The lavapipe harness exercises all three transitions and checks the published layout after each fence-completed submission; [Actions run 47492665184](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47492665184), job `145588714398`, passed.
- Clears an offscreen image through `vkCmdClearColorImage`, copies it into a host-visible staging buffer, and reads back pixel bytes after a transfer-to-host barrier and fence. The lavapipe harness verifies all 4,096 pixels in a 64×64 magenta image.
- Builds a graphics render pass, framebuffer, shader modules, and graphics pipeline; uploads the repository's `VisualizerWorkloadEncoder` position-only vertex/index arrays; issues one `vkCmdDrawIndexed`; fences the submission; and reads back the rendered image. The lavapipe harness verifies a red center pixel and opaque-black background corner.

**Implemented evidence level:** logical-device-created, native-buffer-allocated-and-bound, offscreen-image-allocated-and-bound, fenced transfer completion, and pixel-verified software-Vulkan rendering of one non-instanced indexed triangle. The latest exact development head `6161e182a5c3821fe7fe855ca2e13dbb1ad03e73` passed all five companion workflows: [Build and test #1702](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47557103125), [Capsule Clinic proof #550](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47557103205), [Observer presentation #780](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47557103159), [Sith Policy #488](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47557103127), and [Pages #138](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47557103513; build passed and deployment was skipped). The Vulkan job selected Mesa `llvmpipe (LLVM 20.1.2, 256 bits)` and reported `GPU_CLEAR_PIXEL_PROOF=64x64:MAGENTA:ALL_PIXELS_MATCH` and `INDEXED_DRAW_PIXEL_PROOF=64x64:CENTER_RED:CORNER_BLACK`. This is software-Vulkan correctness evidence, not physical-GPU performance evidence.

## Deliberate first-pass limits

- Each buffer has a dedicated allocation; memory pooling/suballocation is deferred until profiling justifies it.
- Transfers are synchronous from the caller's perspective and serialized. This prioritizes explicit lifetime correctness over throughput while the contract is established.
- The adapter uses the selected graphics queue for transfers. Dedicated transfer-queue selection and overlap are later optimizations.
- Upload/readback staging allocations are temporary and per operation. Persistent staging rings, batching, and timeline-semaphore scheduling are later optimizations.
- The CI transfer proof deliberately selects Mesa lavapipe and must be counted only as software-Vulkan correctness evidence, never physical-GPU performance evidence.
- Indexed instancing, instance-transform/color consumption, depth-tested rendering, compute-to-render, AnyApp host presentation, physical-GPU execution, and hardware benchmarking remain separate gates. The current draw proof is one non-instanced, position-only indexed triangle. The next increment must consume the existing 80-byte row-major instance records and issue one indexed instanced draw (not one draw per instance), using a non-symmetric transform and a non-zero `FirstInstance` range assertion.

## Use

Register `VulkanAdapterProvider` with `GpuSystemDetector` from the application composition root. Present returned adapter IDs for explicit selection, then call `VulkanGpuDevice.CreateAsync(adapterId)`. Keep this package optional; the API-neutral `Visualize.GPU` assembly does not reference Vulkan or Silk.NET.

## Evidence boundary

A returned adapter is **discovered**, not initialized. A successfully returned `VulkanGpuDevice` proves **logical-device-created**. A returned `IGpuBuffer` proves **native-buffer-allocated-and-bound**. Successful upload/readback proves a bounded transfer completed through the selected Vulkan queue and fence. It does not prove rendered pixels, host presentation, or physical-GPU performance. A named physical GPU/driver run is required before hardware claims.
