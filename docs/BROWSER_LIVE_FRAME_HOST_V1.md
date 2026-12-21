# Browser live-frame host controller — v1

## Status

Implemented Visualize-owned submission controller over the existing
`visualize.browser-submission.v1` validator and WebGPU backend.

This is a reusable frame-delivery primitive, **not yet a complete live Renderer
observer loop or a full browser scene host**. It does not create a GPU device,
acquire a camera, select a Renderer frame, perform locomotion/collision, resolve
spatial GUI hits, or authorize domain commands.

## Contract

`samples/ArrayFirstWorkload/WebGpuRunner/browser-frame-host.mjs` exports
`createVisualizerBrowserFrameHost({ backend, parseSubmission? })`.

- The caller creates and owns the WebGPU device, canvas context, and backend.
- Each `submit(envelope)` validates and detaches the supplied object through
  the existing v1 parser before queueing it.
- Validated snapshots are delivered to the existing backend in accepted order.
- Each result reports the local accepted sequence plus the source and optional
  observer identity/revision carried by that exact immutable submission.
- A rejected validation or backend render does not poison later submissions.
- `cancelPending()` invalidates queued work that has not begun backend execution.
  It does not interrupt a frame already executing on the GPU backend.
- `dispose()` stops new submissions, cancels queued work, waits for the queue,
  and disposes the backend exactly once. The host-supplied device remains owned
  by the caller.

The controller deliberately does not claim that source and observer revisions
are a coherent generation merely because both are present. The Renderer/host
producer must obtain and publish a frame selected for the same observer state;
the current v1 envelope has no invented generation token.

## Resize and device lifecycle

The existing backend reads the current canvas texture dimensions on each render
and recreates its depth attachment when those dimensions change. The outer host
continues to own canvas sizing, WebGPU device acquisition, device-loss handling,
and device recreation. A lost device requires the caller to replace the backend
and create a new controller; this controller does not silently reuse a lost
device.

## Verification

`browser-frame-host.test.mjs` covers ordered successive submissions, observer
provenance pass-through, validation rejection, asynchronous serialization,
continued delivery after a backend error, cancellation, and idempotent disposal.

These tests prove controller behavior with a deterministic backend double.
They are not browser pixel evidence, physical-GPU evidence, or proof of a live
Renderer-to-host observer refresh loop.

## Next integration seam

The next producer must connect the authoritative host observer state to a fresh
Renderer-selected frame, export that frame through the existing
`VisualizerFrameSubmissionExporter`, and call this controller with the resulting
immutable v1 envelope. The host must keep source and observer selection coherent
and retain ownership of input, focus/capture/cancel, accessibility, and policy.
