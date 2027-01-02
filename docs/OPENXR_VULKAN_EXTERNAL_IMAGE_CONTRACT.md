# OpenXR Vulkan External Swapchain Image Contract

**Status (2027-01-01):** borrowed Vulkan drawing and MyVR's two-eye projection submission are source-integrated. Visualize's exact-head build/test passed 318/318 tests plus GUI/SVG, Vulkan software-transfer, and Drone Construction proofs; Observer and Capsule Clinic proofs passed. MyVR's exact-head CI passed and produced a signed ARM64 Quest APK. Physical Quest 2 pixel confirmation remains outstanding. The smoke triangle is a pipeline diagnostic, not the canonical Workshop or Foundry scene.

## Purpose

Visualize borrows the OpenXR-negotiated Vulkan device and host-shared queue synchronization gate. MyVR creates the OpenXR session and runtime-owned swapchains, maintains per-eye acquisition leases, invokes Visualize for each waited color image, and owns projection-layer submission. Visualize creates only its own image views, generation-scoped depth attachments, pipelines, buffers, framebuffers, command resources, and fences; it never takes ownership of the runtime color image or OpenXR lifecycle.

The ownership boundary is:

- **MyVR / OpenXR host:** creates and destroys the session and swapchains; enumerates runtime images; performs frame pacing, view location, image acquire/wait/release, projection-layer construction/submission, and session-loss/recreation handling.
- **Visualize Vulkan adapter:** borrows the negotiated Vulkan device/queue and a currently usable image handle; creates and destroys only its own image views, framebuffers, transient command resources, and other wrapper resources; records/submits rendering and proves GPU completion.
- **Renderer:** selects observer-relative representation and work. It does not own the OpenXR swapchain or graphics API handles.
- **MyVR.Core:** remains graphics-SDK-free. Vulkan/OpenXR handles stay in the Android/native host and Visualize GPU adapter.

## Normative frame sequence

For each swapchain image index, the host must preserve OpenXR's order:

1. `xrAcquireSwapchainImage` obtains an image index. Acquisition alone does not make the image writable.
2. `xrWaitSwapchainImage` must succeed before Visualize submits commands that write the image. A timeout is not a successful wait; retry the same acquired image according to OpenXR rules.
3. The host resolves the enumerated `VkImage` for that exact swapchain generation and index, then lends it to Visualize for the bounded render operation.
4. Visualize submits all commands that reference the image on the Vulkan queue specified by the OpenXR graphics binding. The first implementation waits for its submission fence before returning success.
5. Visualize preserves the runtime-required image layout and queue ownership before reporting completion. The current Vulkan 2 path renders with `ColorAttachmentOptimal` as both the render-pass initial and final color layout; no ownership transfer is performed.
6. Core OpenXR requires the host to release after it is done submitting commands that reference the image. Visualize v1 deliberately uses the stricter rule of waiting for its completion fence before returning success, so MyVR releases only after GPU completion. This conservative first implementation avoids an unproven asynchronous handoff; it is not a claim that core OpenXR universally requires a CPU fence wait before every release.
7. MyVR prepares the projection view(s) from the released image(s), submits the layer through `xrEndFrame`, and retains all session/frame authority.

