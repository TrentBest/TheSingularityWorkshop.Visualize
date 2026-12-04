# Visualize GPU Vulkan Adapter

This optional adapter package implements `IGpuAdapterProvider` using Silk.NET.Vulkan 2.23.0 and includes logical-device creation plus dedicated native buffer allocation.

## Current scope

- Creates a minimal Vulkan 1.0 instance through the installed Vulkan loader.
- Enumerates every physical device exposed by the loader.
- Reports Vulkan device name/type, raw vendor and device IDs, raw driver-version bits, API version, memory-heap totals, and graphics/compute/transfer queue availability.
- Creates a logical device only when the caller explicitly selects an adapter ID returned by the inventory.
- Selects a graphics-capable queue family by capability, then retrieves and retains queue index zero from that family.
- Translates all API-neutral `GpuBufferUsage` values into Vulkan buffer creation flags through the independently testable `VulkanBufferUsageMapper`.
- Selects a compatible Vulkan memory type from the selected physical device's memory properties, preferring device-local memory without requiring it.
- Creates a Vulkan buffer, queries its memory requirements, allocates a dedicated memory block, and binds the allocation.
- Tracks child buffers under the device lifetime lock; disposing a buffer releases its buffer and memory, while disposing the device first waits idle and destroys every remaining child allocation before destroying the logical device.
- Reports the selected device identity through the API-neutral `GpuDeviceInfo` contract.
- Owns and disposes the logical device, instance, and Vulkan loader wrapper in a deterministic order.

**Native buffer allocation is now implemented.** Upload, readback, command submission, rendering, pixel verification, and host presentation are not implemented. `IGpuDevice.ReadbackAsync` defines a bounded, API-neutral readback contract, but this adapter explicitly throws `NotSupportedException` until staging, transfer submission, and synchronization are implemented. `UploadAsync` also fails explicitly. Buffer allocation alone is not evidence that data has been transferred or that a GPU workload has executed.

Vulkan's `driverVersion` is vendor-defined. It is preserved as a hexadecimal raw value rather than presented as a universally meaningful semantic version. Memory values are heap totals, not a promise of currently available memory or a memory budget.

## Use

Register `VulkanAdapterProvider` with `GpuSystemDetector` from the application composition root. Present the returned adapter IDs for explicit user/application selection, then call `VulkanGpuDevice.CreateAsync(adapterId)`. Keep this package optional; the API-neutral `Visualize.GPU` assembly does not reference Vulkan or Silk.NET.

## Evidence boundary

A returned adapter is **discovered**, not initialized. A successfully returned `VulkanGpuDevice` proves **logical-device-created** for that selected adapter. A successfully returned `IGpuBuffer` proves **native-buffer-allocated-and-bound** for that device. It does not prove upload, GPU workload execution, pixel correctness, host presentation, or physical-GPU performance. A software Vulkan implementation may appear in the inventory and must not be counted as physical-GPU performance evidence.
