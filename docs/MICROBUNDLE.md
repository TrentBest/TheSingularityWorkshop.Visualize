# Visualize MicroBundle capability

## Capability and composition boundary

Visualize is the Workshop capability that manifests presentation work selected by Renderer. It is intended to be acquired as a MicroBundle artifact and composed by FSM_COS, not consumed by hosts as a NuGet capability package.

The .NET project in this repository is the source/build representation of the capability. The Renderer source project reference in the adapter exists only to compile and test the narrow adapter contract. It is not runtime artifact retrieval, dependency resolution, or composition.

Ownership is divided deliberately:

- **Visualize** owns its capability behavior, presentation contracts, resource validation, backend execution, and diagnostics.
- **Renderer** owns observer-relative representation and presentation-work selection.
- **MicroBundleRepository / host catalog** owns artifact lookup, retrieval, digest verification, and materialization.
- **FSM_COS / platform composition boundary** owns dependency closure, local ontology-to-runtime-handle resolution, load order, validation, and runtime composition.
- **AnyApp or another host** owns the native/browser surface, device integration, and lifecycle.

Do not build another generic repository catalog or FSM_COS loader inside Visualize. The existing AnyApp composition path and repository-backed catalog are the integration targets described in [issue #49](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/49).

## Portable identity

The proposed canonical ontology identity is:

```text
TheSingularityWorkshop.Visualize
```

This is a semantic capability identity, not a repository URL, NuGet package coordinate, filesystem path, repository blob index, or platform-local runtime handle. Confirm/register the ontology with MicroBundleDomain and the repository workflow before producing a durable artifact.

A portable artifact reference consists of:

```text
(ontology string, exact approved version, content digest)
```

- **Ontology string** identifies the capability.
- **Exact approved version** identifies the immutable capability revision selected by the experience author.
- **Content digest** identifies the exact artifact bytes and must be verified before loading.

The repository maps that portable reference to its own private blob index. The platform/FSM_COS boundary may independently map the ontology and approved revision to a local numeric runtime handle. These are separate namespaces. Never serialize repository indexes into an experience manifest, reuse a repository index as a runtime handle, hash ontology strings into IDs, or assume that a Domain numeric ID is a platform slot.

The exact approved artifact version and digest are not asserted by this document; they must be established by the publishing and repository workflow and recorded in the experience manifest.

## Host activation contract

After FSM_COS has successfully composed the bundle, the host may call
`VisualizeMicroBundle.CreateVisualizer(backend, resources)` on the composed
bundle instance. The bundle records the composition runtime during `Load`,
rejects activation before that lifecycle step, and creates the existing
`Visualizer` using the backend and resource provider supplied by the host.

The returned `Visualizer` owns disposal of the supplied backend; the host
controls that lifetime by disposing the Visualizer. The MicroBundle itself does
not create a graphics device, select a backend, or acquire native resources.

This is the executable activation contract, not proof that a repository artifact
has been retrieved, digest-verified, resolved through FSM_COS, or exercised by
AnyApp. Those remain separate acceptance requirements in issue #49.

## Responsibility flow

```text
Experience manifest
  ontology + exact approved version + integrity identity
          |
          v
Host / repository catalog
  lookup, retrieve, verify, materialize
          |
          v
FSM_COS / platform boundary
  resolve local handle, dependency closure, load order
          |
          v
Renderer MicroBundle
  observer-relative representation
          |
          v
Renderer → Visualize adapter
  contract translation; no policy rewrite
          |
          v
Visualize MicroBundle
  resources, backend execution, diagnostics
          |
          v
Selected backend + host surface
          |
          v
Pixels / presentation
```

Creator updates must not silently upgrade an existing experience. The author reviews and approves a new exact artifact revision, validates it, and publishes a new experience-manifest version.

## Build-time source references are not runtime composition

The Renderer `ProjectReference` in `integrations/RendererAdapter` is limited to build and test validation. It lets the adapter compile against the current Renderer source API and lets integration tests exercise the translation boundary.

It does not:

- locate a portable MicroBundle artifact;
- retrieve or verify an artifact digest;
- resolve a RuntimeManifest or dependency closure;
- establish the platform-local ontology-to-runtime-handle mapping;
- load or arbitrate a MicroBundle through FSM_COS;
- create a composed RuntimeAssembly;
- prove that AnyApp or another host can execute the composed capability.

The Visualize project is non-packable as a NuGet capability. CI must not pack or publish it to NuGet. Ordinary NuGet dependencies remain permissible for unrelated implementation dependencies, but they do not replace the MicroBundle artifact and composition contract.

## Evidence levels

| Evidence | What it establishes | What it does not establish |
| --- | --- | --- |
| Source build and contract tests | Visualize source and contracts compile and behave as tested | Runtime MicroBundle loading |
| Renderer adapter proof | Renderer commands cross the adapter with tested meaning/identity preservation | FSM_COS composition |
| CPU/SVG backend proof | A frame is validated and manifested as SVG on the CPU | GPU execution or a native interactive surface |
| Browser/WebGPU experiment | The browser experiment exercises its own WebGPU path | Execution of the C# Visualize assembly unless a real bridge is demonstrated |
| Repository retrieval proof | Exact artifact bytes are found and their digest is verified | FSM_COS runtime composition |
| FSM_COS integration test | The actual artifact is resolved, verified, loaded, and composed | Hardware GPU correctness |
| Hardware-backed host proof | The selected backend executes on identified hardware and presents through the host | Unmeasured scale/performance claims |

## Runtime integration still required

The next implementation milestone is tracked in [issue #49](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/49). It must reuse AnyApp's existing repository-backed catalog/materializer and FSM_COS composition path rather than duplicating them.

The proof must use actual Renderer and Visualize artifacts, exercise the existing composition lifecycle, and demonstrate a real Renderer frame reaching the composed Visualize CPU/SVG backend. Missing artifacts, unapproved or incompatible versions, digest mismatches, missing dependencies, duplicate/conflicting ontology registrations, invalid local mappings, malformed envelopes, and failed loads must reject composition before a host receives the result.

This document defines the intended capability boundary and portable identity model. It does not claim that a durable Visualize artifact publisher, end-to-end repository resolver, FSM_COS composition proof, or hardware GPU path has already been implemented.
