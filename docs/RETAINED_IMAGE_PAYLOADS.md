# Retained image payloads

**Status:** CPU payload lifecycle and frame-resource planning implemented on development; GPU upload and presentation remain unimplemented.

## Ownership

- Experiences owns semantic strokes, authored material/tool intent, editable history and raster derivation.
- Physics owns material-state evolution only when a supported model and evidence exist.
- Visualize owns immutable image payload snapshots, content revisions and bounded CPU-side pixel updates.
- Renderer continues to select observer-relative representation and frame composition.
- The host owns the actual window, device surface and lifecycle.

The existing VisualizerRetainedImageCatalog remains a metadata-only descriptor registry. The new payload store does not turn that catalog into a GPU resource manager and does not introduce painting semantics into Visualize.

## Pixel contract

The initial supported format is Rgba8Srgb:

- Four bytes per pixel: sRGB-encoded red, green and blue, followed by linear alpha.
- Rows are stored top-to-bottom, pixels left-to-right.
- RowPitchBytes is explicit and may exceed active pixel width to include row padding.
- VisualizerRetainedImagePayload owns a defensive copy. Row access is read-only and excludes padding; full-payload copy returns a separate array.
- Width, height, format, row pitch and payload byte count are validated with checked arithmetic.

This is a CPU-side canonical pixel contract, not a GPU texture format selection. A backend must explicitly map it to the selected device format and color-space behavior.

## Content revisions and bounded updates

VisualizerRetainedImagePayloadStore stores the current immutable payload for each stable VisualizerImageId.

A full replacement must advance the descriptor's ContentRevision. A bounded update supplies:

1. The next descriptor, preserving image identity, extent and source bucket.
2. The exact base content revision the update was derived from.
3. A top-left-origin dirty rectangle in pixel coordinates.
4. The patch row pitch, pixel format and row-major pixel bytes.

The store accepts the patch only if the current content revision equals the supplied base revision. Missing images and stale base revisions return false without mutation. Invalid extents, format mismatches, row pitches or byte lengths throw. Successful updates copy-on-write into a new immutable payload and advance the content revision; prior frame snapshots remain valid.

The store is thread-safe for individual operations. Hosts that require an atomic multi-image frame snapshot must serialize frame planning with updates. The frame planner resolves each distinct image identity once and preserves the ordered composition list.

## Frame integration

VisualizerFrame.ImageCompositions already carries stable image identities and back-to-front layers. IVisualizerImageResourceProvider and VisualizerImageFrameResourcePlanner now resolve those references into a CPU-side immutable payload plan, de-duplicating repeated image identities while retaining each composition's original order and layer.

The image plan is deliberately separate from VisualizerFrameResourcePlanner, which continues to plan geometry, material and instance buffers. Existing geometry resource-provider implementations are not broken by a new mandatory interface member.

## Explicit non-claims

This implementation does not provide:

- GPU image allocation, residency, upload or partial texture updates.
- A render target, swap chain, window surface or visible presentation.
- A GPU-backed backend or browser canvas output.
- Canvas placement transforms, hit testing, brush semantics or painting history.
- Physics paint simulation, material drying or paint-transfer behavior.

The next presentation step is an adapter/backend that consumes this payload plan, maps Rgba8Srgb to a supported device format, uploads full or bounded updates, and proves visible output. Headless contract tests can validate payload correctness but cannot establish device presentation.

## Tests

VisualizerRetainedImagePayloadTests covers defensive pixel ownership, padded rows, bounded copy-on-write updates, stale revision rejection, dirty-rectangle validation, payload planning, de-duplication and composition order.
