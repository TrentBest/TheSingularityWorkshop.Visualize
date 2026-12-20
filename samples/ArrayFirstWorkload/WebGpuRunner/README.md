# Array-First WebGPU Runner

This runner uploads and draws the **same binary arrays emitted by the .NET dataset generator**. It is a live browser WebGPU indexed-instancing scene with visibly distinct near/far cohorts, not the earlier procedural triangle proof.

## Run locally

From the Visualize repository root:

```powershell
dotnet run --project samples/ArrayFirstWorkload/Generator -- 10000 ./artifacts/workload-10000
py -m http.server 8080
```

Open [http://localhost:8080/samples/ArrayFirstWorkload/WebGpuRunner/](http://localhost:8080/samples/ArrayFirstWorkload/WebGpuRunner/) and leave the dataset directory as `/artifacts/workload-10000`. Generate a 1k or 50k dataset and change the directory field to test another population.

## Use actual Renderer decisions

The runner can optionally consume the versioned JSON trace produced by the Renderer repository's `samples/RendererArrayFirstWorkloadTrace` sample.

1. From the Renderer repository root, generate the trace:
   ```powershell
   dotnet run --project samples/RendererArrayFirstWorkloadTrace -- artifacts/renderer-workload-trace.json
   ```
2. Copy that generated file into the Visualize repository's served `artifacts` directory (create the directory if necessary). Do not commit generated binary datasets or traces unless a specific reproducible fixture is needed.
3. In the runner's **Renderer decision trace (JSON URL)** field, enter `/artifacts/renderer-workload-trace.json`, then load the dataset.

The runner validates the trace schema and ordered frame records. It uses the selected `Horizon` to identify the near or far cohort and uploads that cohort only when Renderer reports `RefreshRequired` and `RefreshAccepted`. Frames without an accepted refresh leave the current GPU instance data in place, matching the trace's cache-reuse intent. Leave the trace field empty to compare against the original sample-owned cadence.

**Important evidence boundary:** the trace generator exercises the actual Renderer coordinator and bucket policy, but simulates refresh completion immediately; it does not produce geometry. The browser consumes those policy decisions and applies them to the existing near/far GPU cohorts, but the current trace is synthetic deterministic input, not a live cross-process Renderer instance. This establishes a reproducible policy-to-upload bridge, not yet live world state, a native-vs-browser benchmark, GPU timer-query data, or physical transfer volume.

## Dataset verification

The runner loads `dataset-manifest.json`, then fetches `vertices.f32le`, `indices.u32le`, and `instances.f32le`. It checks schema version, cohort counts, byte order, stride, declared vertex/index/instance counts, binary lengths, index bounds, and each binary array's SHA-256 against the manifest before creating GPU buffers. A size-correct but altered dataset or out-of-range index is rejected.

## Executed workload

- Without a Renderer trace, the near cohort is updated/uploaded every animation frame and the far cohort every 12 frames.
- With a Renderer trace, cohort uploads follow the trace's actual Renderer refresh/acceptance decisions; unchanged cohorts keep their last GPU data.
- Both cohorts use the same 80-byte instance records as the generated dataset; there is no second instance generator.
- The scene visually distinguishes near and far instances. Near records render larger with a cyan tint and far records smaller with a violet tint.
- The page reports cumulative near upload bytes, far refresh count, far upload bytes, command submissions, frame-interval p50/p95, and JavaScript-side encode/submit-call p50/p95 over a rolling sample window. Frame intervals include browser scheduling; JS submit time ends when `queue.submit` returns. Neither is GPU execution time.
- `Upload avoided vs full update` compares bytes submitted by this sample with a simple every-instance-every-frame baseline. It is not a measurement of physical bus traffic or a performance claim.
- Reloading the dataset cancels the previous animation loop, releases its buffers, unconfigures the canvas context, and destroys the previous device before starting another run. Failed initialization also releases partially created resources.
- One indexed instanced draw consumes the uploaded instance storage buffer each frame.

## Current scope and limitations

- The sample uses a simple XY screen mapping, not a camera/view/projection system.
- It does not yet run compute-to-render, selective dependency invalidation on real scene resources, resize-resource lifecycle measurements, or GPU timer queries.
- Browser/device, driver, resolution, present mode, and GPU timing need a repeatable harness before performance comparisons.
- The 80-byte format is the logical reference layout; the WGSL storage struct must stay aligned to that stride.

Use this as the first end-to-end GPU consumer of shared workload bytes and the first policy-driven near/far upload-cadence experiment. Do not select a backend or infer production performance from this proof alone.


## Visualize frame submission decoder

`browser-submission.mjs` is the first browser-side consumer boundary for the backend-neutral `visualize.browser-submission.v1` envelope emitted by Visualize core. It accepts JSON text or an already parsed object and fails closed on an unknown schema, malformed source provenance, non-finite matrices/vectors, duplicate logical resource IDs, unsupported layouts/representations, missing resources, and invalid indexed or instanced ranges. Resource IDs are restricted to JavaScript safe integers in this v1 decoder so JSON number parsing cannot silently alias distinct 64-bit identifiers.

This module returns a detached, deeply immutable snapshot after validation, so later mutation of the caller's parsed input cannot invalidate the validated ranges or provenance. Values in declared float32 layouts must also remain finite after JavaScript `Math.fround` conversion, preventing finite JavaScript doubles from overflowing to GPU infinities. It is deliberately a **CPU contract decoder**, separate from the WebGPU backend described below. The adjacent `browser-webgpu-backend.mjs` now consumes its immutable result and supports ordered indexed single-instance and instanced commands in one depth-tested render pass, with revision-aware geometry and instance buffers, per-command uniforms, alpha blending for transparent materials, and depth-texture resize. Instance records use the declared 80-byte row-major transform plus linear RGBA layout; instance color multiplies the command material color. Frame order is preserved; transparent commands should be supplied back-to-front. The standalone `visualizer-frame.html` host acquires/configures its own canvas/device and invokes that backend. The existing Array-First runner remains a separate shared-array workload demonstration; it does not render this Visualize frame envelope. Its page now links directly to the dedicated `visualizer-frame.html` host so visitors can move from the shared-array experiment to the exporter-backed one-draw proof without confusing the two workloads. Node regression tests exercise valid payloads, malformed/range-boundary cases, instanced draw ranges, instance-buffer revision reuse, and owned-resource disposal in the repository build.


## First Visualize frame-envelope WebGPU backend slice

`browser-webgpu-backend.mjs` is a Visualize-owned WebGPU consumer for one command in the immutable `visualize.browser-submission.v1` envelope. It is separate from the Array-First binary-array workload runner above.

A browser host supplies an already requested `GPUDevice`, an already configured `GPUCanvasContext`, and its selected canvas format:

```js
import { parseVisualizerBrowserSubmission } from "./browser-submission.mjs";
import { createVisualizerWebGpuBackend } from "./browser-webgpu-backend.mjs";

const submission = parseVisualizerBrowserSubmission(await response.text());
const backend = createVisualizerWebGpuBackend({ device, context, format });
const evidence = backend.render(submission, 0);
// The host owns context/device teardown; Visualize owns backend.dispose().
backend.dispose();
```

The first slice resolves the selected command's geometry/material resources, uploads geometry only when its logical resource revision or byte size changes, applies world/view/projection matrices and linear material color, and submits one indexed non-instanced draw. Returned diagnostics retain source revision, resource revisions, representation, and entity/part identity. Instanced commands bind the validated instance resource as an 80-byte per-instance vertex stream; unchanged instance revisions reuse the existing GPU buffer. The backend does not request an adapter, configure or resize the canvas, destroy the host device, or own the FPS host lifecycle.

**Run the exporter-to-browser host proof:**

From the repository root:

```powershell
dotnet run --project samples/ArrayFirstWorkload/FrameEnvelopeGenerator/FrameEnvelopeGenerator.csproj --configuration Release -- ./artifacts/visualizer-frame-submission.json
py -m http.server 8080
```

Open [http://localhost:8080/samples/ArrayFirstWorkload/WebGpuRunner/visualizer-frame.html](http://localhost:8080/samples/ArrayFirstWorkload/WebGpuRunner/visualizer-frame.html), choose `artifacts/visualizer-frame-submission.json`, and select **Render first command**. The page obtains/configures the browser WebGPU device/context; the backend submits the first non-instanced indexed command and reports the exact source/entity/part/resource identity. The generator deliberately creates a standalone Visualizer frame fixture; it is not a live Renderer frame.

**Evidence boundary:** CI runs the .NET exporter, passes its exact JSON output through the browser decoder, validates identity/ranges, and uploads the envelope artifact. Node tests use a mocked WebGPU device to verify command encoding calls, resource reuse/replacement, fail-closed instancing, and owned-buffer disposal. These checks do not prove that the HTML host has run on a browser, rendered pixels, GPU readback, depth/clipping, multi-command composition, retained-image payload resolution, resize/device-loss recovery, or physical-GPU performance.


## Headless browser pixel smoke

The build workflow installs Playwright/Chromium and Xvfb, then runs `browser-webgpu-smoke.mjs` against the C#-generated envelope. Chromium runs under Xvfb with explicit SwiftShader Vulkan adapter and ANGLE compositor flags. The smoke loads the standalone HTML host, submits the first draw, and captures the canvas PNG plus `browser-proof.json` under the `visualizer-browser-webgpu-pixel-proof` artifact. The initial attempt timed out because the software canvas presentation path was incomplete; the corrected exact-head run is pending. A passing and inspected artifact will establish browser-rendered canvas evidence on a software WebGPU adapter, not physical-GPU evidence or native WebGPU readback.


## Versioned v2 semantic identity sidecar

The exporter now also exposes `VisualizerFrameSubmissionExporter.ExportV2`. It preserves the v1 transform/color GPU instance record byte-for-byte and adds a CPU-side `identities` array to each referenced instance resource. Each sidecar entry maps one instance slot to its stable `entityId`, `partId`, and Renderer-selected `representation`. The caller supplies this mapping explicitly; the exporter never guesses a batch's members from a representative draw-level entity.

In v2, instanced commands declare `identityMode: "per-instance"` and serialize null draw-level entity/part IDs. Non-instanced commands declare `identityMode: "draw"` and retain their draw-level identity. The browser decoder validates sidecar cardinality, safe identity values, unique entity/part pairs within each resource, representation agreement, and each command's `firstInstance`/`instanceCount` range against the corresponding sidecar. The WebGPU backend continues to upload only the unchanged 80-byte instance stream; identity metadata remains available in the immutable CPU snapshot for picking, diagnostics, and host handoff.

The original `visualize.browser-submission.v1` exporter and decoder contract remain supported. Existing v1 envelopes do not gain v2-only fields. This is a transport/identity capability, not yet a Bunnies batching implementation or a measured draw-call/performance result.