The core OpenXR rendering specification explicitly requires acquire before building command buffers that reference a swapchain image, a successful wait before writing, and release after the application is done submitting commands that reference the image. It separately requires all such submitted commands to have completed before destroying the swapchain. Visualize v1 intentionally waits for completion before release as a conservative first contract. See the [OpenXR rendering specification, Swapchain Image Management](https://github.com/KhronosGroup/OpenXR-Docs/blob/main/specification/sources/chapters/rendering.adoc).

## Borrowed external-image descriptor

The Vulkan-only adapter boundary should accept an immutable descriptor with these facts:

- non-null `VkImage` supplied by the host;
- exact Vulkan format and extent reported for the OpenXR swapchain;
- aspect mask and the mip/layer range the render target will use;
- the image creation usage flags copied from the host's actual `VkImageCreateInfo`; Visualize cannot query usage from an external image handle;
- swapchain-generation identity and image index, supplied as opaque host values;
- the graphics queue family/index matching the queue in `XrGraphicsBindingVulkanKHR` / `XrGraphicsBindingVulkan2KHR`;
- a host-owned queue synchronization gate shared with every component that submits to that same `VkQueue`;
- an explicit, validated runtime image-state contract for the current acquire/wait lease.

The descriptor is not a `VkImage` owner, swapchain owner, memory allocation, or long-lived promise that the handle remains valid after the current swapchain generation ends. Do not place these Vulkan types in Visualize core, Renderer, or MyVR.Core.

## Ownership and lifetime

| Resource | Owner | Visualize behavior |
|---|---|---|
| OpenXR instance/session/swapchain | MyVR host / runtime | Never create or destroy |
| Enumerated `VkImage` and backing memory | OpenXR runtime | Borrow only; never free, bind, or destroy |
| Vulkan instance/device/queue/dispatch | MyVR host | Borrow through `VulkanBorrowedDeviceContext` |
| Shared queue synchronization gate | MyVR host | Acquire for every queue submission |
| `VkImageView`, framebuffer, render pass/pipeline, command buffers, fences | Visualize adapter | May create and destroy its own objects |
| Swapchain generation and acquired-image lease | MyVR host | Treat as invalid after release/recreation/teardown |

Visualize-owned wrappers must not outlive the host image generation. Before MyVR destroys/recreates a swapchain, it must stop new Visualize work, ensure all image-referencing GPU work has completed, and ask Visualize to dispose image views/framebuffers for that generation. Visualize must never call `vkDestroyImage` for a runtime-provided image.

A cached view is keyed by the host's swapchain-generation identity plus image index and subresource description. Reusing an image index from a later generation must not reuse the old view. A stale, released, unacquired, or not-yet-waited lease is rejected before command submission.

## Layout, queue ownership, and synchronization

- Direct rendering is permitted only when the host can establish the runtime-required layout and queue-ownership rules for the negotiated OpenXR Vulkan binding. Do not guess an initial layout.
- For a session created with the Vulkan 2 graphics binding supplied by `XR_KHR_vulkan_enable2`, the ratified `XR_KHR_vulkan_enable` Vulkan swapchain-image contract guarantees that a successfully waited color image is compatible with `VK_IMAGE_LAYOUT_COLOR_ATTACHMENT_OPTIMAL` and owned by the graphics-binding queue; on release the runtime expects that compatible layout and queue ownership. The application is responsible for preserving that state. See the [Khronos OpenXR 1.1 specification, Vulkan swapchain image layout](https://registry.khronos.org/OpenXR/specs/1.1-khr/html/xrspec.html#vulkan-swapchain-image-layout).
- Visualize's first external-target path uses the same queue family and queue supplied by the OpenXR graphics binding. It does not transfer image ownership to another queue.
- Every host and Visualize `vkQueueSubmit` against the borrowed queue uses the same host-owned synchronization gate. The existing borrowed-device lock contract remains mandatory.
- GPU ordering is not established merely by a CPU lock. The v1 path waits for a Visualize-owned fence proving all image-referencing commands completed before it returns the image to MyVR. No asynchronous release shortcut is allowed.
- The render path must finish in the layout and queue ownership required by the runtime. A render pass that ends in transfer-source layout for offscreen readback cannot be reused unchanged for an OpenXR target.
- If the runtime does not provide a verifiable compatible image-state contract, if queue identity differs, or if required usage/format features are absent, fail closed and submit no projection layer.

## Resize, recreation, cancellation, and loss

- A swapchain recreation creates a new host generation. All Visualize wrappers for the old generation are retired only after GPU completion.
- Cancellation before submission may abandon the Visualize operation; cancellation after submission must still wait/reconcile the fence before any borrowed target or child resource is released.
- If a render operation fails after acquisition, MyVR still owns the obligation to complete the OpenXR image lifecycle safely. It must release only after the image has been successfully waited and all referencing graphics work is complete; otherwise it follows the runtime/session-loss cleanup path.
- Session stopping, session loss, device loss, Android pause/resume, and swapchain destruction remain host lifecycle decisions. Visualize reports failure/completion; it does not call OpenXR.
- No target descriptor, view, framebuffer, or cached image handle may be used after its generation is invalidated.

## Implemented v1 borrowed-target and MyVR projection path

The public API lives only in `TheSingularityWorkshop.Visualize.GPU.Vulkan`; it does not leak Vulkan handles into Renderer or MyVR.Core.

`IVulkanBorrowedImageLease` is implemented and owned by the host. Its `IsUsableFor(generation, imageIndex)` method must return true only while that exact image is currently acquired, successfully waited, and unreleased; Visualize calls it during descriptor validation immediately before any future native use. A false result rejects the descriptor. This is a host assertion boundary, not an OpenXR call or a substitute for the host's serialized frame lifecycle. The adapter should expose a render result that distinguishes submission, GPU completion, and failure. For v1, successful return means the completion fence has signaled and the target is safe for MyVR to release. Do not make the API look like an owned `VulkanOffscreenImage`.

The host-owned `IVulkanBorrowedImageLease`, descriptor validation, and `VulkanGpuDevice.CreateBorrowedImageView` are implemented. The returned `VulkanBorrowedImageView` owns only the `VkImageView`; disposing it never destroys or frees the runtime `VkImage`. The descriptor carries `DeclaredUsage`, a host assertion copied from the actual image-creation usage flags. Color-target validation fails closed unless `ColorAttachmentBit` is declared, and view creation independently checks optimal-tiling color-attachment format support.

`VulkanGpuDevice.CreateBorrowedDepthAttachment` allocates a Visualize-owned, device-local depth image and view matched to one borrowed color image's extent, array-layer count, swapchain-generation identity, and image index. Repeated requests for the same generation/index reuse the existing attachment; mismatched metadata is rejected. `DisposeBorrowedDepthAttachments(generation)` provides explicit generation retirement.

`VulkanGpuDevice.RenderBorrowedAsync` builds the single indexed graphics path against the borrowed color view plus its paired Visualize-owned depth view. `RenderBorrowedFrameAsync` accepts the existing packed `VisualizerFrameWorkload` and submits every ordered draw range through one borrowed-target render pass, reusing the same resource planner/workload encoder as the offscreen frame path. Both methods currently accept one framebuffer layer per call (array-layer multiview is not enabled), preserve `ColorAttachmentOptimal`, revalidate the exact acquisition lease immediately before queue submission, submit through the host-provided queue synchronization gate, and wait for a Visualize-owned fence before returning `VulkanBorrowedRenderCompletion`. The runtime color image is never destroyed or freed by Visualize.

The device-scoped rendering cache reuses graphics pipeline/render-pass/layout resources by shader fingerprint, attachment formats, and framebuffer extent. A bounded cache reuses small immutable vertex/index/instance buffers; compute-written instance buffers and larger buffers remain per-submission resources. Cache entries are retired with the borrowed device wrapper after frame completion.

MyVR now source-references the Visualize Vulkan adapter. Its Quest host creates generation/index-specific leases and borrowed targets for both eyes, uses a shared world-space smoke triangle with per-eye located views/FOVs, waits for both Visualize completions, releases both images, and submits a two-view OpenXR projection layer. MyVR retains session, swapchain, frame pacing, and projection authority. The Android workflow checks out Visualize/FSM_API/MicroBundleDomain source, compiles the existing Visualize triangle shaders into APK assets, and verifies those assets plus the ARM64 OpenXR loader in the APK.

**Still unverified:** exact-head Visualize build/test and MyVR Android APK workflows are pending; no external-image software/device pixel proof or physical Quest 2 pixel confirmation has been claimed. Renderer-produced production workload integration, canonical Experience identity/Moniker presentation, visible hand rendering, and the ConstructorBots Foundry interaction loop remain future gates. The smoke triangle is a temporary pipeline diagnostic only.

## Acceptance gates

1. **Descriptor validation — implemented:** reject null handles, zero extents, invalid subresource ranges, missing generation/lease, absent declared color-attachment usage, wrong queue family, and stale/released leases before native submission. Image-view creation also rejects formats without optimal-tiling color-attachment support.
2. **Runtime image ownership — source-integrated:** Visualize creates/destroys image views only; it never destroys or frees the runtime `VkImage`. A focused native ownership proof is still desirable.
3. **External-image software/device pixel proof — pending:** render into a host-created external image, verify pixels, prove the external image is never destroyed, and prove completion-fence ordering before host release.
4. **Queue synchronization — source-integrated:** MyVR supplies the shared gate and Visualize routes queue submissions through it. Add a direct regression test proving every borrowed-path submission uses the exact host gate.
5. **Generation retirement — source-integrated:** MyVR retires Visualize depth attachments and views before destroying each OpenXR swapchain. Add/retain a focused lifecycle test proving no old-generation wrapper survives recreation.
6. **Runtime layout and queue ownership — source-integrated:** the Vulkan 2 binding path waits before drawing and preserves `ColorAttachmentOptimal` on the binding queue. Physical runtime validation remains pending.
7. **Stereo frame lifecycle — source-integrated:** MyVR requires both eyes acquired, waited, rendered, fence-completed, and released before preparing the projection layer. MyVR.Core frame-guard tests cover the state transitions.
8. **Exact-head CI and APK packaging — passed:** Visualize build/test passed 318/318 tests plus its GUI/SVG, Vulkan software-transfer, and Drone Construction proofs; Observer and Capsule Clinic proofs passed. MyVR's exact-head CI passed 114/114 tests and its signed ARM64 APK verified both shaders and the ARM64 OpenXR loader.
9. **Physical Quest 2 pixels — pending:** install the resulting APK, confirm the stereo smoke triangle is visible, and confirm it remains anchored in world space while the user moves their head.

## Explicit non-claims

The source now includes a complete two-eye frame submission path and a signed ARM64 APK has been built, but that is not a physical Quest rendering claim. No external-image software pixel proof or physical Quest 2 pixel observation is recorded yet. The smoke triangle is not a Workshop Experience, a Foundry scene, a Renderer-produced production workload, or a visible-hand interaction demo. Canonical Experience identity/Moniker resolution and the ConstructorBots machine-dispatch loop remain unimplemented.


## Historical development verification checkpoints (superseded by the 2027-01-01 status above)

The following entries preserve prior verification snapshots. Statements that rendering or MyVR integration was still unimplemented describe those historical commits, not the current source tree.

## Development verification checkpoint — 2026-12-24

The following CI proofs passed on development commit `8b8acdd4c2b2fc0825a1761aa7de6fced2257ef7`:

- [Visualize build and test](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/51493403511).
- [Observer-driven Renderer-to-Visualize presentation proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/51493403517).
- [Capsule Clinic Renderer-to-Visualize proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/51493403564).

These results validate the current Visualize build and the named observer/presentation and capsule-clinic paths. They do **not** satisfy the external-image acceptance gates above and do not change any explicit non-claims. The branch-policy workflow remains red because the repository currently has four branches rather than exactly `development` and `master`; no branch was modified as part of this checkpoint.


## Development verification checkpoint — 2026-12-26

The borrowed-image descriptor/validation slice is deployed from development commit `732a561158fb610f65109e8ada52c9d81032693b`.

- [Build and test](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/51715218452) passed, including the Vulkan software transfer/pixel proof, GUI SVG package proof, and drone construction frame proof.
- [Pages deployment](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/51715218727) passed. The deployed visitor experiences are linked from the [Visualize Pages site](https://trentbest.github.io/TheSingularityWorkshop.Visualize/).
- [Capsule Clinic Renderer-to-Visualize proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/51715218501) and [observer-driven presentation proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/51715218509) passed.
- Sith Policy remains red because the repository has four branches (`architecture/visualize-microbundle-delivery`, `development`, `experience/visualize-cinematic-arrival`, and `master`) rather than exactly two. No branch was changed.

The latest source inspection confirms that `RenderIndexedCoreAsync` still accepts only `VulkanOffscreenImage`, binds its owned color/depth views, transitions the color image to transfer-source, and performs readback. The borrowed descriptor and view are not yet connected to this renderer. The next implementation must separate the color attachment contract from depth-resource ownership and the optional offscreen readback step. The external target must remain in the runtime-compatible layout, and any submitted work must be fence-complete before the host releases its lease.

This checkpoint changes no implementation claims: external swapchain rendering, generation-scoped framebuffer/depth retirement, runtime layout/queue ownership handoff, MyVR projection-layer submission, and Quest 2 readiness remain unimplemented.


## Development verification checkpoint — 2026-12-26 (lease lifetime)

The borrowed-image lease lifetime hardening is committed on `development` at `4e5149e967b989d9d4399631cac1e9b23ae33bae`:

- `VulkanBorrowedImageView` retains the exact host acquisition lease and exposes an internal revalidation guard for use immediately before native work.
- `CreateBorrowedImageView` passes the lease into the view wrapper.
- A regression test invalidates a lease after initial descriptor validation and proves subsequent descriptor validation rejects it.
- [Build and test](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/52021571376), [Capsule Clinic proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/52021571383), and [observer-driven presentation proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/52021571310) passed.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/52021571309) remains red because four branches exist; no branch changes were made.

This checkpoint is a lifetime-contract improvement only. The test directly proves descriptor revalidation; it does not directly invoke the view's internal revalidation guard. Borrowed-target rendering, dedicated depth attachments, generation-scoped framebuffer retirement, runtime-layout restoration, completion-fence handoff, MyVR projection-layer submission, and Quest readiness remain unimplemented. NuGet and `master` remain untouched.
