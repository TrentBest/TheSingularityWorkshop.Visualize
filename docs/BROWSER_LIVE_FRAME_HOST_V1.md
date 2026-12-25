# Browser live-frame runtime — v1

## Status

Visualize now provides two composable browser-host primitives over the existing
`visualize.browser-submission.v1` transport and WebGPU backend:

- `createVisualizerBrowserFrameHost` validates immutable submissions, serializes
  backend delivery, cancels queued work, and drains/disposes the backend.
- `createVisualizerBrowserRuntime` owns the browser WebGPU device and canvas
  context lifecycle around that controller.

This is a reusable manifestation runtime, **not yet a complete live Renderer
observer loop or a full FPS scene host**. It does not acquire a camera, select
Renderer frames, perform locomotion/collision, resolve spatial GUI hits, or
authorize domain commands.

## Runtime contract

`samples/ArrayFirstWorkload/WebGpuRunner/browser-runtime.mjs` exports
`createVisualizerBrowserRuntime({ canvas, gpu?, backendFactory?, parseSubmission?,
resizeObserverFactory?, getPixelRatio?, onStateChange? })`.

- Acquires a WebGPU adapter/device and configures the supplied canvas context.
- Creates the existing Visualize backend and ordered frame controller; it does
  not introduce a new renderer or transport schema.
- Sizes the canvas in device pixels and can observe layout changes through an
  injected ResizeObserver factory.
- Exposes `setObserverSample(sample)` / `observerSample` for validated,
  immutable host observer state using the existing v1 observer/view fields.
  Revisions cannot move backwards or change content without advancing.
- Exposes `submit(envelope)`, which waits for initialization/recovery and
  delegates to the ordered immutable-frame controller.
- Detects `GPUDevice.lost`, drains and disposes the old controller/backend,
  releases the old context/device, then reacquires a device and rebuilds the
  backend/controller. Failed recreation is reported as `unavailable`; a later
  explicit initialize/submit can retry.
- Shares concurrent initialization, recovery, and disposal work. Disposal
  disconnects resize observation, drains queued work, unconfigures the context,
  and destroys the owned device.

The runtime does not acquire or move a camera. The host supplies a sample through
`setObserverSample`; Visualize validates and freezes it, then the host passes that
exact sample into Renderer evaluation. Renderer evaluates the exact source/observer pair,
and the resulting frame is exported through the existing
`VisualizerFrameSubmissionExporter` before submission. A view-matrix change
alone is not a substitute for a fresh Renderer evaluation.

## Renderer-selected C# export bridge

The C# integration path reuses the existing contracts rather than constructing a second
browser envelope:

1. The host supplies the accepted source snapshot and observer state to Renderer.
2. Renderer evaluates that exact source/observer pair and produces the selected
   `RenderFrame`.
3. The host builds an immutable `RenderSceneSnapshot` from the accepted Renderer selection.
   `RendererFrameAdapter.AdaptSnapshot(snapshot, view, observerId, observerRevision)` asks
   that snapshot to create its source- and observer-stamped `RenderFrame`, then maps the
   ordered commands into a `RendererVisualizerFrame` carrying the exact source, observer,
   coordinate-frame, and spatial-unit metadata. `AdaptWithProvenance` remains available
   when the host already has a `RenderFrame`.
4. `RendererFrameSubmissionExporter.ExportSnapshot(snapshot, view, observerId, observerRevision, resources)` can perform steps 2–3 and export in one call; hosts with an existing `RenderFrame` can use `Export(rendererFrame, resources)`.
5. The exporter validates referenced resources and emits the established `visualize.browser-submission.v1` envelope. The host submits that immutable envelope through `createVisualizerBrowserRuntime`.

The adapter/export bridge does not choose the source snapshot, evaluate Renderer policy,
or infer that source and observer revisions are coherent. Those remain producer duties.
The host still owns observer acquisition, input/focus, locomotion, collision, and
runtime lifecycle. Resource IDs must resolve through the supplied resource provider;
numeric identity alone is not evidence that resource content exists.

## Frame-controller contract

`samples/ArrayFirstWorkload/WebGpuRunner/browser-frame-host.mjs` exports
`createVisualizerBrowserFrameHost({ backend, parseSubmission? })`.

- Each `submit(envelope)` validates and detaches the supplied object through
  the existing v1 parser before queueing it.
- Validated snapshots are delivered to the backend in accepted order.
- Each result reports the local accepted sequence plus the source and optional
  observer identity/revision carried by that exact immutable submission.
- A rejected validation or backend render does not poison later submissions.
- `cancelPending()` invalidates queued work that has not begun backend execution.
  It does not interrupt a frame already executing on the GPU backend.
- `dispose()` stops new submissions, cancels queued work, waits for the queue,
  and disposes the backend exactly once.

The controller deliberately does not claim that source and observer revisions
are a coherent generation merely because both are present. The Renderer/host
producer must obtain and publish a frame selected for the same observer state;
the current v1 envelope has no invented generation token.

## Verification

`browser-frame-host.test.mjs` covers ordered submissions, provenance,
validation rejection, asynchronous serialization, backend failure recovery,
queued cancellation, and disposal.

`browser-runtime.test.mjs` covers device acquisition, ordered frame delivery,
device-pixel resize, resize observation, device-loss recreation, teardown, and
concurrent disposal. `browser-observer.test.mjs` covers finite camera data,
immutable snapshots, monotonic revisions, and observer identity changes.

These deterministic tests verify lifecycle and controller behavior. They are
not physical-GPU performance evidence, Quest hardware evidence, or proof of a
live Renderer-to-host observer refresh loop.

## Next integration seam

The next consumer must connect its authoritative immutable scene snapshot and
host observer state to Renderer evaluation, export the selected frame through
the existing browser v1 path, and submit it through this runtime. The host and
domain consumers retain ownership of input, focus/capture/cancel, accessibility,
spatial hit testing, policy, and domain commands.

## Experience scene snapshot to browser submission

An Experience does not need a second browser scene schema. The provider-owned C# path
already composes the existing pieces:

1. The Experience adapter maps stable scene/entity identities, ordered manifestation
   commands, and explicitly resolved logical resource IDs into
   `VisualizerSceneSnapshot` / `VisualizerSceneObject`.
2. `VisualizerSceneSnapshot.CreateFrame(view, visibleLayers)` creates the
   observer-specific `VisualizerFrame` without mutating world transforms or scene revision.
3. `VisualizerFrameSubmissionExporter.Export(frame, resources, provenance)`
   resolves every referenced geometry/material/instance resource and serializes the
   established `visualize.browser-submission.v1` envelope.
4. The existing `parseVisualizerBrowserSubmission` and
   `createVisualizerBrowserRuntime` validate, queue, and submit that immutable envelope
   to the Visualize WebGPU backend.

The envelope carries source identity/revision/token, optional observer identity/revision,
coordinate-frame identity, spatial unit, view matrices, stable entity/part IDs, ordered
commands, and resource snapshots. The parser rejects missing resources, unsupported
layouts/representations, malformed transforms, invalid ranges, and incomplete provenance.
The C# exporter and browser parser are separate validation boundaries by design.

`VisualizerSceneBrowserSubmissionTests` is the end-to-end C# contract test for this
composition, including a History Museum-shaped scene identity and metre coordinate
frame. It also verifies fail-closed behavior when a referenced resource is absent.
This proves the C# scene-snapshot-to-browser-envelope path and its provenance; it does
not by itself prove browser pixels, a live host observer-refresh loop, Physics collision,
or podium interaction. The browser WebGPU host remains the already documented
presentation endpoint, and those host/domain responsibilities stay outside Visualize.
