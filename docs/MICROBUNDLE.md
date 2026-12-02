# Visualize MicroBundle capability

`VisualizeMicroBundle` declares the Visualize package as a composable capability in the MicroBundle ecosystem.

## Identity layers

| Identity | Value | Owner |
|---|---|---|
| Portable ontology | `TheSingularityWorkshop.Visualize` | Visualize |
| Exact artifact version | `0.1.0-alpha.1` | Visualize package |
| Domain runtime ID | `0x56495355414C0001` | MicroBundleDomain adapter |
| Repository address / digest | Supplied by repository resolution | MicroBundleRepository |
| Platform slot | Assigned locally | FSM_COS |

These values are not interchangeable. In particular, the numeric `BundleId` is not the ontology, repository address, or FSM_COS slot. A portable host must explicitly bind the materialized Domain runtime identity to its local platform slot and validate the mapping.

When built against the repository-source MicroBundleDomain contract, `VisualizeMicroBundle` implements `IPortableMicroBundle` and declares its portable identity and dependency list. The normal package build keeps compatibility with the published MicroBundleDomain package surface; portable declarations become available to package consumers when that contract is included in a released Domain package.

## Provider boundary

The bundle advertises `TheSingularityWorkshop.Visualize.Visualizer` as a provider contract. It does not instantiate a `Visualizer` or choose a backend.

A host must construct the `Visualizer` with its selected `IVisualizerBackend` and `IVisualizerResourceProvider`. The host owns graphics-device lifetime, resource lifetime, scheduling, and activation. This keeps Visualize independent of AnyApp, FSM_COS, and a particular rendering backend.

## Composition rules

- Resolve and verify the complete portable dependency closure before materialization.
- Materialize the artifact and validate its declared ontology and exact version.
- Establish the explicit platform-slot-to-Domain-runtime-ID binding.
- Validate that portable and numeric dependency projections agree.
- Expose the candidate to composition only after the complete mapping and materialization succeed.
- Reject unknown, ambiguous, stale, or conflicting mappings; never infer identity from numeric equality.

Visualize currently declares no MicroBundle dependencies. This is a capability declaration, not proof that a host has created a graphics backend or that a frame has been rendered.
