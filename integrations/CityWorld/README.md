# CityWorld WebGPU adapter

This is the first City-focused WebGPU manifestation adapter built inside Visualize. It consumes the City district model without taking ownership of it, and consumes the generated Renderer horizon manifest rather than reimplementing the .NET representation policy.

## Host contract

- City provides `singularity-city.district-model.v1` with stable parcel/building IDs and explicit provenance.
- Renderer provides horizon thresholds and representation states through the generated policy manifest.
- Visualize builds a depth-tested WebGPU scene from the model and applies representation-dependent façade detail as the observer moves.
- The browser host owns camera input and presentation only.

The current sample is a first integration proof. It uses a synthetic authored Civic Quarter fixture, a simplified district-map-unit to presentation-unit conversion, box-based architectural primitives, and a browser WebGPU backend. It is not surveyed geometry, a photorealistic asset pipeline, the complete Renderer bucket scheduler, a production physics/collision host, or a performance benchmark. The browser reads the .NET-generated policy manifest; it does not execute the .NET FSM policy.

## Run

Host this directory from a local HTTP server in a City checkout where the district model is available at `../../data/districts/civic-quarter.json` and the policy manifest is available at `../renderer-policy.json`. WebGPU requires a secure context (localhost or HTTPS) and a compatible browser/device.

## Next integration gates

1. Replace the synthetic district fixture with City-authoritative streamed spatial tiles while preserving source IDs and revisions.
2. Import Physics terrain only through its declared coordinate-frame and vertical-datum contract; refuse implicit transforms.
3. Replace this adapter-side horizon/cadence interpretation with an explicit Renderer-produced per-entity frame schedule; keep Visualize as the consumer, not the policy authority.
4. Use DataWarehouse for measured CPU-side spatial records only after a benchmark proves the access pattern; do not claim GPU zero-copy.
5. Add ray picking, collision, streamed chunk residency, material/lighting assets, and GPU timestamp instrumentation with explicit evidence.


## Renderer update cadence

The browser host advances a monotonically increasing animation-frame counter and passes it to the CityWorld geometry adapter. Each building is cached by its stable City building ID. Its generated vertices are refreshed when its selected Renderer horizon changes, when its representation changes, or when the frame counter reaches the selected horizon's `frameInterval` boundary. Horizon transitions bypass cadence so an observer does not retain stale distant detail after approaching a building.

This is a browser-side consumer of the generated Renderer manifest, not execution of the .NET Renderer/FSM state machine. The cadence controls when this adapter rebuilds per-building geometry; it does not yet schedule independent simulation updates, GPU command submission, or entity behavior. Static streets and public-space geometry are still rebuilt when the host requests a district mesh refresh.
