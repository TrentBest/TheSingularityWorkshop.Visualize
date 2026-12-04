# Native Vulkan GPU Proof — First Device-Backed Milestone

**Status (2026-12-04):** the first logical-device creation slice is implemented on `development`. The Vulkan adapter now creates a Vulkan 1.0 instance, enumerates physical devices, matches an explicitly selected inventory ID, selects a graphics-capable queue family, and creates a logical device. It now retrieves and retains the selected graphics queue handle, but does not yet submit commands, allocate buffers, upload data, render pixels, or establish hardware execution. The API-neutral bounded readback contract and descriptor validation are now defined; the Vulkan operation remains explicitly unsupported. The remaining milestones below are still implementation work.

This is the first implementation slice under [Visualize #2](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/2). It deliberately starts below the WPF surface boundary so native GPU execution can be proven without waiting for AnyApp's host integration.

## Ownership

- Visualize owns frame/resource semantics and the backend-neutral execution contract.
- Visualize.GPU owns device/resource lifetime, upload policy, command submission, synchronization, diagnostics, and backend adapters.
- The Vulkan adapter owns Vulkan handles, queues, memory selection, command pools/buffers, fences, and API-specific validation.
- AnyApp owns native host consent/policy and the eventual WPF surface bridge. It must not leak WPF/HWND/Vulkan handles into Visualize core.
- Renderer owns observer-relative representation, horizon cadence, and invalidation decisions.
- The OS and vendor driver remain responsible for hardware initialization and kernel-level execution.

## Milestone 1 — actual Vulkan device and buffer execution

1. Reuse `VulkanAdapterProvider` for physical-device inventory; do not duplicate discovery.
2. Add explicit device creation for a caller-selected enumerated adapter. Select queue families by required capabilities, not enumeration order.
3. Report device-created state separately from discovered state, including selected queue-family/capabilities and actionable initialization failures. **Current slice:** explicit adapter matching, graphics-family selection, logical-device creation, and graphics queue retrieval/retention are present; queue submission is not yet implemented.
4. Implement `IGpuDevice` and `IGpuBuffer` in the optional Vulkan adapter. Validate descriptors and usage flags before allocation.
5. Implement bounded contiguous upload through a host-visible staging/mapped allocation and the required Vulkan transfer/synchronization path. Do not assume device-local memory is host-mappable.
6. **Contract now present:** `IGpuDevice.ReadbackAsync` returns a caller-owned byte-array snapshot for an explicit bounded range. `GpuBufferDescriptor.ValidateReadbackRange` requires `TransferSource`, checks overflow-safe bounds, and rejects lengths above `int.MaxValue`. The Vulkan adapter still throws `NotSupportedException`; native transfer, completion, and byte verification remain unimplemented. Add deterministic readback/verification of uploaded bytes, repeated upload, range rejection, disposal, and in-flight lifetime tests.
7. Run on at least one named physical GPU and preserve device, driver, API, runtime, source SHA, and raw verification output. A software Vulkan device is correctness evidence only and must be labelled as such.

## Host-owned Vulkan context (MyVR / OpenXR follow-on)

The standalone owned-device path must remain independent of host integration. MyVR's OpenXR runtime creates the Vulkan instance, physical device, logical device, and graphics queue through its Vulkan enable2 initialization. Visualize must therefore add a separate borrowed-context mode for MyVR: accept trusted host-owned handles and queue identity, create only Visualize-owned child resources, and never destroy or replace host-owned instance/device/queue handles. Queue submission, synchronization, and image-layout transitions need an explicit contract. MyVR retains ownership of OpenXR frame pacing, swapchain acquire/wait/release, projection views, and `xrEndFrame`; Visualize must not advance or block that lifecycle. Offscreen pixel proof does not close this integration gate.

## Milestone 2 — GPU-owned pixels

1. Create an offscreen color target and required depth resource.
2. Upload the existing Visualize indexed geometry/material/instance workload without regenerating per-object CPU wrappers.
3. Render a deterministic indexed scene into the GPU-owned target.
4. Copy the target to a readback buffer and assert known pixel regions; preserve a PNG/raw readback and metadata artifact.
5. Add compute-to-render only after the graphics baseline works: a deterministic compute result must be consumed by a render pass in the same frame and verified by readback.

Offscreen pixel correctness proves GPU rendering, not WPF presentation. Do not conflate these gates.

## Milestone 3 — AnyApp host surface

AnyApp supplies an opt-in host-owned surface bridge for its existing WPF window. The host retains ownership of the dispatcher, window, DPI, visibility, resize, and shutdown. Visualize receives only a narrow surface/lifecycle contract; native handles stay inside the adapter boundary. Device loss, surface recreation, and clean shutdown must be tested before the path is called host-integrated.

The surface bridge is a graphics/presentation capability and permission decision distinct from AnyApp's general-purpose GPU-compute permission. A browser page must never obtain native GPU handles through this path.

## Array-first and Event-Horizon workload

Use the existing deterministic dataset generator and its hash-verified vertex/index/instance arrays. The eventual comparison must include:

- indexed and instanced draws at 1k, 10k, and 50k populations where hardware permits;
- near-cohort changes while far-cohort resources remain resident;
- Renderer decision traces, with trace-driven refreshes distinguished from live Renderer execution;
- resource revision changes and targeted invalidation;
- retained distant output reuse, with observer translation/rotation and disocclusion correctness treated explicitly.

The Vulkan adapter must not invent Renderer policy or turn each instance into an independent submission.

## Measurements and evidence labels

Record cold initialization, CPU preparation, bytes encoded, bytes submitted, physical transfer only where observable, resource creations/reuse, command submission, GPU timestamps when supported, readback, frame intervals, allocations, memory, and p50/p95/p99. Include adapter/device/driver/API, OS, build configuration, resolution, present mode where applicable, source SHA, workload seed, and dataset hashes.

Use these evidence labels consistently:

- **discovered** — API enumerated an adapter;
- **device-created** — a logical device was created for the explicitly selected adapter and its selected graphics queue was retrieved;
- **GPU-executed** — commands actually ran on the selected device;
- **pixel-verified** — GPU-produced image readback matched deterministic expectations;
- **host-presented** — pixels were presented through the actual AnyApp surface;
- **hardware-benchmarked** — repeatable measurements exist on named physical hardware.

Build success, fake providers, and software adapters must never be promoted to physical-hardware evidence.

## Guardrails

- Keep the implementation opt-in and isolated in `TheSingularityWorkshop.Visualize.GPU.Vulkan`.
- Keep Vulkan/Silk.NET types out of Visualize core, Renderer, FSM_API, and AnyApp's portable contracts.
- Do not add a mandatory CUDA dependency or choose a vendor-specific path by vendor name.
- Keep CPU/SVG as deterministic reference/fallback.
- No NuGet publication, release, merge, deployment, master edits, or branch deletion is part of this milestone.
