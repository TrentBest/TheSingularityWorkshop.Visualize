# StoryBuilder Handoff — Visualize

**Status:** Current Pages artifact build is verified; deployment is not claimed. Depth-format selection groundwork is implemented and its focused tests passed in [run #1721](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624272468); companion Capsule Clinic, Observer presentation, and Sith Policy checks also passed.  
**Evidence baseline:** companion workflow run [#1711](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47619631029) passed all four jobs on the indexed-instancing implementation. The Vulkan job passed on Mesa lavapipe and emitted `INDEXED_INSTANCED_DRAW_PIXEL_PROOF=64x64:LEFT_RED:RIGHT_GREEN:CORNER_BLACK` and `INSTANCE_RANGE_PROOF=FIRST_INSTANCE_1:COUNT_2:80_BYTE_ROW_MAJOR:ONE_DRAW`. Indexed-instancing is now pixel-verified software-Vulkan evidence; it is not physical-GPU performance evidence.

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

The latest verified Pages artifact run is [Pages run #148](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47624272716): build succeeded, deployment was skipped. Therefore:
- **Artifact assembly:** verified on the recorded baseline.
- **Published deployment:** not verified by that run and not performed by this handoff.
- **Live visitor session / browser hardware:** not independently tested here.

The workflow's deploy job is intentionally gated to a manual dispatch on `development` with `deploy=true`. Do not deploy or change that approval boundary as part of this handoff.

## Vulkan proof: present it as a bounded lab instrument

The Vulkan panel should be an evidence instrument, not the landing-page hero and not a production-renderer claim. Its current verified observation is:
- Mesa llvmpipe software Vulkan selected explicitly;
- a 64×64 offscreen target;
- one indexed-instanced draw consuming two selected 80-byte instance records;
- a source-range sentinel excluded by `FirstInstance=1` compaction;
- a non-symmetric red transform and a green translated instance;
- deterministic readback assertions: left red, right green, background opaque black.

Run [#1711](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47619631029), Vulkan job `145987543790`, passed and emitted `EVIDENCE_CLASS=SOFTWARE_VULKAN_ONLY`, `INDEXED_INSTANCED_DRAW_PIXEL_PROOF=64x64:LEFT_RED:RIGHT_GREEN:CORNER_BLACK`, and `INSTANCE_RANGE_PROOF=FIRST_INSTANCE_1:COUNT_2:80_BYTE_ROW_MAJOR:ONE_DRAW`. This is verified software-Vulkan graphics execution and pixel readback, not physical-GPU execution/performance, depth testing, compute-to-render, AnyApp presentation, or a live Renderer-driven scene.

Suggested visitor-facing framing: **“Two transformed instances made it through one indexed Vulkan draw and came back as verified pixels.”** Show the selected adapter name and evidence class beside the pixel result; make unproven gates visibly pending rather than implied.

## Ownership and next engineering boundary

- Renderer owns semantic identity, observer-relative representation, Event Horizon validity/invalidation, refresh decisions, and the resolved draw workload.
- Visualize owns adapter mapping, backend execution, native device resources, and readback.
- AnyApp owns its WPF host surface and host lifecycle; MyVR owns OpenXR device/frame/swapchain lifecycle.
- The Vulkan indexed-instancing increment is pixel-verified on Mesa lavapipe inside Visualize. It uses the existing 80-byte row-major records, one indexed-instanced draw, a non-symmetric transform, per-instance tint, and non-zero source `FirstInstance`; no Renderer API change is currently indicated. The next native rendering increment is depth-tested rendering. A deterministic depth-format selector now prefers D32 and falls back to D16 when the required attachment feature is present; this is capability-selection groundwork only, not depth rendering.
- No Renderer API change is currently indicated.

## Links for StoryBuilder

- [Visualize Pages source](../index.html)
- [Primitive Lab source](../samples/PrimitiveGallery/index.html)
- [Primitive Lab evidence and limits](../samples/PrimitiveGallery/README.md)
- [Vulkan proof record](GPU_NATIVE_VULKAN_DEVICE_PROOF.md)
- [Vulkan implementation issue #54](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/54)
- [Pages workflow](../.github/workflows/pages.yml)

This handoff records current implementation and evidence only. It does not authorize or perform a Pages deployment, release, package publication, merge, master edit, or branch deletion.
