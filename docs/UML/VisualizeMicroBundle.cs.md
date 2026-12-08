# UML — `VisualizeMicroBundle.cs`

**Source:** [`VisualizeMicroBundle.cs`](../../VisualizeMicroBundle.cs)

## Responsibility
Declares Visualize as a host-composable MicroBundle capability. Composition records identity/provider metadata; the host supplies the backend and resource provider when activating a Visualizer.

## Contract and lifecycle
- Exposes canonical ontology, provider identifier, and stable numeric bundle ID.
- Declares no MicroBundle dependencies.
- Under repository-source compilation it implements the portable bundle contract and publishes portable identity/dependencies.
- `Load` records runtime identity and marks the capability loaded; arbitration returns false.
- `CreateVisualizer` is guarded until composition completes and transfers backend disposal ownership to the returned Visualizer.
- It does not create a graphics device or scheduler.

## Neighborhood
```mermaid
classDiagram
  VisualizeMicroBundle ..> IMicroBundle
  VisualizeMicroBundle ..> Visualizer : creates after Load
  Visualizer --> IVisualizerBackend
  Visualizer --> IVisualizerResourceProvider
```

## Evidence boundary
Bundle composition proves capability declaration and activation gating, not GPU readiness or device availability.