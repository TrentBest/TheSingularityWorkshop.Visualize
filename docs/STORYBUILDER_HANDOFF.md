## Exporter-to-browser WebGPU host proof — exact-head green — 2026-12-17

**Current Visualize development head:** [`0ebb9e6d772e6404b1afff4b28c52e1598b90af9`](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/0ebb9e6d772e6404b1afff4b28c52e1598b90af9).

The first browser frame-envelope backend now has a runnable HTML host and an exporter-backed deterministic fixture:
- `samples/ArrayFirstWorkload/FrameEnvelopeGenerator` constructs a real `VisualizerFrame`, geometry/material catalog, and source provenance, then calls `VisualizerFrameSubmissionExporter.Export`.
- `samples/ArrayFirstWorkload/WebGpuRunner/visualizer-frame.html` lets a browser host load that exact JSON file, obtain/configure its WebGPU device/canvas context, and ask Visualize to submit the first command.
- `browser-webgpu-backend.mjs` owns the one-draw pipeline, uniform data, revision-aware geometry buffers, diagnostics, and its own buffer disposal. The host owns device/context acquisition/configuration and teardown.
- The build workflow generates the C# envelope, passes the exact output through `parseVisualizerBrowserSubmission`, asserts source/revision/entity/part/resource/draw fields, and uploads `visualizer-browser-frame-envelope`.

**Exact-head workflows all completed successfully:**
- [Build and test Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49979193854) — .NET build/tests, C# exporter generation, browser decoder integration, browser module syntax/behavior tests, GUI.SVG package proof, Vulkan software-transfer proof, and Drone construction-frame proof.
- [Observer-driven Renderer → Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49979193770) — success.
- [Capsule Clinic Renderer proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49979193766) — success.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49979193737) — success.

**Evidence limits:** this proves the C# exporter → browser decoder path and validates the WebGPU backend's intended calls against a mocked device. The new HTML page has not yet been run in a real browser for a pixel/readback artifact. The first GPU slice supports one non-instanced indexed draw without depth, multi-command composition, clipping, retained-image pixel payloads, or resize/device-loss recovery. The generator's frame is a deterministic Visualize fixture, not a live Renderer-adapted frame. No physical-GPU or performance claim is made.

**Pages artifact:** [run 49979160728](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49979160728) successfully assembled the Pages artifact containing the sample host page; its deploy job was skipped by the explicit gate. No live Pages deployment is claimed.

**Cross-repository boundaries:** Renderer `development` is at [`df50701`](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/df50701d7aaeec2a0b8c52a592923f4235d57c49), a documentation-only alignment commit after the verified `331444e` scheduler checkpoint. The one-index/one-bucket membership-fenced scheduler is still not an atomic observer/source/multi-bucket publication envelope. StoryBuilder `development` is at [`2c84533`](https://github.com/TrentBest/StoryBuilder/commit/2c845336b99aa81f2509cb2b33389935a7f79554); its roster registration of Renderer’s Observer’s Edge is not the Visualize-authored manifest. The exact canonical v1 manifest bytes, scene/revision identity, and digest for **The Image Is Current; the World Is Not Rebuilt** remain outstanding; the Visualize five-beat arrival remains proposed, not canon.

Visualize still has four branches: `development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`. The two additional branches remain untouched pending owner direction.

No live deployment, merge, release, package publication, `master` mutation, or branch deletion occurred.

---

## First browser WebGPU indexed-draw backend — 2026-12-17

**Implementation checkpoint:** Visualize `development` head [`36b64815b2a8e1019012ec781141c1e202cd5d24`](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/36b64815b2a8e1019012ec781141c1e202cd5d24).

Visualize now has `samples/ArrayFirstWorkload/WebGpuRunner/browser-webgpu-backend.mjs`, a first GPU consumer for the immutable `visualize.browser-submission.v1` envelope. The host supplies a device, configured canvas context, and surface format. Visualize creates the shader/pipeline, revision-aware geometry vertex/index buffers, uniform data for world/view/projection and linear material color, and submits one indexed non-instanced draw. The backend returns source/resource/entity/part diagnostics and disposes only its own buffers. It deliberately rejects instanced commands rather than silently drawing incorrect results.

**Exact-head validation all passed:**
- [Build and test Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978676961) — .NET build/tests, browser syntax and behavior tests, GUI.SVG package proof, Vulkan software-transfer proof, and Drone construction-frame proof.
- [Observer-driven Renderer → Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978676941) — success.
- [Capsule Clinic Renderer proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978676959) — success.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978676979) — success.

The new browser backend tests use a mocked WebGPU device. This verifies command encoding intent and Visualize-owned buffer lifecycle, not browser execution or pixels. There is not yet a runnable HTML host consuming C# exporter output, a browser readback/pixel artifact, depth/clipping, instancing, multi-command composition, retained-image payload resolution, or resize/device-loss recovery. The Array-First and Starbase 01 runners remain separate demonstrations and are not yet wired to this envelope.

**Cross-repository source boundary:** Renderer `development` has since advanced to [`df50701`](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/df50701d7aaeec2a0b8c52a592923f4235d57c49), a documentation-only alignment commit after the verified scheduler checkpoint `331444e`. The scheduler remains a one-index/one-bucket membership-fenced admission primitive, not an atomic observer/source/multi-bucket frame publication envelope. Visualize must not infer horizon/bucket identity or published freshness from a plain frame or scheduler admission.

StoryBuilder `development` is now at [`2c84533`](https://github.com/TrentBest/StoryBuilder/commit/2c845336b99aa81f2509cb2b33389935a7f79554), which registers Renderer’s separate Observer’s Edge experience in its roster. This is not the requested Visualize-specific authored manifest. The exact canonical v1 manifest bytes, scene/revision identity, and digest for **The Image Is Current; the World Is Not Rebuilt** remain outstanding; the five-beat Visualize arrival remains proposed, not canon. Do not substitute Observer’s Edge, the Laboratories opening, or the Physics Observatory scene.

No live Pages deployment, merge, release, package publication, `master` mutation, or branch deletion occurred.

---

## Float32 upload-boundary validation and exact-head CI — 2026-12-17

**Current Visualize development head:** `435c5408efe51883c34d7f9c53b0ad44cba2e909`.

The browser-side `visualize.browser-submission.v1` decoder now rejects values that are finite JavaScript doubles but become infinity when converted to the envelope's declared float32 layouts. Geometry positions, transforms, observer vectors, and material/instance colors are checked for finite float32 representability before the immutable snapshot is returned. The geometry diagnostic now explicitly identifies the float32 requirement. Regression coverage includes overflowing geometry positions and view-matrix values.

**Exact-head workflows all completed successfully:**
- [Build and test Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978097830) — build/test, browser module and behavior contracts, GUI.SVG package proof, Vulkan software-transfer proof, and Drone construction-frame proof succeeded.
- [Observer-driven Renderer → Visualize presentation](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978097760) — success.
- [Capsule Clinic Renderer proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978097806) — success.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978097886) — success.
- [Pages artifact build](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49978098085) — artifact build succeeded; deployment was skipped by the explicit `workflow_dispatch` + `deploy: true` gate. No live Pages deployment is claimed.

The browser decoder remains a CPU-side validation/transport boundary, not a WebGPU backend. The actual WebGPU consumer, host-supplied surface, shader/pipeline, GPU buffer uploads, indexed draw, pixel evidence, and explicit surface/device lifecycle remain outstanding. Do not conflate the separate Array-First shared-array runner with rendering this Visualize frame envelope.

**StoryBuilder:** the Visualize-specific authored scene still requires StoryBuilder's exact canonical v1 manifest bytes, scene/revision identity, and SHA-256 digest before the five-beat arrival can be treated as canon. Keep the proposal separate from other Experiences' authored scenes.

**Renderer:** the browser envelope does not create Event Horizon or named bucket identity. Renderer remains authoritative for observer-relative policy; the complete immutable multi-bucket frame-batch publication contract is still an integration prerequisite for persistent bucket assembly.

No deployment, merge, release, package publication, `master` mutation, or branch deletion occurred.

---

## Exact-head validation and decoder immutability — 2026-12-16

**Current Visualize development head:** `d27093d739c3f710f384f8dfba28d6ab8bcaac22`.

The browser-side `visualize.browser-submission.v1` decoder now returns a detached, deeply immutable snapshot after validation. Regression coverage mutates the original caller-owned source, view, command, geometry, and instance data after parsing and verifies the returned snapshot remains unchanged and frozen. The exact-head Build/test workflow includes both `node --check` and the Node regression suite.

**Exact-head workflows all completed successfully:**
- [Build and test](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49971712437) — build/test, GUI.SVG package proof, Vulkan software-transfer proof, and Drone construction-frame proof succeeded.
- [Observer-driven Renderer → Visualize presentation](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49971712492) — success.
- [Capsule Clinic Renderer proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49971712497) — success.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49971712471) — success.
- [Pages artifact build](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49971712984) — build succeeded; deploy was skipped by the explicit `workflow_dispatch` + `deploy: true` gate. No live Pages deployment is claimed.

**Renderer integration boundary:** Renderer `development` is now at `331444e99bb2a8c4812670df2e3aabd0cae417d6`. Its scheduler carries the exact immutable membership snapshot used to produce a due admission's member list, together with its refresh ticket; the host retains that snapshot through preparation and passes it unchanged to membership-fenced completion. Not-due reuse avoids member enumeration, and invalidation races request retry. This closes an important one-index/one-bucket cohort race, not the atomic multi-bucket observer/source/frame publication envelope. Visualize must not infer Event Horizon or bucket identity, disposition, or command ownership.

