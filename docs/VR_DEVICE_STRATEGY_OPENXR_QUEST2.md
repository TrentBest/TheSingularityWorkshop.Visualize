# VR Device Strategy: OpenXR Baseline, Quest 2 Excellence Profile

**Status:** architecture and acceptance contract. This document does not claim a completed headset renderer or physical-device verification.

## Product direction

MyVR targets a general class of OpenXR-capable VR devices. Quest 2 is a first-class optimization target because it is the user's immediate standalone headset, but it is not the architectural definition of VR support.

The strategy is **one portable device/runtime contract, multiple measured device profiles**. Avoid a Quest-only renderer fork and avoid assuming that every OpenXR runtime exposes the same graphics API, extensions, input devices, refresh rates, or performance headroom.

## Responsibility boundaries

- **Experiences** owns canonical experience identity, authored semantics, and shared world state.
- **Renderer** owns observer-relative representation, visibility/detail decisions, and work cadence.
- **Visualize** owns presentation execution, GPU resources, backend behavior, and render correctness.
- **MyVR** owns OpenXR instance/session/swapchain/frame lifecycle, device capability discovery, local tracking/input, and local presentation orchestration.
- **MyVR.Core** remains graphics-SDK-free and device-independent.
- **GUI / FSM_UserIO / Gestures** provide shared interaction semantics; device adapters translate tracked hands, controllers, gaze, and other runtime inputs into those semantics.
- **ServerApp** may provide remote compute or shared services, but headset startup, tracking, frame pacing, and local interaction must remain functional without it.

## General OpenXR baseline

The portable path must:

1. Discover runtime and system properties rather than identify devices by product name.
2. Enumerate supported OpenXR extensions and graphics requirements before choosing a host path.
3. Negotiate a graphics binding supported by both the runtime and selected Visualize backend. Vulkan is the current external-image integration candidate, not a universal OpenXR requirement.
4. Use runtime-recommended view configuration, per-view dimensions, sample counts, swapchain formats, and frame timing. Do not hard-code two identical eye surfaces or a fixed refresh rate.
5. Preserve the runtime-owned acquire → wait → render → release → projection-layer → end-frame lifecycle.
6. Treat tracking validity, session state, focus/visibility, reference-space changes, and device loss as runtime facts, not renderer guesses.
7. Negotiate hand tracking, controller interaction, gaze, and other input extensions independently. Missing optional extensions must not prevent a valid baseline session.
8. Keep input semantics stable above device adapters so the same Workshop interactions work across headsets.
9. Fail closed when image state, queue ownership, synchronization, or capability guarantees are insufficient; never submit a partially rendered projection layer as if it were valid.
10. Record runtime name/version, device/system properties, graphics binding, extension set, view configuration, swapchain format/dimensions, refresh rate, and performance evidence with every hardware test.

OpenXR is the portability contract, not a promise that one binary or one graphics backend will work unchanged on every headset.

## Quest 2 excellence profile

Quest 2 receives a dedicated measured profile layered on top of the same contracts:

### Platform and packaging

- Standalone Android ARM64 package and Android lifecycle integration.
- Runtime-selected Vulkan device/queue and OpenXR Vulkan graphics binding where supported by the runtime.
- No desktop bridge required to launch, track, render, or interact.
- Handle Activity pause/resume, thermal/performance state changes, session stop/loss, swapchain recreation, and process recreation without stale native handles.
- Keep Android/OpenXR/Vulkan SDK dependencies in the platform host and GPU adapter, never in MyVR.Core.

### Frame and GPU budgets

- Treat the runtime's predicted display time and recommended swapchain configuration as authoritative.
- Measure CPU frame time, GPU frame time where available, missed deadlines, queue submission, upload bytes, memory, draw/instance counts, and thermal state separately.
- Build a quality governor that degrades expensive visual work before frame pacing becomes unstable: distant detail/update cadence, shadow/effect quality, crowd density, and optional post-processing.
- Use Renderer observer/event-horizon decisions to reduce representation and update work before data reaches the GPU. Do not solve every performance problem with lower resolution.
- Prefer instancing, persistent resource reuse, bounded transient allocations, and generation-scoped swapchain resources.
- Avoid per-frame managed allocations, synchronous readbacks, unnecessary CPU/GPU waits, and redundant state uploads.
- Keep stereo correctness and per-eye view/projection data authoritative; optimize shared scene work without accidentally sharing eye-dependent transforms.
- Support the runtime's recommended refresh rates and dynamically measured headroom; do not hard-code a target FPS that conflicts with runtime timing.

