# Visualize GPU Vulkan Adapter

This optional adapter package implements `IGpuAdapterProvider` using Silk.NET.Vulkan 2.23.0 and includes explicit logical-device creation, dedicated native buffer allocation, bounded staging transfers, offscreen color/depth image management, and software-Vulkan indexed-instanced depth-tested pixel proofs.

## Current scope

- Creates a minimal Vulkan 1.0 instance through the installed Vulkan loader.
- Enumerates every physical device exposed by the loader.
- Reports Vulkan device name/type, raw vendor and device IDs, raw driver-version bits, API version, memory-heap totals, and graphics/compute/transfer queue availability.
- Creates a logical device only when the caller explicitly selects an adapter ID returned by the inventory.
- `VulkanGpuDevice.CreateAsync()` selects a graphics-capable queue family; `CreateGraphicsComputeAsync()` explicitly requires one family with both graphics and compute capabilities. `VulkanQueueFamilySelector` checks the complete requested flag set deterministically, and the device exposes `SelectedQueueCapabilities` / `SupportsCompute`.
- `RenderIndexedWithComputeAsync()` now creates a compute shader module/pipeline and storage-buffer descriptor set, dispatches against the existing 80-byte instance buffer, records a same-queue compute-shader-write → vertex-attribute-read buffer dependency, then binds that same buffer as the graphics instance stream. The first sample shader changes the first instance tint to magenta. This implementation is present in source, but its exact-head compile/dispatch/pixel proof is pending [Build and test #1808](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723065378); do not count compute-to-render as verified until the lavapipe pixel assertion passes.
- Creates a command pool for the selected queue family and records one-time transfer command buffers.
- Translates every API-neutral `GpuBufferUsage` value into Vulkan buffer creation flags.
- Selects memory types by required and preferred flags; device buffers prefer device-local memory while staging allocations require host-visible memory and prefer host-coherent memory.
- Creates buffers, queries memory requirements, allocates dedicated memory blocks, and binds allocations.
- Uploads through host-visible staging buffers, flushes non-coherent mapped memory, submits a buffer copy, publishes transfer writes to subsequent device accesses, and waits on a fence.
- Reads back through host-visible staging buffers, submits a source-to-staging copy, waits on a fence, invalidates non-coherent mapped memory, and returns an independent managed byte array.
- Serializes device operations under a lifetime lock. Submitted work is fence-completed before temporary staging resources are reclaimed or cancellation is reported.
- Tracks child buffers and destroys them before the command pool and logical device.
- Queries the selected physical device's optimal-tiling format features and exposes deterministic offscreen color-format selection through `VulkanGpuDevice.SelectOffscreenColorFormat()`. The selector requires color-attachment, transfer-destination, and transfer-source support, preferring `R8G8B8A8_UNORM` and falling back to `B8G8R8A8_UNORM`.
- Adds `VulkanOffscreenDepthFormatSelector`: it prefers `D32_SFLOAT`, falls back to `D16_UNORM`, and requires `DEPTH_STENCIL_ATTACHMENT` optimal-tiling support. Focused selector tests passed in [Actions run #1721](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624272468).
- Creates device-local 2D offscreen color and depth images, binds dedicated device-local memory, and creates color/depth image views. `VulkanOffscreenImage` owns both attachments; disposal destroys each view before its image and allocation.
- Tracks each offscreen image's last fence-completed layout and submits explicit, fenced transitions for `UNDEFINED → COLOR_ATTACHMENT_OPTIMAL`, `COLOR_ATTACHMENT_OPTIMAL → TRANSFER_SRC_OPTIMAL`, and the reverse transfer-source-to-color-attachment transition. The lavapipe harness exercises all three transitions and checks the published layout after each fence-completed submission; [Actions run 47492665184](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47492665184), job `145588714398`, passed.
- Clears an offscreen image through `vkCmdClearColorImage`, copies it into a host-visible staging buffer, and reads back pixel bytes after a transfer-to-host barrier and fence. The lavapipe harness verifies all 4,096 pixels in a 64×64 magenta image.
- Builds a two-attachment color/depth render pass and framebuffer, shader modules, and a depth-tested graphics pipeline (`LESS`, depth writes enabled); uploads the repository's `VisualizerWorkloadEncoder` position-only vertex/index arrays plus its existing 80-byte row-major instance records; binds vertex-rate and instance-rate streams; issues one `vkCmdDrawIndexed` with the encoded instance count; fences the submission; and reads back the rendered image. The updated lavapipe harness uses a non-zero `FirstInstance` source range, a deliberately non-symmetric transform, per-instance red/green tint, and asserts left-red, right-green, and opaque-black background pixels.

**Implemented and pixel-verified on software Vulkan:** the Vulkan renderer consumes the encoded 80-byte instance stream, binds it at instance rate, and submits one indexed-instanced draw. The fixture selects source instances with `FirstInstance=1` and `InstanceCount=3`: a red near surface, a green translated instance, and a blue far surface. A sentinel at source index zero verifies that the encoder excludes the unrequested range. The deliberately non-symmetric red transform checks matrix convention. The follow-up depth proof submits the overlapping near/far pair in both orders and requires the nearer red surface to win. Actions run [47624684832](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832), Vulkan job `146003369827`, passed on Mesa lavapipe and emitted `DEPTH_TEST_PIXEL_PROOF=64x64:NEAR_RED_OCCLUDES_FAR_BLUE:ORDER_INDEPENDENT` alongside the indexed-instancing and clear-pixel markers. This establishes deterministic software-Vulkan indexed-instancing, depth occlusion, and pixel readback—not physical-GPU performance evidence.

## Borrowed host-owned Vulkan context

`VulkanGpuDevice.CreateBorrowedAsync(VulkanBorrowedDeviceContext)` wraps an already-created Vulkan context for hosts such as MyVR's OpenXR Android adapter. The descriptor supplies the Vulkan dispatch object, instance, physical device, logical device, graphics queue, queue-family index, queue index, and a host-owned `QueueSynchronization` gate.

The factory validates non-zero handles, confirms the selected family supports graphics, and verifies that the supplied queue matches the device queue at the declared family/index. The host-owned synchronization gate must be shared by every application component that submits work to this same `VkQueue`; Visualize locks that exact object around each `vkQueueSubmit`. A Visualize-private lock alone cannot satisfy Vulkan's external-synchronization requirement when the queue is shared.

Ownership is deliberately split:

- The host retains ownership of the Vulkan dispatch object, instance, physical device, logical device, and graphics queue. The host must keep them alive until the borrowed Visualize device and all its children are disposed.
- Visualize creates and owns its command pool, buffers, images, and other child resources.
- Disposing the borrowed wrapper destroys only Visualize-owned children and its command pool. It does not call device-idle on or destroy the host's logical device, instance, or dispatch object. Visualize's current operations complete their own queue submissions with fences before returning.
- On an exceptional fence-wait failure after submission, Visualize does not issue a device-wide idle wait against a borrowed device; host-owned device-loss/recovery coordination remains the host's responsibility.
- The standalone `CreateAsync` / `CreateGraphicsComputeAsync` factories remain the owned-device path.

This is only the borrowed-device foundation. It does **not** yet import OpenXR swapchain images, define cross-owner image-layout transitions/semaphore handoff, render a Visualize frame into an external target, or provide per-eye presentation completion. MyVR continues to own OpenXR frame pacing, swapchain acquire/wait/release, projection layers, and session teardown. No Quest rendering claim follows from this factory alone.

## Deliberate first-pass limits

- Each buffer has a dedicated allocation; memory pooling/suballocation is deferred until profiling justifies it.
- Transfers are synchronous from the caller's perspective and serialized. This prioritizes explicit lifetime correctness over throughput while the contract is established.
- The adapter uses the selected graphics queue for transfers. Dedicated transfer-queue selection and overlap are later optimizations.
- Upload/readback staging allocations are temporary and per operation. Persistent staging rings, batching, and timeline-semaphore scheduling are later optimizations.
- The CI transfer proof deliberately selects Mesa lavapipe and must be counted only as software-Vulkan correctness evidence, never physical-GPU performance evidence.
- Depth-tested indexed-instancing is pixel-verified on Mesa lavapipe. Same-queue compute-to-render is now implemented in source but awaits exact-head CI proof; AnyApp host presentation, physical-GPU execution, and hardware benchmarking remain separate gates. No physical-GPU or host-presentation claim is made.

## Use

Register `VulkanAdapterProvider` with `GpuSystemDetector` from the application composition root. Present returned adapter IDs for explicit selection, then call `VulkanGpuDevice.CreateAsync(adapterId)`. Keep this package optional; the API-neutral `Visualize.GPU` assembly does not reference Vulkan or Silk.NET.

## Evidence boundary

A returned adapter is **discovered**, not initialized. A successfully returned `VulkanGpuDevice` proves **logical-device-created**. A returned `IGpuBuffer` proves **native-buffer-allocated-and-bound**. Successful upload/readback proves a bounded transfer completed through the selected Vulkan queue and fence. It does not prove rendered pixels, host presentation, or physical-GPU performance. A named physical GPU/driver run is required before hardware claims.


**Depth-tested pixel proof (2026-12-06):** [Actions run #1728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624684832), Vulkan job `146003369827`, passed on Mesa lavapipe. The harness submits overlapping near-red and far-blue triangles in both instance orders and emits `DEPTH_TEST_PIXEL_PROOF=64x64:NEAR_RED_OCCLUDES_FAR_BLUE:ORDER_INDEPENDENT`. All four jobs in the run passed. This is software-Vulkan correctness evidence only.

## OpenXR runtime-owned image boundary

The next integration step is specified in [OpenXR Vulkan External Swapchain Image Contract](../../../docs/OPENXR_VULKAN_EXTERNAL_IMAGE_CONTRACT.md). This is a design contract, not an implementation claim. It preserves MyVR ownership of OpenXR session/swapchain/frame lifecycle and runtime-provided `VkImage` handles; Visualize may own only its wrapper objects. External image rendering remains unimplemented until the documented lifetime, queue synchronization, image-layout, completion-fence, recreation, and failure gates pass.

### First descriptor implementation (not yet a render path)

`VulkanBorrowedImageTarget` is now present in the Vulkan adapter as a non-owning description of one runtime-owned image. It carries the native image handle, exact format/extent, aspect and mip/layer range, swapchain-generation identity, image index, opaque acquisition-lease token, graphics queue-family index, and declared runtime layout. Its pure validation rejects invalid descriptor facts before native Vulkan calls, and `ValidateFor` checks queue-family agreement with the borrowed device context.

The acquisition-lease token is intentionally opaque: descriptor validation alone does not prove that the image is currently acquired and successfully waited. MyVR must validate that live lease state immediately before use. The descriptor does not create an image view or framebuffer, submit rendering, transition layouts, or destroy/free the runtime image. Those operations remain future implementation gates. Focused descriptor tests are running in the exact-head Actions validation for the current `development` commit.
