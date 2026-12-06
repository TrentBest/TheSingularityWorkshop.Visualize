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
- Adds `VulkanOffscreenDepthFormatSelector` as unit-tested format-policy groundwork: it prefers `D32_SFLOAT`, falls back to `D16_UNORM`, and requires `DEPTH_STENCIL_ATTACHMENT` optimal-tiling support. Its focused tests passed in [Actions run #1721](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624272468). This selector does not yet create a depth image/view or enable depth in the render pass/pipeline.
- Creates device-local 2D offscreen color images with color-attachment, transfer-destination, and transfer-source usage, binds dedicated device-local memory, and creates color image views. `VulkanOffscreenImage` is owned by its creating device and is destroyed in view → image → memory order.
- Tracks each offscreen image's last fence-completed layout and submits explicit, fenced transitions for `UNDEFINED → COLOR_ATTACHMENT_OPTIMAL`, `COLOR_ATTACHMENT_OPTIMAL → TRANSFER_SRC_OPTIMAL`, and the reverse transfer-source-to-color-attachment transition. The lavapipe harness exercises all three transitions and checks the published layout after each fence-completed submission; [Actions run 47492665184](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47492665184), job `145588714398`, passed.
- Clears an offscreen image through `vkCmdClearColorImage`, copies it into a host-visible staging buffer, and reads back pixel bytes after a transfer-to-host barrier and fence. The lavapipe harness verifies all 4,096 pixels in a 64×64 magenta image.
- Builds a graphics render pass, framebuffer, shader modules, and graphics pipeline; uploads the repository's `VisualizerWorkloadEncoder` position-only vertex/index arrays plus its existing 80-byte row-major instance records; binds vertex-rate and instance-rate streams; issues one `vkCmdDrawIndexed` with the encoded instance count; fences the submission; and reads back the rendered image. The updated lavapipe harness uses a non-zero `FirstInstance` source range, a deliberately non-symmetric transform, per-instance red/green tint, and asserts left-red, right-green, and opaque-black background pixels.

**Implemented and pixel-verified on software Vulkan:** the Vulkan renderer consumes the encoded 80-byte instance stream, binds it at instance rate, and submits one indexed-instanced draw. The fixture selects source instances with `FirstInstance=1` and `InstanceCount=2`, including a non-symmetric transform and independent colors. Actions run [47619631029](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47619631029), Vulkan job `145987543790`, passed on Mesa lavapipe and emitted `GPU_CLEAR_PIXEL_PROOF=64x64:MAGENTA:ALL_PIXELS_MATCH`, `INDEXED_INSTANCED_DRAW_PIXEL_PROOF=64x64:LEFT_RED:RIGHT_GREEN:CORNER_BLACK`, and `INSTANCE_RANGE_PROOF=FIRST_INSTANCE_1:COUNT_2:80_BYTE_ROW_MAJOR:ONE_DRAW`. All four jobs in that run passed: build/test, GUI.SVG package proof, Drone construction frame proof, and Vulkan software proof. This establishes deterministic software-Vulkan indexed-instancing and pixel readback, not physical-GPU performance evidence.

## Deliberate first-pass limits

- Each buffer has a dedicated allocation; memory pooling/suballocation is deferred until profiling justifies it.
- Transfers are synchronous from the caller's perspective and serialized. This prioritizes explicit lifetime correctness over throughput while the contract is established.
- The adapter uses the selected graphics queue for transfers. Dedicated transfer-queue selection and overlap are later optimizations.
- Upload/readback staging allocations are temporary and per operation. Persistent staging rings, batching, and timeline-semaphore scheduling are later optimizations.
- The CI transfer proof deliberately selects Mesa lavapipe and must be counted only as software-Vulkan correctness evidence, never physical-GPU performance evidence.
- Depth-tested rendering remains unimplemented: the new depth-format selector is groundwork only; depth image/view ownership, render-pass/framebuffer attachment, depth pipeline state, and overlapping-geometry pixel proof remain required. Compute-to-render, AnyApp host presentation, physical-GPU execution, and hardware benchmarking are also separate gates. Indexed-instancing is pixel-verified on Mesa lavapipe; it is not a physical-GPU or host-presentation claim.

## Use

Register `VulkanAdapterProvider` with `GpuSystemDetector` from the application composition root. Present returned adapter IDs for explicit selection, then call `VulkanGpuDevice.CreateAsync(adapterId)`. Keep this package optional; the API-neutral `Visualize.GPU` assembly does not reference Vulkan or Silk.NET.

## Evidence boundary

A returned adapter is **discovered**, not initialized. A successfully returned `VulkanGpuDevice` proves **logical-device-created**. A returned `IGpuBuffer` proves **native-buffer-allocated-and-bound**. Successful upload/readback proves a bounded transfer completed through the selected Vulkan queue and fence. It does not prove rendered pixels, host presentation, or physical-GPU performance. A named physical GPU/driver run is required before hardware claims.