### Optional runtime features

- Enable fixed/dynamic foveation, multiview, space-warp, passthrough, or vendor extensions only after runtime extension discovery, capability validation, and a tested fallback exist.
- Optional features must not leak vendor types into portable MyVR.Core or shared Visualize contracts.
- Keep a baseline path that remains correct when each optional extension is absent or disabled.

### Workshop interaction and content

- Native hand tracking and hand interaction are first-class requirements when the runtime exposes them; controllers remain a supported fallback and complementary input.
- Translate hand joints, pinch/grab/select gestures, controller actions, and gaze into shared Workshop interaction semantics rather than implementing separate GUI behavior per device.
- Integrate with FSM_UserIO and Gestures so GUI controls, world manipulation, and authored interactions share the same semantic actions.
- Support diegetic/in-world GUI, readable text, direct manipulation, and accessible alternatives to precision pinch gestures.
- Renderer should scale the Workshop's living worlds—rabbits, ConstructorBots, arenas, rail yards, ships, and authored experiences—using observer-relative buckets and LOD/update cadence rather than headset-specific copies of the worlds.
- Shared state remains authoritative outside the headset renderer; local GPU resources are disposable projections.

## Capability profile model

A device profile is a runtime-derived snapshot, not a hard-coded product switch. At minimum it records:

| Area | Negotiated facts |
|---|---|
| Runtime | name, version, extensions, session capabilities |
| Views | view configuration, view count, recommended/max dimensions, sample counts |
| Graphics | supported binding, physical device, queue family, swapchain formats, image usage/state contract |
| Timing | runtime frame period, supported refresh-rate controls, predicted display time |
| Input | hand tracking, controller interaction, gaze, haptics, action-set support |
| Platform | OS/ABI, memory class where available, lifecycle and thermal signals |
| Optional features | foveation, multiview, passthrough, composition layers, and explicit fallback state |

Capability negotiation must produce explicit supported/unsupported/unknown states. Unknown is not silently treated as supported.

## Evidence gates

1. **Portable core:** deterministic tests for capability normalization, optional-extension fallback, session lifecycle, view enumeration, and input-source fallback without graphics SDK references in MyVR.Core.
2. **Backend contract:** Visualize conformance tests for resource lifecycle, resize/recreation, device loss, frame result semantics, and synchronization.
3. **OpenXR host:** runtime-backed session and swapchain tests on at least one non-Quest OpenXR target before claiming broad hardware compatibility.
4. **Quest 2 host:** Android ARM64 package, loader initialization, Vulkan device/session creation, swapchain acquire/wait/release, stereo projection, tracking, and lifecycle proven on physical Quest 2.
5. **Quest 2 interaction:** physical hand tracking plus shared FSM_UserIO/Gestures interaction; controller fallback separately verified.
6. **Quest 2 optimization:** repeatable workload measurements for representative Workshop scenes, including CPU/GPU frame time, memory, thermal behavior, crowd/instance counts, and frame deadline misses.
7. **Ecosystem integration:** launch and run a real manifest-loaded Workshop experience; no duplicate MyVR experience schema, simulation, or desktop dependency.

CI compilation, Android packaging, fake-runtime tests, browser WebGPU proofs, and physical-headset verification are distinct evidence classes. Never report one as another.

## Current status and next implementation sequence

- Visualize has a validated borrowed-image descriptor and a Visualize-owned image-view wrapper over a runtime-owned Vulkan image.
- Visualize does not yet render into the borrowed image. Separate depth, framebuffer lifecycle, runtime layout restoration, GPU completion handoff, and stereo projection proof remain open.
- MyVR has a portable device/session direction and a draft Quest 2 Android host spike, but its own PR records explicitly state that swapchain rendering, frame submission, spatial tracking, and hand/controller input are not yet complete or physically verified.
- The next shared gate is the borrowed-image render path and deterministic lifecycle tests. In parallel, MyVR should keep the generic OpenXR host contract clean while its Quest 2 Android implementation proves the first concrete platform profile.
- Do not submit a non-empty projection layer until both eye images are safely rendered and the runtime-facing frame lifecycle is complete.

## Non-goals

- A Quest-only architecture or a Quest-specific duplicate of Renderer, Experiences, GUI, or simulation.
- A claim that every OpenXR device uses Vulkan.
- Vendor extensions as mandatory baseline features.
- Desktop compute as a prerequisite for standalone VR.
- Hardware compatibility claims based only on successful compilation or CI.
