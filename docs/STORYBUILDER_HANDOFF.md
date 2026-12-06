# StoryBuilder Handoff — Visualize

**Status:** Current Pages artifact is build-verified; deployment is not claimed.  
**Evidence baseline:** last complete companion-workflow evidence remains source `6161e182a5c3821fe7fe855ca2e13dbb1ad03e73`. Vulkan indexed-instancing implementation is now committed in development (`712a2d6` renderer, `253c41a`/`4a8b78b` shaders, `2beedd5` proof fixture); validation is pending in the current companion workflow runs. Docs synchronize that distinction; do not present instancing as pixel-verified until the new lavapipe job passes.

## Visitor identity

Visualize is the **Visualization Laboratory**: the place to inspect what presentation execution actually does, compare distinct execution paths, and see the evidence boundary between a browser experiment, a .NET-generated artifact, and device-backed rendering.

It should not be introduced as a finished general-purpose GPU renderer. The lab's job is to make the work observable and let visitors experiment without confusing a demonstration with production capability.

## First interaction that works today

The current landing experience embeds **Primitive Lab — your first execution** from `samples/PrimitiveGallery/index.html`.

A visitor can change primitive type, count, spread, size, and colour, then observe the generated SVG scene and the page's reported mark/element count and browser-side build time. This is a real browser-side interaction and is the strongest first-click entrypoint currently exposed by the landing page.

Evidence boundary:
- This interaction is browser JavaScript + SVG. It does not call the C# Visualize assembly or its backend.
- Its build-time counter is local JavaScript generation/DOM insertion timing, not GPU timing or a benchmark.
- The separately checked-in SVG gallery outputs are generated through the C# Visualizer path; those artifacts are not the same execution path as the interactive browser lab.
- The page also links to separate WebGPU runners (Array-first and Soldier Field) and a browser lighting experiment. Those should retain their own evidence labels and browser/hardware prerequisites.

## Current Pages artifact and deployment readiness

The Pages workflow copies `index.html`, `docs/`, `samples/`, and optional `assets/` into `_site`; validates required destinations; stamps the Jazz Hands identity on every published HTML page; and uploads the Pages artifact.

The last fully verified Pages run for the indexed-draw baseline is [Pages run #138](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47557103513): build succeeded, deployment was skipped. Therefore:
- **Artifact assembly:** verified on the recorded baseline.
- **Published deployment:** not verified by that run and not performed by this handoff.
- **Live visitor session / browser hardware:** not independently tested here.

The workflow's deploy job is intentionally gated to a manual dispatch on `development` with `deploy=true`. Do not deploy or change that approval boundary as part of this handoff.

## Vulkan proof: present it as a bounded lab instrument

The Vulkan panel should be an evidence instrument, not the landing-page hero and not a production-renderer claim. Its current verified observation is:
- Mesa llvmpipe software Vulkan selected explicitly;
- a 64×64 offscreen target;
- one indexed, non-instanced, position-only triangle;
- deterministic readback assertions: center red, background corner black.

The last verified run emitted `EVIDENCE_CLASS=SOFTWARE_VULKAN_ONLY` and `INDEXED_DRAW_PIXEL_PROOF=64x64:CENTER_RED:CORNER_BLACK`. That baseline proves a real non-instanced graphics pipeline and pixel readback on a software Vulkan implementation. A follow-on implementation is now committed: the Vulkan path binds the existing 80-byte instance records, consumes row-major transforms and per-instance tint, and issues one indexed-instanced draw. Its proof selects `FirstInstance=1`, draws two instances from a three-record source (blue sentinel, red transformed instance, green instance), and checks left-red/right-green/background-black pixels. The new CI run must pass before StoryBuilder upgrades the visitor-facing evidence claim.

It still does **not** prove physical-GPU execution/performance, depth testing, compute-to-render, AnyApp presentation, or a live Renderer-driven scene.

Suggested visitor-facing framing after the new lavapipe proof passes: **“Two transformed instances made it through one indexed Vulkan draw and came back as verified pixels.”** Until then, label the instancing panel **implementation committed — CI verification pending**. Show the selected adapter name and evidence class beside the pixel result; make unproven gates visibly pending rather than implied.

## Ownership and next engineering boundary

- Renderer owns semantic identity, observer-relative representation, Event Horizon validity/invalidation, refresh decisions, and the resolved draw workload.
- Visualize owns adapter mapping, backend execution, native device resources, and readback.
- AnyApp owns its WPF host surface and host lifecycle; MyVR owns OpenXR device/frame/swapchain lifecycle.
- The Vulkan indexed-instancing increment is now implemented inside Visualize. Its validation uses the existing 80-byte row-major records, one indexed-instanced draw, a non-symmetric transform, per-instance tint, and non-zero source `FirstInstance`; no Renderer API change is currently indicated.
- No Renderer API change is currently indicated.

## Links for StoryBuilder

- [Visualize Pages source](../index.html)
- [Primitive Lab source](../samples/PrimitiveGallery/index.html)
- [Primitive Lab evidence and limits](../samples/PrimitiveGallery/README.md)
- [Vulkan proof record](GPU_NATIVE_VULKAN_DEVICE_PROOF.md)
- [Vulkan implementation issue #54](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/54)
- [Pages workflow](../.github/workflows/pages.yml)

This handoff records current implementation and evidence only. It does not authorize or perform a Pages deployment, release, package publication, merge, master edit, or branch deletion.
