# Visualize GPU Vulkan Adapter

This optional adapter package implements `IGpuAdapterProvider` using Silk.NET.Vulkan 2.23.0 and includes the first logical-device creation path.

## Current scope

- Creates a minimal Vulkan 1.0 instance through the installed Vulkan loader.
- Enumerates every physical device exposed by the loader.
- Reports Vulkan device name/type, raw vendor and device IDs, raw driver-version bits, API version, memory-heap totals, and graphics/compute/transfer queue availability.
- Creates a logical device only when the caller explicitly selects an adapter ID returned by the inventory.
- Selects a graphics-capable queue family by capability, then retrieves and retains queue index zero from that family.
- Translates all API-neutral `GpuBufferUsage` values into Vulkan buffer creation flags through the independently testable `VulkanBufferUsageMapper`.
- Reports the selected device identity through the API-neutral `GpuDeviceInfo` contract.
- Owns and disposes the logical device, instance, and Vulkan loader wrapper in a deterministic order.

The queue is retained but not submitted to. Buffer usage translation is now explicit and covered by deterministic tests, but **native buffer allocation is not yet implemented**. The device does not allocate GPU buffers, upload data, perform readback, render pixels, or present to a host surface. `IGpuDevice.ReadbackAsync` defines a bounded, API-neutral readback contract, but this adapter explicitly throws `NotSupportedException` until native transfer and synchronization are implemented. Calls to `CreateBufferAsync` and `UploadAsync` also fail explicitly rather than pretending to perform GPU work.

Vulkan's `driverVersion` is vendor-defined. It is preserved as a hexadecimal raw value rather than presented as a universally meaningful semantic version. Memory values are heap totals, not a promise of currently available memory or a memory budget.

## Use

Register `VulkanAdapterProvider` with `GpuSystemDetector` from the application composition root. Present the returned adapter IDs for explicit user/application selection, then call `VulkanGpuDevice.CreateAsync(adapterId)`. Keep this package optional; the API-neutral `Visualize.GPU` assembly does not reference Vulkan or Silk.NET.

## Evidence boundary

A returned adapter is **discovered**, not initialized. A successfully returned `VulkanGpuDevice` proves **logical-device-created** for that selected adapter. The usage mapper proves only deterministic flag translation. Neither state proves native buffer allocation, upload, GPU workload execution, pixel correctness, host presentation, or physical-GPU performance. A software Vulkan implementation may appear in the inventory and must not be counted as physical-GPU performance evidence.
