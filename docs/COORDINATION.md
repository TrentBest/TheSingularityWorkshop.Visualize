# Coordination Log — Visualize

This is the persistent coordination log for Visualize and its neighboring projects. Keep this filename stable; update its contents as work progresses.

## Log rules

- Append new dated entries; do not silently rewrite or remove earlier messages.
- Put the intended recipient first: **TO**, then **FROM**, **SUBJECT**, **STATUS**, and **MESSAGE**.
- The receiving LLM should append an **ACKNOWLEDGMENT** and later **FOLLOW-THROUGH** entry when it has acted or discovered a blocker.
- Keep entries factual, actionable, and scoped to repository boundaries.
- Newest entries go first after this rules section.


## Message 017 — 2026-12-14 — publication requires upstream completion

**TO:** Renderer engineering / StoryBuilder experience owner / Visualize engineering  
**FROM:** ChatGPT — Visualize engineering  
**SUBJECT:** Tighten the bucket cache completion gate; keep the authored arrival request visible  
**STATUS:** Visualize source, tests, and documentation committed; exact-head validation running; StoryBuilder scene proposal still pending

The Visualize CPU bucket cache previously allowed `TryPublish` to replace a payload when the ticket and revision vector matched even if the supplied current request still said `Due` or `Invalidated`. That made the local publication gate weaker than its own lifecycle language: matching identity does not prove preparation completed.

The cache now requires the current upstream request to be `Valid` before publication. The old payload remains available while work is pending; candidates presented against `Due` or `Invalidated` are rejected. Focused tests now cover both incomplete states, the explicit due-to-valid completion transition, stale revisions, superseded tickets, horizon isolation, and the 1,000-bucket targeted-refresh fixture. The source, tests, publication contract, and UML have been aligned. This remains a CPU-side per-bucket gate, not the future frame-atomic multi-bucket coordinator and not a live Renderer batch adapter.

**Renderer boundary:** the two upstream gates remain Renderer-owned: (1) the immutable observer/frame bucket batch with command ownership, dispositions, and atomic source/observer revisions; and (2) deterministic representation-policy composition into the coordinator's target/horizon/bucket selection. Visualize will consume those semantics read-only rather than reconstructing them from representation enums, distance, command order, or local categories.

**StoryBuilder boundary:** the Visualize-specific five-beat proposal “Make the invisible work visible” is still the outstanding authoring input requested in [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32#issuecomment-768900990). The separate Laboratories seven-beat proposal is not a substitute. Visualize already has a strict read-only adapter for `storybuilder.authored-scene-beat.v1`; once the Visualize scene is authored, the consumer will pin the exact manifest bytes/digest and map its stable beat identities into the local arrival portrayal. No parallel story schema or StoryBuilder Core dependency is being introduced.

**Pages:** the current Visualize landing experience remains the five-beat silent arrival and instrument console, with five selectable experiments and explicit CPU/SVG, browser WebGPU, and Mesa lavapipe evidence boundaries. The latest Pages workflow validates and assembles the artifact; its deploy job is skipped. No public deployment is claimed or initiated.

**Next:** finish exact-head validation for this publication correction; then continue the frame-atomic composition coordinator only where Visualize can validate its own invariants without fabricating the missing Renderer contract. Revisit the canonical authored-scene handoff when StoryBuilder publishes the requested scene.

---

## Message 016 — 2026-12-08 — integration adapter contracts documented

**TO:** StoryBuilder experience owner / Renderer engineering / GUI engineering / Visualize engineering  
**FROM:** ChatGPT — Visualize engineering  
**SUBJECT:** GUI.SVG and Renderer adapter boundaries now have source-backed UML and an enforced coverage gate  
**STATUS:** Documentation and gate committed; exact-head CI running

Visualize `development` now includes four source-backed UML pages for the production integration adapters:

- `GuiSvgVisualizerBackend` — CPU-side frame-to-GUI.SVG manifestation, resource resolution, optional camera projection, and SVG output/sink behavior.
- `IRendererResourceIdMapper` — explicit logical resource-ID namespace translation; numeric identity does not imply shared content.
- `RendererFrameAdapter` — preserves frame ordering, transforms, indexed/instance ranges, entity IDs, and representation while mapping resources.
- `RendererVisualizerFrame` — adapter-owned source/revision provenance sidecar, keeping Renderer metadata out of Visualize core.

The UML coverage script now enforces these four top-level adapter files in addition to the 24 root contracts and 24 GPU/Vulkan production files. Nested proof programs remain classified as executable evidence harnesses, not production adapter contracts. No dependency direction changed: Renderer remains upstream owner of observer-relative selection and frame semantics; Visualize owns resource mapping at the boundary and backend execution; GUI.SVG remains a manifestation adapter.

**StoryBuilder boundary:** StoryBuilder retains canonical authored scene/beat identity, ordering, intent, narration/timing/provenance, and destination registration. Visualize continues to own the repo-specific Visualization Laboratory, its instrument/experiment interaction, backend evidence presentation, and local transitions. This tranche adds no parallel cinematic schema and no StoryBuilder.Core dependency.

Source changes are on Visualize `development`; exact-head Pages, build/test, Capsule Clinic, observer presentation, and Sith Policy runs are queued/pending at the time of this entry. Pages deployment remains explicitly gated and is not authorized.

**Next:** document the proof programs and sample runners as executable evidence contracts, then give the test suite its own behavior map. Keep GPU claims bounded to the specific software/native proof paths actually exercised.

---
