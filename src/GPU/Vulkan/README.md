# Visualize GPU Vulkan Adapter

This optional adapter package implements `IGpuAdapterProvider` using Silk.NET.Vulkan 2.23.0 and includes logical-device creation, dedicated native buffer allocation, and bounded staging transfers.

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
- Creates device-local 2D offscreen color images with color-attachment and transfer-source usage, binds dedicated device-local memory, and creates color image views. `VulkanOffscreenImage` is owned by its creating device and is destroyed in view → image → memory order.
- Tracks each offscreen image's last fence-completed layout and submits explicit, fenced transitions for `UNDEFINED → COLOR_ATTACHMENT_OPTIMAL`, `COLOR_ATTACHMENT_OPTIMAL → TRANSFER_SRC_OPTIMAL`, and the reverse transfer-source-to-color-attachment transition. The lavapipe harness exercises all three transitions and checks the published layout after each fence-completed submission; [Actions run 47492665184](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47492665184), job `145588714398`, passed.
- Clears an offscreen image through `vkCmdClearColorImage`, copies it into a host-visible staging buffer, and reads back tightly packed pixel bytes after a transfer-to-host barrier and fence. The lavapipe harness verifies all 4,096 pixels in a 64×64 magenta image. This proves software-Vulkan pixel readback for a clear operation, not an indexed draw.

**Implemented evidence level:** logical-device-created, native-buffer-allocated-and-bound, device-local offscreen-image-allocated-and-bound with image view, and transfer-submitted-and-fence-completed when upload/readback calls succeed. GitHub Actions run [47460214195](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47460214195), job `145483626244`, ran `samples/VulkanTransferProof` on Mesa 25.2.8 `llvmpipe` (LLVM 20.1.2) with .NET SDK 10.0.404. The harness reported successful software-device creation, native allocation, fenced uploads/readbacks, repeated range replacement, bounds, cancellation, and disposal. This is native software-Vulkan execution evidence, not physical-GPU performance evidence. The current harness also creates and disposes a 64×64 offscreen image on lavapipe. Image creation is not a rendered image: render-pass/pipeline creation, draw submission, image layout transitions, pixel readback, and pixel assertions remain unimplemented.

## Deliberate first-pass limits

- Each buffer has a dedicated allocation; memory pooling/suballocation is deferred until profiling justifies it.
- Transfers are synchronous from the caller's perspective and serialized. This prioritizes explicit lifetime correctness over throughput while the contract is established.
- The adapter uses the selected graphics queue for transfers. Dedicated transfer-queue selection and overlap are later optimizations.
- Upload/readback staging allocations are temporary and per operation. Persistent staging rings, batching, and timeline-semaphore scheduling are later optimizations.
- The CI transfer proof deliberately selects Mesa lavapipe and must be counted only as software-Vulkan correctness evidence, never physical-GPU performance evidence.
- Depth-image allocation, framebuffer/render-pass/pipeline creation, indexed rendering, compute-to-render, and host presentation remain separate gates. The current pixel proof is clear-only; it does not yet prove a graphics draw. Explicit color-image layout transitions are implemented in the Vulkan adapter but await the current CI proof. Offscreen color-image allocation and image-view creation are implemented, but do not yet prove rendering.

## Use

Register `VulkanAdapterProvider` with `GpuSystemDetector` from the application composition root. Present returned adapter IDs for explicit selection, then call `VulkanGpuDevice.CreateAsync(adapterId)`. Keep this package optional; the API-neutral `Visualize.GPU` assembly does not reference Vulkan or Silk.NET.

## Evidence boundary

A returned adapter is **discovered**, not initialized. A successfully returned `VulkanGpuDevice` proves **logical-device-created**. A returned `IGpuBuffer` proves **native-buffer-allocated-and-bound**. Successful upload/readback proves a bounded transfer completed through the selected Vulkan queue and fence. It does not prove rendered pixels, host presentation, or physical-GPU performance. A named physical GPU/driver run is required before hardware claims.
