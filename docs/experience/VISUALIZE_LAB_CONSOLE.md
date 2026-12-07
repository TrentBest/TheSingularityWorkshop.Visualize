# Visualize Laboratory Console

The Pages landing experience is a fixed-viewport instrument console. The visitor enters through the repository-owned five-beat arrival and lands in a selectable experiment bay rather than a scrolling catalogue.

## Runtime composition

- **Instrument rail:** selects one of the five existing runnable browser destinations. The default is the Primitive Lab.
- **Experiment bay:** hosts the selected experiment in an iframe and exposes a standalone link for environments where embedding is restricted.
- **Execution profile:** updates with the selected instrument and classifies the executor, output, and hardware claim.
- **Evidence rail:** links to the latest exact-head software-Vulkan CI proof and the proof guide. Historical run links remain available in the hidden compatibility/archive block so older external references and workflow validation are not silently discarded.

## Experiment registry

| Instrument | Destination | Classification |
|---|---|---|
| Primitive Lab | `samples/PrimitiveGallery/index.html` | Browser JavaScript / SVG |
| Array-first workload | `samples/ArrayFirstWorkload/WebGpuRunner/` | Browser WebGPU |
| Soldier Field | `samples/SoldierField/WebGpuRunner/` | Browser WebGPU |
| Starbase 01 | `samples/Starbase01/WebGpuRunner/` | Browser WebGPU |
| Surface Normals & Light | `samples/NormalLightingLab/` | Browser experiment |

The registry lives in `docs/experience/visualize-lab-console.js`. It is intentionally local to this repository; it is not a competing StoryBuilder narrative schema.

## Evidence and claim boundaries

- Browser WebGPU is submitted by the visitor's browser and depends on the visitor's browser/device support. GitHub Pages serves the files; it does not execute GPU work on the server.
- Primitive Lab and the lighting study are browser experiments, not native C# backend or physical-GPU benchmark evidence.
- Mesa lavapipe Vulkan proof is software-Vulkan correctness evidence. It is not physical-GPU performance, AnyApp presentation, or a live Renderer-driven Vulkan scene.
- Renderer owns observer-relative selection and resolved draw workload. Visualize adapts and executes that work. This landing-page iframe switcher is a demonstration/navigation layer, not an assertion that the browser experiments consume the live Renderer runtime.

## Accessibility and fallback

Instrument choices are native buttons with `aria-pressed` state. The iframe title, execution classification, and standalone destination update together. The five-beat arrival remains silent, caption-led, user-paced, skippable, replayable, keyboard-operable, and reduced-motion aware. On narrow screens, the instrument rail and evidence panels reflow into a vertically scrollable layout rather than clipping the experiment.


## Build verification — 2026-12-07

The current console implementation at source commit `e66f663d1b039bf7808061d3e0d50f96a2dea618` passed the Pages workflow [run 47946926131](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47946926131). JavaScript syntax validation, cinematic/handoff tests, instrument-routing tests, required-entrypoint and destination validation, Jazz Hands stamping, and Pages artifact upload all passed. The `github-pages` artifact (ID `16114909534`, 321,737 bytes) was listed by GitHub; this confirms successful artifact creation/retention metadata, not an independent download or browser visual inspection. The deploy job was skipped. No live Pages deployment is claimed.
