# Visualize Publication Readiness

This checklist governs the evidence required before Visualize is presented as a publish-ready Workshop capability. A passing build, an attractive browser scene, or an offscreen pixel proof is not sufficient by itself. Public claims must match the implementation, its delivery model, and the exact validation evidence.

## Current scope and delivery model

Visualize turns resolved geometry, materials, instance data, draw commands, and frame state into inspectable visual output. It is delivered as an FSM_COS-composed MicroBundle capability, **not as a NuGet package**. The root project explicitly sets `IsPackable=false`; the build workflow does not pack or publish Visualize. A source `ProjectReference` used by repository integration tests is not runtime composition.

Current evidence includes:
- Visualize-owned CPU/SVG manifestation and deterministic scene/frame/resource contracts.
- Browser WebGPU exhibits, which are separate browser execution paths.
- An optional Vulkan adapter with native device/buffer execution, indexed-instanced offscreen rendering, depth testing, and same-queue compute-to-render pixel assertions on Mesa lavapipe.
- Renderer integration proofs and a Laboratories-backed semantic scene-to-pixel fixture.

These results do not establish a production windowed renderer, physical-GPU performance, or a live Renderer-driven Vulkan scene.

## Verification checklist

### Build, tests, and Pages artifact

- [x] CI restores and builds the solution in Release configuration.
- [x] CI runs the Visualize test suite with Cobertura coverage.
- [x] CI runs the GUI.SVG integration test project using the checked-out GUI source; GUI.SVG package verification remains a GUI-owned deliverable.
- [x] CI validates browser WebGPU runner syntax and selected behavior-contract tests.
- [x] CI validates the Visualize cinematic arrival and instrument-console JavaScript, visitor routing, and required Pages entrypoints.
- [x] CI enforces source-backed UML coverage for root, GPU, and Vulkan production contracts.
- [x] Pages artifact assembly and Jazz Hands stamping pass on the validated development baseline; the deployment job is skipped by design unless explicitly authorized.
- [ ] Re-run the complete build, proof, and Pages workflow set against the exact intended publication candidate and record the run URLs.
- [ ] Inspect the assembled Pages artifact, verify every local destination and interactive path in the target browser, and test keyboard, focus, reduced-motion, and narrow-screen behavior.
- [ ] Re-run documented proof commands from a clean checkout and ensure each command/path still matches the workflow.
- [ ] Verify all third-party GitHub Actions are pinned to reviewed full commit SHAs and that each SHA corresponds to the intended upstream release.
- [ ] Review workflow permissions, secret exposure, artifact paths, and untrusted pull-request input handling.

### MicroBundle delivery and runtime composition

- [x] The Visualize project is explicitly non-packable; Visualize NuGet pack/publish steps are absent from its build workflow.
- [x] Documentation distinguishes a compile-time source reference from runtime composition and assigns artifact discovery, resolution, integrity verification, loading, and composition to the Workshop MicroBundle/FSM_COS path.
- [ ] Produce or identify the immutable Visualize MicroBundle artifact with its exact ontology identity, approved version, platform compatibility, and content digest.
- [ ] Verify repository-backed retrieval and digest validation through the existing MicroBundleRepository/AnyApp catalog and materializer; do not create a second loader in Visualize.
- [ ] Verify dependency-first FSM_COS composition and fail-closed behavior for missing, incompatible, unapproved, or digest-mismatched artifacts.
- [ ] Exercise the composed Visualize capability from a clean consumer workspace and prove its CPU/SVG output without relying on Visualize source being present at runtime.
- [ ] Keep GUI.SVG package-only consumer proof separate: it validates the GUI-owned adapter package, not a Visualize NuGet capability.

### Executable visual and GPU evidence

- [x] CI validates deterministic array-first workload manifests and file hashes.
- [x] CI generates Visualize primitive SVG proofs, GUI.SVG interoperability proofs, a perspective-projected mesh proof, and Renderer-selected frame output.
- [x] CI generates deterministic city-massing and crowd SVG/manifest evidence with explicit CPU/backend assertions.
- [x] The Vulkan software proof exercises selected-device logical creation, native buffers, bounded staging upload/readback, indexed instancing, depth-tested offscreen pixels, and same-queue compute-to-render.
- [x] The Laboratories-backed specimen is validated as an educational-model fixture; stable semantic identities are carried through Visualize scene/frame/resource/workload resolution to Mesa lavapipe pixel assertions. It is not physical telemetry or a validated engineering simulation.
- [ ] Run the same deterministic workload on a named physical GPU and record adapter, driver, API, OS, workload hash, frame dimensions, resource behavior, and raw evidence.
- [ ] Complete AnyApp-owned native host presentation: AnyApp owns WPF dispatcher/window/surface lifecycle, DPI, resize, focus, visibility, shutdown, consent, and host policy; Visualize owns backend execution and its child GPU resources.
- [ ] Compare offscreen and host-presented output from the same hash-pinned workload. Keep per-frame readback out of the normal presentation path.
- [ ] Record CPU preparation/encoding/submission time, allocations, upload bytes, resource creation/reuse, GPU timestamps where supported, presentation interval, and p50/p95/p99. Never infer GPU time from queue-submit duration.
- [ ] Prove a live Renderer/Event-Horizon-selected frame reaches the native backend; the current Renderer adapter proof is CPU/SVG and the Laboratories Vulkan fixture is not a live Renderer-driven scene.
- [ ] Keep GPU rendering permission separate from AnyApp's general-purpose GPU-compute permission.
- [ ] If claiming production scheduler/cache behavior or scale, add executable integration evidence and repeatable workload measurements.

### Documentation and architecture parity

- [x] Root, GPU, Vulkan, and top-level adapter production contracts have source-backed UML companion pages checked by `scripts/test_uml_coverage.cjs`.
- [ ] Complete the separate inventory/review of nested integration proof programs, samples, and test sources; do not describe those as production API UML.
- [ ] Reconcile the implementation roadmap, Vulkan proof guide, README, and StoryBuilder handoff against the exact validated implementation head before publication.
- [ ] Keep Renderer observer-relative selection, Physics simulation truth, GUI panel/layout semantics, AnyApp host lifecycle, and Visualize rendering execution in their respective owning repositories.

### Branch and review hygiene

- [ ] Restore the repository's required two-branch policy: `development` and `master` only.
- [ ] Review the two extra branches and their associated draft PRs (#48 and #55) with the repository owner before any close/delete action. No branch deletion, PR merge, or master update is part of this checklist or authorized by readiness work.

### Publication authorization

- [x] Pages deployment is gated behind an explicit manual workflow-dispatch input; artifact assembly does not itself publish the site.
- [ ] Inspect the exact candidate commit, all required workflow results, artifact contents, dependency compatibility, and release notes.
- [ ] Obtain explicit authorization before Pages deployment, merge, tag, release, package publication, or any master mutation. Readiness is not authorization.

## Release decision

**Not yet certified publish-ready.** The repository now has strong deterministic CPU/SVG, browser, integration, and software-Vulkan evidence, and its delivery model is correctly non-packable/MicroBundle-oriented. Remaining gates include exact-candidate revalidation, MicroBundle runtime-consumer proof, AnyApp native host presentation and a named physical-GPU trial, live Renderer-driven native execution, documentation/UML review, action pinning review, and restoration of the two-branch policy. Keep all claims bounded by the evidence actually captured.