**StoryBuilder:** issue [#32](https://github.com/TrentBest/StoryBuilder/issues/32) remains open. The canonical `storybuilder.authored-scene-beat.v1` consumer contract is available, but the exact authored Visualize manifest for **The Image Is Current; the World Is Not Rebuilt**—manifest bytes, scene/revision identity, and SHA-256 digest—has not yet been returned. The five-beat sequence remains proposed, not canon; the Laboratories and Physics proposals are distinct and are not substitutes.

**Delivery and governance:** Pages artifact assembly is verified; deployment remains gated. The branch inventory is exactly `development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`. The two additional branches remain preserved pending explicit disposition. No merge, release, package publication, `master` mutation, branch deletion, or Pages deployment was performed.

---

## Exact-head integration closure — 2026-12-16

**Current Visualize development head:** `e1a54cbda1c3dbc4f4c180baab94f82afb8bf2b3`. The browser submission decoder, regression-fixture isolation correction, and prior CPU transport documentation are present at this head.

**Exact-head validation is now fully green:**
- [Build and test #2234](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49964841873) — success, including build/test, GUI.SVG package proof, software-Vulkan transfer proof, and the Drone Construction frame integration proof.
- [Observer-driven Renderer → Visualize presentation #1312](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49964841906) — success.
- [Capsule Clinic Renderer proof #1082](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49964841914) — success.
- [Sith Policy #1030](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49964841899) — success.
- [Pages artifact build #529](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49964842204) — artifact build and upload succeeded; deploy was skipped by the explicit manual-deployment gate. This is not a live Pages deployment.

The Drone Construction proof was initially red against Renderer before its membership-snapshot documentation correction. Only that failed job was rerun. The rerun checked out current development sources, restored and serially built the proof dependency graph, generated the committed Renderer → Visualize → GUI.SVG frame snapshot, verified its deterministic frame and provenance manifest, and uploaded the evidence artifact. All steps completed successfully.

**Renderer boundary:** Renderer development head `3384b344810a19c422e23529c368381ccde293cc` has immutable per-bucket membership snapshots and membership-fenced refresh acceptance; its own Build/test/package, CiAi evidence, and Sith Policy checks passed. This still is not the complete observer/frame/multi-bucket publication envelope. Visualize must not synthesize Event Horizon or bucket identities, command ownership, or disposition policy. The construction-frame proof validates the existing integration path; it does not prove the missing authoritative bucket-batch contract or a persistent GPU bucket compositor.

**Browser backend boundary:** the browser-side `visualize.browser-submission.v1` decoder is strict CPU-side transport validation with Node regression tests in CI. It does not create WebGPU buffers, submit GPU work, resolve retained-image pixel payloads, maintain revision-aware GPU caches, or establish physical-GPU performance. The next backend slice remains a host-supplied WebGPU surface/device and one real indexed draw, followed by revision-aware reuse, instancing, depth/clipping, retained-image payload resolution, pixel evidence, and explicit resize/device-loss/disposal lifecycle ownership.

**StoryBuilder:** the canonical `storybuilder.authored-scene-beat.v1` consumer contract remains available. The exact authored Visualize scene export for **The Image Is Current; the World Is Not Rebuilt**—manifest bytes, scene/revision identity, and SHA-256 digest—remains outstanding. The five-beat sequence is still proposed, not canon. No competing local narrative schema or substitute Laboratories/Physics scene is introduced.

**Delivery and governance:** Pages artifact assembly is verified; deployment remains gated behind explicit `workflow_dispatch` with `deploy: true`. No deployment, merge, release, package publication, `master` mutation, or branch deletion was performed. The two additional experience/architecture branches remain preserved pending explicit branch disposition.

---

## Current engineering checkpoint — 2026-12-16

**Development checkpoint:** `bb6818a0ef5b6c04ebfe3b1d8ef6ac02865646dd` (documentation update; the implementation commits immediately preceding it are `f5e5825`, `31fb735`, `30086e0`, `e33382c`, and `89f789f`).

**New browser transport implementation:** Visualize now has `VisualizerFrameSubmissionExporter` in `src/GPU` and focused tests in `tests/TheSingularityWorkshop.Visualize.Tests`. It emits versioned `visualize.browser-submission.v1` JSON after resolving/validating the frame against the host resource provider. The envelope retains ordered commands, logical resource IDs and revisions, geometry/material/instance snapshots, representation, semantic entity/part IDs, retained-image composition provenance, and generic source provenance. Layout and matrix conventions are documented in [GPU Backend Implementation](GPU_BACKEND_IMPLEMENTATION.md) and [the exporter UML](UML/VisualizerFrameSubmissionExporter.cs.md).

**Evidence status:** build/test run [#49695356678](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49695356678) and Renderer/Capsule Clinic proof runs are queued for implementation checkpoint `89f789f`; no result is claimed yet. The subsequent documentation commits are newer than that queued run and require their own exact-head validation. Earlier exact-head validation on `b7bfdbc` passed all five workflows, including Pages artifact assembly/upload; the deploy job was skipped by design.

**Remaining backend work:** this exporter is a CPU transport seam, not the browser WebGPU backend. There is still no WebGPU consumer that decodes this envelope, uploads changed resource revisions, submits the actual adapted Renderer frame, or proves browser pixels/resize/disposal. The Starbase 01 sample remains a separate procedural scene and does not yet consume the envelope. Renderer retains observer-relative policy; Visualize owns manifestation and backend execution; host/Experiences own camera/input/focus/lifecycle; Physics owns physical collision/contact.

**StoryBuilder:** the canonical `storybuilder.authored-scene-beat.v1` contract/schema/model/exporter remain available. The exact authored export for **The Image Is Current; the World Is Not Rebuilt** is still outstanding. Its five beats remain proposed, not canon; Visualize will not substitute the Laboratories or Physics proposals.

**Boundaries:** work remains on `development`. No merge, release, package publication, `master` mutation, branch deletion, or Pages deployment was performed. The Pages workflow still requires explicit manual dispatch with `deploy: true`.

---

## Current engineering checkpoint — 2026-12-15

**Exact Visualize development head:** `0d03a083993ebf8120f8878e649613243558d45e`. This is the current `development` branch head at this checkpoint.

**Exact-head validation is green:**
- [Build and test #2211](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49499069707) — build/test, coverage, GUI.SVG integration, Renderer/Vulkan transfer proof, Laboratories scene evidence, and cross-consumer construction-frame proof passed.
- [Observer-driven Renderer → Visualize proof #1289](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49499069695) — passed.
- [Capsule Clinic Renderer proof #1059](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49499069593) — passed.
- [Sith Policy #1005](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49499069604) — passed.
- [Pages workflow #513](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49499070942) — artifact assembly, cinematic/lab-console checks, Starbase geometry/observer checks, UML coverage, Jazz Hands stamping, and artifact upload passed. The deploy job was **skipped by design**: this run was a push, while `.github/workflows/pages.yml` requires an explicit `workflow_dispatch` on `development` with `deploy: true`. No live deployment is claimed or performed.

**StoryBuilder contract state:** the canonical `storybuilder.authored-scene-beat.v1` contract, schema, C# model, and deterministic exporter are available on StoryBuilder `development`. Visualize's consumer parser hardening and regression tests are included in this green head. The exact StoryBuilder-authored export for **The Image Is Current; the World Is Not Rebuilt** remains outstanding; its five beats remain proposed, not canon. Visualize is waiting for the exact manifest bytes, scene/revision identity, and digest before pinning the authored sequence to its Laboratory Console.

**Remaining implementation seam:** the C# Renderer adapter, backend-neutral frame/resource contracts, CPU/SVG backend, and native software-Vulkan evidence exist. The reusable browser WebGPU backend/host that consumes the adapted `VisualizerFrame`, logical resource catalog, and Renderer provenance sidecar does not yet exist. Starbase 01 remains a separate procedural WebGPU consumer. Renderer retains observer-relative selection; Visualize owns presentation execution; the experience host owns camera/input lifecycle; Physics owns physical collision/contact.

**Safety/branch boundary:** work remains on `development`. No merge, release, package publication, `master` mutation, branch deletion, or Pages deployment was performed. The Pages artifact is ready for review, but publishing requires the explicit manual deployment input described above.

---

## Current engineering snapshot — 2026-12-12

**Visualize implementation checkpoint:** `9bd7e598c4c62c9dab810d24762514ef2aed8b6b` (the development head immediately before this handoff refresh).

**Current Starbase 01 consumer slice:** the browser WebGPU sample contains the exterior survey, spatially connected open hangar shell, Shuttle 07 placeholder, stable station/hangar/shuttle assembly identities, and a host-controlled observer-frame API carrying explicit pose, projection, coordinate-space identity, and drawing-buffer viewport. The hangar preset is bounds-checked and observer interpolation endpoints/continuity are tested. The sample now also includes a bounded first-person camera walkabout: WASD/arrow movement, click-drag look, normalized diagonal speed, an authored hangar envelope, and a capped frame delta. It is explicitly camera navigation only—not Physics locomotion, collision/contact, docking/flight simulation, or a live Renderer-driven frame. See [Starbase sample README](../samples/Starbase01/WebGpuRunner/README.md) and consumer acceptance [Visualize #58](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/58).

**Validation status at this checkpoint:** the exact-head Build/test, Renderer observer proof, Capsule Clinic proof, and Sith Policy runs have now completed successfully for `9bd7e598c4c62c9dab810d24762514ef2aed8b6b`: [Build/test #2018](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49011525584), [Renderer observer proof #1096](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49011525596), [Capsule Clinic proof #866](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49011525571), and [Sith Policy #809](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49011525578). The Starbase walkabout is therefore covered by the exact-head build/test and the source-importing observer proof. This does not establish Pages artifact assembly, public deployment, or live-route behavior; the Pages artifact status remains separate below. The deploy job requires an explicit manual dispatch with `deploy: true`; no live Pages deployment is claimed or initiated.

**Prior verified baseline:** the exact previous Visualize head `9313d86b94dd8fea25539d659936426152e43ebd` passed [Build/test #48481601376](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48481601376), [Renderer observer proof #48481601367](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48481601367), [Capsule Clinic proof #48481601419](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48481601419), and [Sith Policy #48481601374](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48481601374). [Pages artifact #48481601807](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48481601807) passed cinematic/lab-console checks, 14 Starbase geometry/camera/observer tests, inline host-module syntax/API checks, UML coverage, artifact assembly, Jazz Hands stamping, and upload; its deploy job was skipped.

**Native evidence boundary:** the optional Vulkan path has device/buffer execution, indexed-instanced depth-tested pixel output, and same-queue compute-to-render proof on Mesa lavapipe. This is software-Vulkan correctness, not named physical-GPU performance or AnyApp/WPF host presentation. The Laboratories specimen is an illustrative educational-model fixture, not physical telemetry or calibrated-instrument evidence. The Renderer adapter proof is separate from the Laboratories-backed Vulkan harness; do not describe the latter as a live Renderer-driven Vulkan scene.

**Next Visualize slices:** ConstructorBots road alternatives and deterministic contact-sheet evidence are tracked in [#57](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/57); the Laboratories semantic-scene-to-Vulkan proof is tracked in [#56](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/56). Lighting remains a separate data/invalidation-first workstream in [#4](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/4). Physics-owned environmental fields remain coordinated through [#35](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/35), [#18](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/18), and [Physics #72](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/72).

**Next native gate:** an opt-in AnyApp-owned WPF presentation surface and lifecycle, followed by a named physical-GPU Moniker trial. AnyApp owns the WPF dispatcher/window/surface lifecycle, DPI/resize, focus/input, visibility/suspend, shutdown, consent, and fallback policy. Visualize owns backend execution, command/resource lifetime, and rendering diagnostics. Renderer continues to own observer-relative work selection. Graphics presentation remains separate from AnyApp's general-purpose GPU-compute capability. At the last AnyApp check, development head `adb1c2fc89555530612b7ed113fa3a4ec0a44cb0` had passing .NET build, CiAi evidence, and Pages artifact build; Pages deployment was skipped. Sith Policy failed because `fix/bridge-origin-allowlist` and `integration/ciai-repository-contract` remain alongside `development` and `master`. No branches were deleted.

**StoryBuilder boundary:** Visualize consumes StoryBuilder's shared cinematic/navigation contracts and is tracking canonical authored scene/beat semantics in [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32). Visualize's local five-beat arrival and Starbase sample remain local portrayal, not a competing scene schema or canon. StoryBuilder owns stable authored scene/beat identities, order/revision, narrative grammar, provenance, and destination continuity; Visualize owns its local instrument registry, scene composition, backend execution, and evidence presentation.

**Branch/review status:** Visualize currently has `development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`. Draft PRs [#48](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/pull/48) and [#55](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/pull/55) remain open. No branch has been deleted, no PR has been merged or closed, and `master` has not been mutated.

**Delivery boundary:** Visualize is non-packable and is delivered as an FSM_COS-composed MicroBundle capability, not a NuGet package. The Pages workflow builds an artifact and requires explicit manual authorization to deploy. No deployment, merge, release, package publication, or branch deletion is implied by this handoff.

## Visitor identity

Visualize is the **Visualization Laboratory**: the place to inspect what presentation execution actually does, compare distinct execution paths, and see the evidence boundary between a browser experiment, a .NET-generated artifact, and device-backed rendering.

It should not be introduced as a finished general-purpose GPU renderer. The lab's job is to make the work observable and let visitors experiment without confusing a demonstration with production capability.

## StoryBuilder shared-contract alignment

Visualize adopts StoryBuilder's [Cinematic Pages Experience Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/CINEMATIC_PAGES_EXPERIENCE_CONTRACT.md) and [Repository Cinematic and Navigation Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/REPOSITORY_CINEMATIC_AND_NAVIGATION_CONTRACT.md). Its primary interaction mode is **domain-specific instrument / direct manipulation**, not FPS or point-and-click movement. The five beats explain the laboratory, its ownership boundary, the distinct CPU/SVG, browser WebGPU, and native Vulkan paths, bounded proof, and the handoff into Primitive Lab. The local authored sequence remains presentation copy, not a competing StoryBuilder scene/beat schema; Visualize has recorded its consumer requirements in [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32) and its ecosystem role in [StoryBuilder #21](https://github.com/TrentBest/StoryBuilder/issues/21).

The current opening is silent by design, caption-complete, user-paced, skippable with Escape, replayable, keyboard-operable, and reduced-motion aware. The Primitive Lab remains a browser JavaScript/SVG teaching experiment, not the C# backend. Starbase 01 is now a browser WebGPU exterior survey with a connected hangar-bay interior, Shuttle 07 placeholder, and host-controlled observer-frame entry point; it is not player locomotion, a simulated planet, Physics-authoritative state, a raWWar avatar handoff, or a live Renderer-driven frame. No audio playback integration is claimed; touch acceptance and a persistent return-to-StoryBuilder-atlas control remain follow-up visitor-experience work. StoryBuilder owns the destination register and eventual shared declaration schema; Visualize does not create a competing local schema.

## Arrival sequence now on development

The landing page now opens with **Make the invisible work visible**: a five-beat guided arrival that frames Visualize as the Workshop's Visualization Laboratory.

1. Arrival — Visualize turns selected presentation work into an inspectable frame.
2. Purpose — geometry, materials, instances, and draw commands become host-presentable output.
3. Composition — Renderer selects the observer-relative workload; Visualize executes it through distinct CPU/SVG, browser WebGPU, and native Vulkan paths.
4. Proof — the software-Vulkan instancing, depth, and same-queue compute-to-render evidence is linked directly; a separate Laboratories specimen card follows three stable scientific identities through the Visualize scene/frame/resource path. Physical-GPU, live-Renderer, and AnyApp limits remain explicit.
5. Handoff — visitors enter the interactive Primitive Lab.

The sequence is a modal dialog with keyboard focus kept inside while it is active. It is silent, caption-led, keyboard-skippable with Escape, manually advanceable, replayable, and respects reduced-motion preferences. It does not autoplay audio or claim that the browser lab invokes the C# backend. The Pages workflow now syntax-checks the cinematic JavaScript and runs a Node test for all five beats, the evidence-link beat, focus wrapping, skip, replay, reduced motion, Escape, and the Primitive Lab handoff. The existing lab cards—including Starbase 01—remain in the landing experience. A bounded Laboratories scene-to-pixel instrument links to [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226) and the [Vulkan specimen proof guide](../samples/VulkanTransferProof/README.md). Source assets are `docs/experience/visualize-cinematic.css` and `docs/experience/visualize-cinematic.js`.

## First interaction that works today

The current landing experience embeds **Primitive Lab — your first execution** from `samples/PrimitiveGallery/index.html`.

A visitor first receives a five-beat, silent arrival sequence, then enters Primitive Lab and can change primitive type, count, spread, size, and colour. The lab shows the generated SVG scene and its reported mark/element count and browser-side build time. The arrival can be skipped, replayed, or exited with Escape; reduced-motion preferences suppress transitions and animation.

Evidence boundary:
- This interaction is browser JavaScript + SVG. It does not call the C# Visualize assembly or its backend.
- Its build-time counter is local JavaScript generation/DOM insertion timing, not GPU timing or a benchmark.
- The separately checked-in SVG gallery outputs are generated through the C# Visualizer path; those artifacts are not the same execution path as the interactive browser lab.
- The page also links to separate WebGPU runners (Array-first and Soldier Field) and a browser lighting experiment. Those should retain their own evidence labels and browser/hardware prerequisites.

## Starbase 01: exterior survey and hangar interior

The Starbase 01 card now opens a standalone WebGPU exterior survey with a deterministic 180-point starfield, planetary backdrop, authored orbital-station mesh, and a 14-second orbit-to-hangar camera path. The station's primary hangar is a spatially connected shell with an open +Z threshold, floor markings, service rails, structural ribs, catwalks, and overhead lights. Shuttle 07 is represented by deterministic placeholder hull, wing, engine, cockpit, airlock, and pilot-seat geometry with stable component IDs. Semantic assemblies identify `station.starbase-01`, `station.hangar-bay-01`, and `station.shuttle-07`. The orbit/arrival controls remain the standalone exterior survey mode.

This is an **exterior survey plus interior geometry/observer slice**, not the completed raWWar opening. The sample exposes a host-controlled observer contract: `window.starbase01.setObserver({ position, target, up, verticalFovRadians, near, far, viewportWidth, viewportHeight })`; the host supplies pose, projection, and drawing-buffer viewport in `starbase-01.world`, while Visualize computes the view-projection matrix and renders. `enterHangar()` selects the deterministic interior pose and `returnToSurvey()` restores the orbit survey. It does not yet implement player locomotion, a player avatar/spawn, blink occlusion, airlock/cabin interaction, docking traffic, shuttle flight, Physics authority, or a live Renderer-to-WebGPU frame. The starfield and planetary sphere remain authored visual geometry, not simulated celestial bodies. The raWWar-owned design and acceptance contract remains [Starbase 01 Cinematic Opening](https://github.com/TrentBest/raWWar/blob/development/docs/STARBASE_CINEMATIC_OPENING.md), supported by the [3D implementation plan](https://github.com/TrentBest/raWWar/blob/development/docs/STARBASE_3D_IMPLEMENTATION_PLAN.md). Visualize owns this bounded rendering/sample contract; raWWar owns the world and experience progression.

- [Starbase 01 WebGPU sample](../samples/Starbase01/WebGpuRunner/)
- [Starbase 01 implementation notes and test commands](../samples/Starbase01/WebGpuRunner/README.md)
- [Planet and camera geometry source](../samples/Starbase01/WebGpuRunner/starbase-geometry.mjs)
- [Deterministic camera path source](../samples/Starbase01/WebGpuRunner/starbase-arrival-camera.mjs)
- [Host-controlled observer frame contract](../samples/Starbase01/WebGpuRunner/starbase-observer.mjs)
- [Observer bounds and continuity tests](../samples/Starbase01/WebGpuRunner/starbase-observer.test.mjs)

## Current Pages artifact and deployment readiness

The Pages workflow copies index.html, docs/, samples/, and optional assets/ into _site; validates required destinations and evidence links; stamps the Jazz Hands identity on published HTML; and uploads the Pages artifact. The five-beat cinematic behavior is covered by a Node regression test for all beats, the proof-link beat, focus wrapping, skip, replay, reduced motion, Escape, and Primitive Lab handoff.

The current development Pages content includes the Laboratories scene-to-pixel card and links to the updated compute proof and reproducible specimen guide. The workflow validator requires those exact evidence links and the local proof-guide file. The latest verified artifact build is [Pages workflow #409](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49187074898), triggered by handoff commit `8b55c0790722c89f40cd80b111cafaafdc52f434`. Its cinematic/instrument JavaScript validation, five-beat and routing tests, Starbase geometry/observer tests, inline host integration checks, UML source coverage, artifact assembly, Jazz Hands stamping, and artifact upload all passed. The deploy job was skipped; no public deployment is claimed.

- **Pages source:** present on development.
- **Cinematic source/tests:** passed in Pages workflow #409 at the exact source commit above.
- **Laboratories proof guide and current evidence links:** present and required by the Pages validator.
- **Pages artifact assembly:** successful; artifact upload completed. This verifies build/artifact assembly, not public-route behavior or visitor runtime acceptance.
- **Published deployment / public route / live visitor behavior:** not verified and not claimed.

## Next showpiece: Event-Horizon City Survey

The next domain-neutral demonstration should be a **city-scale observer survey**, not another isolated primitive gallery and not a raWWar soldier scene. It should use one stable city/block identity while the observer moves through three scales: orbital overview, district/block, and close structural detail. Renderer must own near/middle/far representation selection and horizon invalidation; Visualize must consume the selected arrays and execute the presentation.

The test should deliberately combine:
- a recognizably composed 3D city block with roads, varied building silhouettes, a landmark, and an atmospheric dusk lighting treatment;
- repeated building/window/roadside instances from compact arrays, with stable IDs across observer movement;
- near-field edits while distant cohorts retain cached representations, followed by a targeted invalidation that visibly changes only the affected horizon;
- depth-tested occlusion and the already verified same-queue compute-to-render mutation in the native Vulkan proof path;
- a CPU/SVG reference output and a separate browser/native path only where each actually consumes the shared scene data;
- a visible diagnostics overlay showing selected horizon, entity counts, changed/reused cohorts, uploaded bytes, and evidence class.

The first pass should be a deterministic Renderer-driven CPU/SVG artifact with a compelling camera composition and explicit provenance; the second should feed the same encoded geometry/instance workload to the Vulkan adapter. Do not present the existing illustrative Drone Construction overlay as authoritative simulation state, and do not claim that a Renderer-driven live scene already reaches Vulkan. A final raWWar scene, including soldiers, remains owned by raWWar as the consuming Experience.

The live branch inventory still contains `development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`. The useful architecture and cinematic work is now represented on development; draft PRs #48 and #55 have been annotated with recommendations to close the stale reviews and then manually delete their head branches. The repository remains non-compliant with the exact two-branch Sith policy until the owner completes that cleanup. No branch was deleted.

The workflow's deploy job is intentionally gated to a manual dispatch on `development` with `deploy=true`. Do not deploy or change that approval boundary as part of this handoff.

## Vulkan proof: present it as a bounded lab instrument

The Vulkan panel is an evidence instrument, not the landing-page hero and not a production-renderer claim. Its current verified observation includes:
- Mesa llvmpipe software Vulkan selected explicitly;
- a 64×64 offscreen target;
- indexed-instanced draws from Visualize-encoded 80-byte instance records;
- source-range compaction and order-independent near/far depth occlusion;
- a same-queue compute shader that writes an instance tint and a subsequent graphics draw that consumes the same buffer;
- a separate Laboratories-backed scene workload carrying the stable resistive-load, lumped-thermal-body, and electrical-meter semantic IDs through VisualizerSceneSnapshot, frame creation, resource resolution, and workload encoding;
- pixel assertions for indexed instancing, compute-to-render, and reversed depth order.

Evidence: [Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521) verifies same-queue compute-to-render; [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226) passes the Laboratories-backed four-job integration workflow. The specimen's expected 24 W demand and 120 J thermal transfer are educational-model regression values, not measured physical quantities.

The follow-up harness now validates the specimen's declared versions, provenance, instrument/channel identities, and expected observations, and writes a source-pinned manifest, raw pixel readbacks, and normalized PNGs with internal PNG round-trip validation. The workflow additionally checks manifest mappings and image/raw-byte hashes before uploading the `laboratory-scene-pixel-proof` artifact. [Build and test #1848](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47756679815) did not reach the validator or upload step because the Vulkan sample failed to compile; artifact retention therefore remains unverified pending a successful run on the corrected source.

Suggested visitor-facing framing: **“Three scientific identities survived the scene-to-frame-to-resource path; indexed Vulkan readback verified the resulting pixels.”** Show the selected adapter name and software-Vulkan evidence class beside the result. Keep physical-GPU, AnyApp/WPF, and live Renderer-to-Vulkan gates visibly pending.

## Ownership and next engineering boundary

- Renderer owns semantic identity, observer-relative representation, Event Horizon validity/invalidation, refresh decisions, and the resolved draw workload.
- Visualize owns adapter mapping, backend execution, native device resources, resource validation, and readback.
- AnyApp owns the WPF host surface, native consent/policy, dispatcher/window lifecycle, and fallback. MyVR owns OpenXR device/frame/swapchain lifecycle.
- The offscreen indexed-instancing, depth, and same-queue compute-to-render increments are pixel-verified on Mesa lavapipe inside Visualize. The Laboratories specimen is consumed through Visualize's public scene/frame/resource/workload path.
- The next native integration boundary is AnyApp's opt-in, host-owned WPF surface bridge: create/attach, resize/DPI, visibility/suspend, detach/shutdown, device/surface loss/recreation, truthful backend/adapter diagnostics, and CPU/WPF fallback. This is distinct from AnyApp's general-purpose GPU compute permission. The handoff is recorded in [AnyApp #64](https://github.com/TrentBest/AnyApp/issues/64).
- No Renderer API change is currently indicated. No physical-GPU performance, live Renderer-driven Vulkan scene, or AnyApp host presentation is claimed.

## Compute-to-render implementation checkpoint

**Verified on Mesa lavapipe:** the same-queue compute-to-render path is complete at the software-correctness level.

- Vulkan storage-buffer usage is enabled for the same 80-byte instance buffer later bound as graphics vertex/instance input.
- RenderIndexedWithComputeAsync creates the compute shader module, descriptor-set layout/pool/set, pipeline layout, and compute pipeline.
- The compute dispatch writes the first selected instance tint in-place.
- The command buffer records the explicit COMPUTE_SHADER / SHADER_WRITE → VERTEX_INPUT / VERTEX_ATTRIBUTE_READ dependency before the indexed draw.
- CreateGraphicsComputeAsync and VulkanQueueFamilySelector require one queue family with both graphics and compute capabilities.
- The sample compiles instance-tint.comp to SPIR-V and asserts that the left pixel becomes magenta while the right green instance and opaque-black background remain unchanged.

[Build and test #1812](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47723270521), Vulkan job 146315602676, verified the exact same-queue pixel result. The later [Build and test #1818](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47727240226) also passed the Laboratories-backed scene-to-pixel integration.

The remaining proof gaps are physical-GPU execution/performance, separate-queue ownership transfer and synchronization, a live Renderer-driven Vulkan scene, and AnyApp host presentation. The first proof intentionally uses one graphics+compute queue. Do not conflate this rendering path with AnyApp's general-purpose GPU compute permission.

## Links for StoryBuilder

- [Visualize Pages source](../index.html)
- [Primitive Lab source](../samples/PrimitiveGallery/index.html)
- [Primitive Lab evidence and limits](../samples/PrimitiveGallery/README.md)
- [Vulkan proof record](GPU_NATIVE_VULKAN_DEVICE_PROOF.md)
- [Vulkan implementation issue #54](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/54)
- [Laboratories scene-to-pixel issue #56](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/56)
- [Laboratories-backed Vulkan specimen guide](../samples/VulkanTransferProof/README.md)
- [StoryBuilder authored scene/beat contract coordination #32](https://github.com/TrentBest/StoryBuilder/issues/32)
- [Cinematic arrival styling](experience/visualize-cinematic.css)
- [Cinematic arrival behavior](experience/visualize-cinematic.js)
- [Pages workflow](../.github/workflows/pages.yml)
- [Starbase 01 WebGPU survey](../samples/Starbase01/WebGpuRunner/)
- [Starbase 01 implementation notes](../samples/Starbase01/WebGpuRunner/README.md)
- [raWWar Starbase cinematic contract](https://github.com/TrentBest/raWWar/blob/development/docs/STARBASE_CINEMATIC_OPENING.md)

This handoff records current implementation and evidence only. It does not authorize or perform a Pages deployment, release, package publication, merge, master edit, or branch deletion.


**Latest exact-head checkpoint (2026-12-07):** Visualize development is at `d6c2c84f323e04675077e1edf73d420dd2d5280f`. [Build and test run 47763296527](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47763296527) passed all four jobs: main build/test, Drone Construction frame proof, Vulkan software transfer proof, and GUI.SVG package proof. The Vulkan job completed its Laboratories provenance/pixel evidence upload; GitHub lists artifact `laboratory-scene-pixel-proof` (ID `16035323306`, 3,501 bytes). The Pages build [run 47763296757](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47763296757) passed cinematic JavaScript validation, five-beat/visitor-handoff tests, assembly, and artifact upload. Its deploy job was skipped. These are build/artifact-assembly results, not a published Pages deployment or live-route verification. The current exact-head Vulkan artifact is listed but was not downloaded and re-inspected during this checkpoint. All Vulkan claims remain Mesa lavapipe software correctness only.


## Message 013 — 2026-12-07

**TO:** StoryBuilder experience owner  
**FROM:** Visualize engineering  
**SUBJECT:** Visualize destination now hands off into an interactive laboratory console  
**STATUS:** Repository-owned presentation implemented; canonical StoryBuilder contract unchanged

Visualize Pages now transitions from the existing five-beat Arrival → Purpose → Composition → Proof → Handoff sequence into a fixed-viewport laboratory console. The visitor can switch among Primitive Lab, Array-first WebGPU, Soldier Field WebGPU, Starbase 01 WebGPU, and Surface Normals & Light without leaving the experience. Each selection updates the iframe, standalone fallback, execution classification, and hardware-claim readout together.

StoryBuilder continues to own shared cinematic semantics, timing/narration/provenance contracts, and ecosystem destination registration. Visualize owns this local instrument registry, laboratory composition, evidence presentation, and local transitions. No StoryBuilder code or competing shared schema was introduced.

The console links the latest exact-head software-Vulkan CI proof run 47763296527. Its claim remains limited to Mesa lavapipe correctness; the page does not claim physical-GPU performance, AnyApp presentation, or a live Renderer-driven Vulkan scene. Browser WebGPU remains visitor-device execution; the Primitive Lab and lighting study remain browser experiments.

The Pages workflow now syntax-checks the console script and runs deterministic routing tests alongside the existing cinematic tests. The deploy job remains gated behind explicit manual authorization.



## Message 014 — 2026-12-07

**TO:** StoryBuilder experience owner  
**FROM:** Visualize engineering  
**SUBJECT:** Visualize console build proof  
**STATUS:** Pages build and artifact upload passed; deploy skipped

The fixed-viewport laboratory console at Visualize source commit `e66f663d1b039bf7808061d3e0d50f96a2dea618` passed [Pages workflow run 47946926131](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47946926131). The workflow validated both JavaScript entrypoints, the five-beat cinematic and visitor handoff, instrument routing and execution classifications, required experiment destinations, Jazz Hands stamping, and the Pages artifact upload. GitHub lists the `github-pages` artifact (ID `16114909534`, 321,737 bytes); no independent artifact download or browser visual inspection is claimed.

The deploy job was skipped. This does not publish the site. The StoryBuilder ownership boundary and the software-Vulkan/browser-WebGPU evidence distinctions remain as documented in Message 013.



## Message 015 — 2026-12-08

**TO:** StoryBuilder experience owner  
**FROM:** Visualize engineering  
**SUBJECT:** Current-head validation refresh — Visualization Laboratory  
**STATUS:** Source and Pages artifact validation passed; deployment remains gated

Visualize `development` at `47001a982715d121356b43cdcd8e23595fbfd56a` passed all four jobs in [Build and test #47998043811](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47998043811): core build/test, GUI.SVG package proof, Drone Construction Renderer → Visualize → GUI.SVG frame proof, and Mesa lavapipe Vulkan software rendering. [Pages run #47998044144](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/47998044144) passed the cinematic and lab-console checks, UML source coverage, Pages assembly, Jazz Hands stamping, and artifact upload. The deploy job was skipped. The artifact build is not a deployment, live route, or browser visual inspection.

StoryBuilder remains the canonical owner of shared narrative grammar, destination registration, and continuity. Visualize remains the owner of local laboratory composition, backend execution, proof presentation, and domain claims. The local five-beat arrival and instrument console consume the shared contract; they do not create a parallel story schema. Keep the evidence labels explicit: Primitive Lab is browser JavaScript/SVG; WebGPU instruments execute in the visitor's browser when supported; native Vulkan evidence is Mesa lavapipe software correctness. The Renderer adapter proof remains CPU/SVG, and there is no claim of physical-GPU performance, live Renderer-driven Vulkan, or AnyApp/WPF host presentation.

The outstanding visitor-continuity gap remains a canonical StoryBuilder destination-register/navigation handoff and a persistent return path. Visualize has not self-registered a canonical route. No deployment, merge, release, package publication, master edit, or branch deletion was performed.

## Message 016 — 2026-12-09 exact-head continuation

The current development head is `08942b9d2e9ef125df1e09e69b8c80b2ad9a5623`. Its exact-head verification is complete:

- [Build and test #1977](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48012168510) passed core build/test, GUI.SVG package consumer proof, Drone Construction Renderer → Visualize → GUI.SVG frame proof, and Vulkan software transfer/render proof.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48012168393) passed.
- [Capsule Clinic Renderer → Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48012168566) passed.
- [Observer-driven Renderer → Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48012168479) passed.
- [Pages build #1978](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/48012169002) passed and uploaded the `github-pages` artifact (ID `16145838771`, 352,841 bytes). The deploy job was skipped. This is artifact assembly evidence, not a published route or live visitor acceptance.

The Visualize #30 contract audit now distinguishes implemented frame/resource validation from the remaining multi-target presentation seam. The current frame snapshots ordered draw commands and retained-image compositions; validates finite observer/view/projection data; and the GPU resolver validates resource and draw ranges. The backend contract reports capabilities, cancellation, disposal, timing observations, and backend-reported presentation. The unresolved work is explicit output/target correlation: source rectangle, target identity, viewport, projection transform, freshness/stale-frame behavior, and isolated per-target failure semantics. Screen-space panels and world-space projection must remain distinct target kinds, with panel layout and actual surface lifecycle owned by GUI/host. See [Visualize issue #30](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/30).

The reusable Renderer adapter remains an integration project with `IsPackable=false` and a source-checkout Renderer reference; this is an open downstream-consumption decision tracked in [Visualize issue #53](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/53), not a published package. No package version or release is implied.

StoryBuilder remains the owner of canonical destination registration, shared narrative grammar, and persistent return navigation. Visualize contributes the bounded visitor experience and evidence inventory; it does not self-register a route or define a competing scene/beat schema. The five-beat arrival and Primitive Lab remain as previously described. Deployment remains manual-gated and was not initiated.


## 2026-12-10 — Physical-GPU and environment-scene direction

The laboratory's next showcase increment is a real, locally presented Visualize frame through AnyApp on a named physical GPU. The current native Vulkan evidence includes indexed-instanced/depth-tested pixels and same-queue compute-to-render on Mesa lavapipe; this remains software-Vulkan correctness evidence, not physical-GPU performance or host presentation. AnyApp owns the native window/surface lifecycle and user consent; Visualize owns GPU execution and resource lifetime; Renderer owns observer-relative work selection. The coordinated gate is [Visualize #54](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/54) with [AnyApp #64](https://github.com/TrentBest/AnyApp/issues/64).

The next content layers are a bounded lighting instrument ([Visualize #4](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/4)) and Physics-backed environmental effects ([Visualize #18/#35](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/18), [Physics #72](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/72)). Dust, pollen, and ash are to be sourced from Physics-owned, versioned field observations; Visualize renders them and Renderer chooses observer-relative fidelity. Until those Physics observations exist and are validated, any fixture must be explicitly labelled illustrative.

For interaction, GUI should choose responsive touch/keyboard/gamepad affordances from actual runtime capability observations, while FSM_UserIO retains source-neutral semantic interaction. The touch D-pad is a GUI manifestation, not a device-specific dependency in the semantic core. See [GUI #58](https://github.com/TrentBest/TheSingularityWorkshop.GUI/issues/58) and [FSM_UserIO #4](https://github.com/TrentBest/FSM_UserIO/issues/4).

The visitor narrative remains aligned with StoryBuilder's shared cinematic contracts. The new proof should be presented as a laboratory instrument with adapter metadata, workload identity, CPU/GPU timing distinctions, and explicit evidence state—not as a blanket “GPU accelerated” claim. Pages artifact validation and live Pages deployment remain separate; no deployment is initiated by this handoff update.


## StoryBuilder authored-scene/beat v1 consumer update — 2026-12-13

StoryBuilder's canonical read-only contract is now available on `development` as `storybuilder.authored-scene-beat.v1`, with the normative JSON Schema and documented revision, beat-order, event-reference, accessibility-alternative, exact media-revision, and author-declared rights semantics. StoryBuilder.Core remains renderer/host independent. The contract is authored intent and provenance; it is not a renderer command, playback authorization, event-occurrence proof, or legal rights determination.

Visualize's existing five-beat arrival remains a local portrayal, not a competing scene schema. Visualize has posted a consumer handoff/request on [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32#issuecomment-7683854607) asking StoryBuilder to author a Visualize-specific five-beat proposal for the Visualization Laboratory. The proposed consumer slice is a strict, read-only manifest adapter that preserves exact source bytes and SHA-256, workspace/scene/revision identity, stable beat IDs/order, intent, timing, and accessible text alternatives, then maps those records into Visualize-owned scene composition and controls. The adapter must not infer renderer commands, media playback rights, accepted canon, or runtime evidence.

**Current state:** StoryBuilder authoring request posted; Visualize manifest consumer implementation not yet present. Do not claim the current local cinematic is already driven by the canonical manifest. The request does not authorize StoryBuilder source changes, package publication, Pages deployment, or media playback integration.


## 2026-12-14 — Read-only authored-scene/beat consumer foundation

Visualize now contains a repository-owned read-only adapter in `StoryBuilderAuthoredSceneBeatManifest.cs`. It accepts the canonical `storybuilder.authored-scene-beat.v1` JSON envelope, preserves the exact source bytes, computes their SHA-256 digest, and projects workspace/scene/revision identity plus authored beat identity/order, intent, timing, status, and caption/transcript/accessibility alternatives. It rejects an unknown schema identifier, missing or unknown fields, malformed UUIDs, duplicate beat/alternative identities, invalid timing, and beats that are not supplied in ascending authored order; it never silently sorts or rewrites StoryBuilder's authored sequence.

The adapter is deliberately a consumer foundation, not a replacement for StoryBuilder's normative JSON Schema validator. It does not yet bind a StoryBuilder scene to the local five-beat arrival UI. The Visualize-specific scene/revision requested in [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32#issuecomment-7683854607) has not yet been authored; the existing Laboratories proposal is a different scene and must not be repurposed. Once StoryBuilder supplies the Visualize proposal, the next slice is to pin that exact manifest snapshot and map its stable beat IDs to the existing local presentation without changing authored order or implying acceptance.

Tests cover exact-byte retention and digest, scene/revision identity, accessible text alternatives, schema-version rejection, strict unknown-property rejection, empty input, and rejection of out-of-order beats. The adapter does not infer renderer commands, playback behavior or rights, accepted canon, event occurrence, or runtime evidence. Visualize continues to own portrayal and interaction; StoryBuilder remains authoritative for authored scene semantics.


## Hyper-detailed bucketed image assembly — 2026-12-14

The defining Visualize direction is now explicit in [Bucketed Image Assembly](BUCKETED_IMAGE_ASSEMBLY.md): Renderer supplies Event Horizon + named bucket classification and due/valid/invalidation state; Visualize owns the visual manifestation and assembles the current image from fresh work plus cached bucket outputs. The display can refresh every frame while distant buckets remain resident for long intervals, subject to source/dependency changes, observer parallax/coverage, resource revisions, lighting, and freshness deadlines. Ten-minute distant refresh is an experiment, not a fixed default.

This is not yet an end-to-end implementation claim. The current Renderer `RenderFrame` / `RenderDrawCommand` adapter does not carry explicit Event Horizon and named bucket identity into Visualize work batches. The current retained-image path has an opaque source-bucket field and CPU payload/coverage planning, but not a complete GPU-resident bucket cache/compositor. This gap is raised in [Renderer #29](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29). Visualize's next proof is bucketed image assembly with independent reuse, targeted invalidation, and parallax/disocclusion gates before the dust/smoke near-field proof.


## Bucket publication gate implementation update — 2026-12-14

Visualize `development` now contains `VisualizerBucketCache<TPayload>` and focused tests. The CPU-side cache consumes an upstream horizon/bucket identity plus source, membership, resource, observer, and dependency revisions and the upstream refresh state. It retains the previous payload while replacement work is in flight, isolates bucket IDs across horizons, and rejects candidates whose generation or revision vector is stale. This is a publication-gate primitive only: it is not a live Renderer adapter, GPU-resident cache, compositor, or parallax implementation. See [Bucket Cache Publication](BUCKET_CACHE_PUBLICATION.md) and [Bucketed Image Assembly](BUCKETED_IMAGE_ASSEMBLY.md).

Renderer #29 has not yet supplied the explicit Event Horizon/bucket handoff needed to wire this cache to live frames. StoryBuilder #32 has not yet supplied the requested Visualize-specific five-beat manifest; the Laboratories seven-beat scene remains separate and will not be reused. The local scene adapter remains read-only and no authored proposal is being treated as canon.


## Current authored-scene consumer status — 2026-12-14

StoryBuilder's canonical `storybuilder.authored-scene-beat.v1` contract is published on its `development` branch. The normative contract and schema are maintained upstream:

- [Authored scene/beat contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/AUTHORED_SCENE_BEAT_CONTRACT.md)
- [Versioned JSON Schema](https://github.com/TrentBest/StoryBuilder/blob/development/contracts/authored-scene-beat.v1.schema.json)
- [StoryBuilder contract implementation commit](https://github.com/TrentBest/StoryBuilder/commit/634a324de8ca596f513eaa774e5a3aab50569c4f)

Visualize's `StoryBuilderAuthoredSceneBeatManifest` is a read-only consumer adapter. It preserves the exact exported bytes and SHA-256, scene/workspace/revision identity, authored beat identity/order, intent, timing, status, and text/accessibility alternatives. It does not promote proposed material to canon, interpret beats as renderer commands, infer runtime behavior, or grant media playback/derivative rights. The StoryBuilder schema remains the normative full-contract validator; Visualize must not fork or extend it locally.

**The Visualize-specific authored five-beat scene is still pending from StoryBuilder.** The requested progression is Arrival, Purpose, Composition/ownership, Bounded proof, and Handoff into the instrument lab, under the theme “Make the invisible work visible.” It should remain proposed/ready-for-review until explicitly accepted. The separate Singularity Laboratories seven-beat proposal is a different scene and must not be reused. Once the Visualize manifest arrives, Visualize will pin its exact bytes/digest, map the stable authored beat IDs into its existing local portrayal, and add deterministic mapping/round-trip coverage.

Visualize owns local composition, transitions, controls, accessibility behavior, and evidence presentation. StoryBuilder owns canonical narrative content, stable identities, authored order, revision, and provenance. Renderer owns observer-relative work selection; Visualize's bucket cache is a separate CPU-side publication gate and is not yet connected to an authoritative live Renderer horizon/bucket handoff. Neither authored beats nor the cache imply a rendered cinematic, GPU compositor, or public Pages deployment.

Coordination checkpoint: [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32#issuecomment-7686422046) · [Visualize #63](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/63#issuecomment-7686422476).


## Exact-head validation and visitor-delivery checkpoint — 2026-12-14

The current documented development checkpoint is `c2addf89cfad63f90e0782eeb3d707e37dbdc7b3` ([handoff refresh commit](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/c2addf89cfad63f90e0782eeb3d707e37dbdc7b3)). Its triggered validation has now completed:

- [Build and test #49204513950](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49204513950): all four jobs passed — core build/test, Drone Construction frame proof, GUI.SVG package consumer proof, and Mesa lavapipe Vulkan software transfer/render proof.
- [Observer presentation #49204513930](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49204513930): passed; generated and verified two observer-driven GUI.SVG frames.
- [Capsule Clinic #49204513979](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49204513979): passed; generated and verified the deterministic SVG and provenance manifest.
- [Pages artifact build #49204514195](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49204514195): build passed and uploaded `github-pages` artifact ID `16714435118` (378,536 bytes; SHA-256 `d3eb11f52e8440895a889a33713907b168e31f0d15162a331fa880c387d83bf8`). The deploy job was skipped. This is artifact assembly, not a public deployment or live-route/visual acceptance test.
- [Sith Policy #49204513898](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49204513898): passed.

These checks establish repeatable CPU/SVG, consumer-integration, and Mesa lavapipe software-Vulkan evidence. They do not establish physical-GPU performance, a GPU-resident bucket cache/compositor, depth-aware parallax/disocclusion, Physics-backed near-field dust/smoke, or a live Renderer Event Horizon/bucket handoff. The exact upstream classification handoff remains pending in [Renderer #29](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29); the latest Visualize request is [comment 7684857289](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29#issuecomment-7684857289). The Visualize-specific StoryBuilder five-beat manifest also remains pending; see [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32#issuecomment-7686422046).

The repository currently has four branches: `development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`. Sith Policy passed, but that must not be represented as proof that the preferred two-branch inventory has been achieved. No branches were deleted; owner review/cleanup remains outstanding. No deployment, merge, release, or package publication was initiated.


## Exact-head verification refresh — 2026-12-14

The handoff checkpoint commit `bec01433e85f9b58d48b4e0b1e800df576582789` has now completed its own triggered validation:

- [Build and test #49205961439](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49205961439): all four jobs passed — core build/test, Drone Construction Renderer → Visualize → GUI.SVG frame proof, GUI.SVG package-only consumer proof, and Mesa lavapipe Vulkan software transfer/render proof. The run also passed the Renderer policy-to-WebGPU lab contract, deterministic array-first workload, browser WebGPU contract checks, Renderer tri-view identity/order/SVG outputs, environment-scene identity/movement, three city material skins, MyCity block revision/identity, tactical-map semantic identities, and Extremus crowd-instance SVG/provenance checks.
- [Observer-driven presentation #49205961438](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49205961438): passed; generated and verified two observer-driven GUI.SVG frames.
- [Capsule Clinic #49205961505](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49205961505): passed; generated and verified the deterministic SVG and provenance manifest.
- [Sith Policy #49205961473](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49205961473): passed.
- [Pages artifact build #49205961689](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49205961689): build passed, including cinematic and instrument routing tests, Starbase geometry/observer and host integration checks, UML source coverage, Pages assembly, and Jazz Hands stamping. It uploaded `github-pages` artifact ID `16714651203` (379,189 bytes; SHA-256 `9852f95f036630671aa4eb9cd72ab9450705d600d1b9ca048a3c581ea9318f27`). The deploy job was skipped. This is artifact assembly, not public deployment or live visitor acceptance.

All jobs and steps in these five runs completed successfully. The artifact was built from `development` at the exact `bec01433` head. The branch inventory remains four branches (`development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`); the Sith Policy pass does not mean the preferred two-branch inventory is achieved.

No new StoryBuilder #32 authored-scene response or Renderer #29 Event Horizon/bucket contract was present at this checkpoint. The Visualize-specific five-beat manifest and authoritative Renderer horizon/bucket handoff remain external inputs. The CPU bucket publication gate is not yet connected to a live Renderer batch and does not imply a GPU-resident cache/compositor, depth-aware parallax/disocclusion, Physics-backed dust/smoke, or near-field microdetail. No deployment, merge, release, package publication, or branch deletion was initiated.



## Exact-head verification refresh — 2026-12-14 (5e32a04)

The handoff documentation commit `5e32a04b0e73c466b0056ae6130c38d30421ec2c` has now completed its exact-head validation:

- [Build and test #49207695029](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49207695029): all four jobs passed — core build/test, Drone Construction Renderer → Visualize → GUI.SVG frame proof, GUI.SVG package-only consumer proof, and Mesa lavapipe software-Vulkan transfer/render proof. The core build's generated evidence includes Renderer-selected frame output, tri-view identity/order, deterministic environment and city fixtures, material skins, MyCity revisions, tactical-map identities, and crowd-instance SVG/provenance.
- [Observer-driven presentation #49207694993](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49207694993): passed.
- [Capsule Clinic #49207694958](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49207694958): passed.
- [Sith Policy #49207694983](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49207694983): passed.
- [Pages artifact build #49207695355](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49207695355): build and upload passed; artifact ID `16714229794`, 381,251 bytes, SHA-256 `1e64a913c89eefe24cb4448ecfc1cedbc547f24eebad5af57631b7ff81941acc`. The deploy job was skipped. This is a verified Pages artifact, not a public deployment or live-route acceptance.

The build/test, observer, Capsule Clinic, Sith Policy, and Pages runs are all complete and successful. The software Vulkan result remains Mesa lavapipe evidence, not physical-GPU performance. The Pages artifact does not imply a live deployment.

The Visualize-specific five-beat authored-scene proposal remains pending from [StoryBuilder #32](https://github.com/TrentBest/StoryBuilder/issues/32). The latest StoryBuilder thread still contains the request and the separate Laboratories proposal; the latter is not a substitute. Renderer #29 now has a detailed consumer-gap investigation in [comment 7686937249](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29#issuecomment-7686937249), but no authoritative Event Horizon + named-bucket frame/batch contract has yet been supplied. The CPU bucket publication gate therefore remains a standalone primitive, not a live Renderer integration or GPU-resident compositor.

The branch inventory remains four branches: `development`, `master`, `architecture/visualize-microbundle-delivery`, and `experience/visualize-cinematic-arrival`. No branches were deleted. No merge, release, package publication, or Pages deployment was initiated.


## Exact-head verification and Renderer design handoff — 2026-12-14 (f808a96)

Visualize `development` at [`f808a96`](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/f808a96ef5b15c161bf6e6fc7567a32c168ee97f) has completed all five triggered workflows successfully:

- [Build and test #49210212402](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49210212402) — success.
- [Observer-driven presentation #49210212324](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49210212324) — success.
- [Capsule Clinic #49210212326](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49210212326) — success.
- [Sith Policy #49210212296](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49210212296) — success.
- [Pages artifact build #49210212626](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49210212626) — success; uploaded `github-pages` artifact ID `16715814275`, 380,483 bytes, SHA-256 `f916ead205b93dc912484d443f30504d66092b75ce94a7ae7b9f4c2b291a13d8`. Deploy was skipped. This is a verified artifact, not a public deployment or live-route acceptance.

A new Renderer design proposal now exists: [Observer-to-frame bucket provenance contract](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/OBSERVER_FRAME_BUCKET_CONTRACT.md), Renderer commit [`6f8e34c`](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/6f8e34c57b90141ab97dfbfc90c61a789f436ac7). It proposes an immutable batch around one shared `RenderFrame`, carrying stable observer/horizon/bucket identities, independent source/observer/membership revisions, immutable refresh/reuse/invalidated/pending disposition, and frame-local command association. Renderer explicitly labels this a design proposal, not a public API or implementation. Its remaining gates include command ownership/overlap semantics, disposition lifecycle, stale observer/source rejection, and acceptance tests. Visualize will not fabricate upstream IDs or wire its CPU publication cache until the authoritative contract is implemented and tested.

StoryBuilder #32 still has not supplied the requested Visualize-specific five-beat authored manifest. The separate Laboratories seven-beat proposal remains a different scene and will not be reused. Visualize's read-only manifest adapter and local five-beat portrayal remain separate until StoryBuilder authors the exact proposal.

The latest exact-head evidence remains CPU/SVG integration and Mesa lavapipe software-Vulkan correctness. It does not establish physical-GPU performance, GPU-resident bucket composition, depth-aware parallax/disocclusion, Physics-backed dust/smoke, or near-field microdetail. Branch inventory remains four (`development`, `master`, `architecture/visualize-microbundle-delivery`, `experience/visualize-cinematic-arrival`); no branches were deleted. No Pages deployment, merge, release, package publication, or branch deletion was performed.


## Renderer consumer-semantics clarification — 2026-12-14

Renderer responded to Visualize's four acceptance questions in [issue #29 comment 7687872614](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29#issuecomment-7687872614). The design proposal now defines exactly-one-bucket command ownership (including explicit zero-command empty buckets), five mutually exclusive dispositions with only `refreshed` and `valid-reuse` publishable, atomic source/observer revision checks, and invalidation of both old and new membership generations when a member moves. Renderer states this remains a design proposal, not a public API or implementation. Its latest docs-only proposal commit [23c7b1d](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/23c7b1d6ed17411205e5eca91abd1c4a17660962) passed Build/test/package, CiAi evidence, and Sith Policy.

Visualize reviewed and recorded the clarification; the next legitimate integration gate is Renderer-owned acceptance tests followed by implemented immutable batch types. Visualize will not infer bucket owners, fabricate identities, or treat local cache publication as proof of an upstream batch commit. The Visualize-specific StoryBuilder five-beat authored manifest remains pending; the Laboratories seven-beat proposal remains a separate scene and is not reused.

For Visualize commit [72ac0a6](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/72ac0a6baed0c1a14b3e5238b665bc2c27b82679), Capsule Clinic, Pages artifact build, and observer-driven presentation have completed successfully. Build/test and Sith Policy were still queued/in progress at the latest poll; do not record the exact head as fully green until those runs complete. Pages deploy remains skipped. The branch inventory remains four branches (`development`, `master`, `architecture/visualize-microbundle-delivery`, `experience/visualize-cinematic-arrival`). No deployment, merge, release, package publication, or branch deletion occurred.


## Latest integration and workflow checkpoint — 2026-12-14 04:57Z

The exact-head workflows for Visualize commit [72ac0a6](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/72ac0a6baed0c1a14b3e5238b665bc2c27b82679) have now all completed successfully:

- [Build and test #49214265425](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49214265425) — success.
- [Observer-driven presentation #49214265409](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49214265409) — success.
- [Capsule Clinic #49214265390](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49214265390) — success.
- [Sith Policy #49214265395](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49214265395) — success.
- [Pages artifact build #49214265717](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49214265717) — success; artifact ID `16718212054`, `github-pages`, 382,015 bytes, SHA-256 `9246bb4d12f1fba0e87fa59ea65cd51af37f5fa0954d11aa19247ac7070b16e8`. Deploy was skipped. This is a verified Pages artifact, not a public deployment.

For the later documentation commit [dc009d9](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/dc009d924d00a497f9af7119057de11bc6fe38d9), the observer-driven presentation workflow is successful, while Build/test, Capsule Clinic, Sith Policy, and Pages artifact build remain queued/pending at the latest poll. Do not mark this newer documentation head fully green until all four finish.

Renderer's latest consumer reply also records that the underlying bucket primitive now exposes completion/reuse gates through `TryCompleteRefresh` and `TryRecordReuse`. This is meaningful upstream progress, but the immutable observer/horizon/bucket frame-batch contract remains a proposal; the reply explicitly calls for acceptance tests before public types. Visualize's cache remains a local CPU publication gate and is not wired to those Renderer methods or authoritative batch provenance. The integration gate is unchanged: wait for the Renderer-owned immutable batch types and acceptance tests, then implement a narrow read-only adapter.

StoryBuilder #32 still has no Visualize-specific five-beat manifest. Keep the separate Laboratories seven-beat proposal out of this scene. No Pages deployment, merge, release, package publication, or branch deletion occurred.


## StoryBuilder v1 consumer contract checkpoint — 2026-12-15

StoryBuilder has now reported that `development` contains its canonical `storybuilder.authored-scene-beat.v1` consumer contract, schema, C# model, and deterministic read-only exporter. The reported contract covers stable logical scene/beat identity, scene revision and supersession, authored beat order and intent, optional timing, caption/transcript/accessibility alternatives, event links, exact visual-asset revisions, and author-declared rights provenance.

Visualize's strict v1 consumer parser is already in place. It retains the exact exported bytes and SHA-256 digest, then projects authored identity, order, intent, timing, status, and text alternatives without assigning runtime behavior. Visualize remains a consumer: it does not create a local narrative schema, author canonical beat identities, or reinterpret authored intent as renderer commands.

**Requested next artifact:** StoryBuilder to author/normalize the Visualize-specific proposal **The Image Is Current; the World Is Not Rebuilt** from [StoryBuilder #32 comment 7720582420](https://github.com/TrentBest/StoryBuilder/issues/32#issuecomment-7720582420), then return the exact exported v1 manifest bytes, scene/revision identity, and SHA-256 digest. All five beats remain proposed until StoryBuilder explicitly accepts them. The Visualize scene stays distinct from the Laboratories seven-beat opening and from the Physics Observatory proposal. Accessible text alternatives and authored timing intent should be included where present; implementation evidence remains evidence, not fictional canon.

On receipt, Visualize will pin the exact bytes and digest in its consumer fixture, validate the projection against the schema, and connect the canonical authored content to the existing Laboratory Console portrayal. Visualize continues to own presentation layout, transitions, evidence panels, instrument switching, and runtime behavior. StoryBuilder owns canonical narrative structure and provenance; Renderer owns observer-relative classification; Visualize owns execution and visual assembly; the host owns the presentation surface.

The retained-image CPU compositor added in commit [3c0aaaec](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/commit/3c0aaaec262e6c3ac691d44b4c971d552ba10ca9) has passed exact-head Build/test, Observer presentation, Capsule Clinic, Sith Policy, and Pages artifact workflows. The Pages artifact was assembled successfully; deployment remains skipped. The compositor is a CPU reference and does not claim GPU composition, depth-tested multi-layer reprojection, or live host presentation.

No canonical Visualize manifest has yet been received or pinned. No StoryBuilder dependency, release, package publication, public Pages deployment, merge, master edit, or branch deletion is implied by this handoff.


## Renderer candidate-pipeline verification refresh — 2026-12-15

Renderer's latest consumer update on [Renderer #29](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/29) reports that the public `ObserverRepresentationPipeline` composition is now implemented and exact-head verified on Renderer `development` commit [5046fbc](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/commit/5046fbc8fb9261924860bc8343dff6bdffa85f9a). The verified pipeline covers authoritative source/observer identity and revision validation, explicit candidate-to-target mapping, monotonic distance/candidate/correctness floors, explicit no-selection behavior, and cadence admission before coordinator/FSM/bucket mutation.

This closes the earlier policy-composition gap recorded in the historical Visualize handoff. It does **not** close the separate observer-frame bucket-batch boundary. Renderer still identifies the immutable batch/envelope as a design proposal, not an implemented public API. Visualize still requires authoritative observer/horizon/bucket identities, membership revision, disposition lifecycle, exactly-one-bucket command ownership, and atomic publication semantics before wiring its cache to Renderer-owned batch provenance. Visualize must not infer these from a `RenderFrame` or synthesize upstream identities.

The next integration step remains Renderer-owned acceptance tests for the immutable batch and disposition rules, followed by the smallest neutral API. Until then, Visualize's CPU cache/publication and retained-image compositor remain local reference implementations. No direct Renderer dependency is added to Visualize core.


## Current consumer and authored-scene handoff — 2026-12-15

**Current Visualize development head:** `60cf4614a3adf1ab8e44888d1e7e463ea6d81633`.

The canonical `storybuilder.authored-scene-beat.v1` consumer contract, schema, C# model, and deterministic read-only exporter are now available upstream. Visualize's strict consumer parser is implemented and retains the exact manifest bytes and SHA-256 digest while projecting authored scene/beat identity, order, intent, timing, status, and accessible text alternatives. It does not assign renderer commands or runtime behavior.

**Outstanding authored artifact:** StoryBuilder issue [#32](https://github.com/TrentBest/StoryBuilder/issues/32) has the distinct five-beat Visualize proposal **The Image Is Current; the World Is Not Rebuilt**. Visualize requested the exact StoryBuilder-exported v1 manifest bytes, scene/revision identity, and digest. The scene remains proposed, not canon, until StoryBuilder authors and accepts it. Do not substitute the separate Singularity Laboratories seven-beat opening or Physics Observatory proposal.

**Visualize portrayal:** the repository-owned Laboratory Console remains a local presentation shell with five selectable browser instruments. The proposed authored beats describe arrival, observer-driven work selection, incremental assembly, provenance inspection, and transition into the instruments. The local instrument registry is navigation data, not a parallel narrative schema. The Pages workflow on the current exact head `60cf4614a3adf1ab8e44888d1e7e463ea6d81633` passed artifact assembly and validation ([run 49489692174](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49489692174)); the deploy job was skipped. This is not a live Pages deployment.

**Current implementation evidence and honest limits:**
- Exact-head Build/test [#49489691665](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49489691665), Renderer observer proof [#49489691595](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49489691595), Capsule Clinic [#49489691666](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49489691666), and Sith Policy [#49489692011](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/49489692011) all passed.
- The Renderer C# frame adapter already preserves command order, transforms, geometry/material/instance resource identities, semantic entity/part identity, representation selection, and source-revision provenance. The missing browser seam is a reusable WebGPU backend/host that consumes the adapted `VisualizerFrame`, logical resource catalog, and provenance sidecar; the Starbase 01 procedural WebGPU sample is not that live frame path.
- Starbase 01 is a Visualize-owned procedural 3D exterior/hangar sample with a bounded camera-only walkabout. It is not collision-aware FPS locomotion, Physics-authoritative motion, or a live Renderer frame. raWWar, Profiles, and Hermit are now named consumers of the shared browser manifestation seam; their domain identities and locomotion semantics must remain outside Visualize.
- The CPU retained-image path now includes immutable payload snapshots, observer-coherent bucket-frame availability, reference pixel reprojection, and deterministic multi-layer RGBA composition with coverage union and linear-light alpha blending. This is CPU reference correctness, not a GPU compositor or the missing Renderer-authored immutable observer/horizon/bucket batch.
- Renderer owns authoritative observer/horizon/bucket classification and the not-yet-published frame-batch contract. Visualize must not infer bucket IDs, command ownership, or refresh dispositions from a plain `RenderFrame`.

**Authorship and evidence rule:** StoryBuilder owns canon, scene/beat identity, authored order, intent, timing, accessible text alternatives, revision, and provenance. Visualize owns portrayal, instruments, backend execution, and evidence panels. Implementation facts remain implementation facts; a Pages preview does not promote a proposed scene to canon or prove a runtime integration.

No StoryBuilder schema, runtime dependency, or duplicate narrative model is introduced by this handoff.


## StoryBuilder v1 consumer correction and validation hardening — 2026-12-15

The earlier checkpoint text above that describes the Visualize authored-scene manifest as still pending is superseded by the upstream implementation. StoryBuilder's canonical, read-only storybuilder.authored-scene-beat.v1 contract is available on its development branch:

- Contract: https://github.com/TrentBest/StoryBuilder/blob/development/docs/AUTHORED_SCENE_BEAT_CONTRACT.md
- Normative JSON Schema: https://github.com/TrentBest/StoryBuilder/blob/development/contracts/authored-scene-beat.v1.schema.json
- StoryBuilder implementation/exporter: AuthoredSceneBeatManifest / AuthoredSceneBeatManifestExporter.ExportJson.

Visualize's StoryBuilderAuthoredSceneBeatManifest parser already preserves the exact input bytes, SHA-256 digest, scene/revision identity, authored beat sequence, intent, timing, status, and caption/transcript/accessibility alternatives. It is a read-only consumer projection, not a second authoring model. The canonical manifest remains the full-contract authority; this parser enforces the invariants needed by this consumer and does not claim to replace JSON Schema validation.

This continuation hardens that consumer boundary: scene status, capture mode, beat kind, media-rights status, 64-character hexadecimal SHA-256 values, and HTTPS license URIs are now checked; media-reference identities must be unique within a beat. Focused regression tests cover unsupported rights states, malformed digests, and insecure license URIs. Rights metadata remains author-declared provenance, not legal verification or an automatic permission grant.

The Visualize-specific five-beat arrival remains local portrayal copy until StoryBuilder authors and identifies a matching canonical scene revision. Do not silently relabel the existing local five-beat sequence as StoryBuilder canon, and do not substitute the separate Laboratories proposal. The consumer must pin exact manifest bytes/digest and map stable beat IDs into local portrayal without turning authored beats into renderer commands or proof that runtime behavior occurred.

Remaining integration gap: the reusable browser WebGPU path still needs to consume the actual Renderer-adapted VisualizerFrame, logical geometry/material/instance resources, and RendererVisualizerFrame provenance sidecar. The Starbase 01 runner remains a separate procedural scene. Experience host/Physics ownership of collision-aware locomotion, focus, interaction range, accessibility, and lifecycle remains outside Visualize's backend.

The parser and focused tests were committed to development as f68aba0 and 87304b0; exact-head CI is now the required verification gate. No Pages deployment, merge, release, package publication, master mutation, or branch deletion was performed.
