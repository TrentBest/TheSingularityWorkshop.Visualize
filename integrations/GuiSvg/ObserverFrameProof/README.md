# Observer-driven Renderer → Visualize → GUI.SVG proof

This executable proof exercises two related paths using the current Renderer development source:

1. **Observer selection:** moving the observer changes the representation selected for four stable-identity subjects. Each resulting `RenderFrame` is adapted through `RendererFrameAdapter` and rendered by Visualize to a GUI.SVG artifact.
2. **Gap-free handoff:** the Renderer coordinator selects a Near representation and issues a refresh ticket. While the replacement is pending and not ready, the handoff snapshot continues to select the already-visible Semantic representation. After the bucket accepts the refresh and the candidate is marked ready and covering the current observer revision, the handoff commits Near. Both snapshots are adapted and rendered.

## Generated artifacts

The proof writes these files under the output directory:

- `observer-x-000.svg` — observer sample at X=0
- `observer-x-050.svg` — observer sample at X=50
- `handoff-pending.svg` — the old Semantic representation remains selected while Near is pending
- `handoff-committed.svg` — the prepared Near representation is selected after a valid commit
- `observer-frame-report.json` — command counts, representation decisions, and the explicit backend label

The handoff proof asserts that each rendered frame contains exactly one draw command. It does not claim a fade, overlap, or simultaneous rendering of both representations.

## Run

The Visualize repository must be checked out with the Renderer and GUI source repositories at the paths used by the workflow. From the Visualize repository root:

```bash
export WorkshopGuiSvgProjectPath="$PWD/integrations/GuiSvg/GuiSource/src/SVG/TheSingularityWorkshop.GUI.SVG.csproj"
dotnet restore integrations/RendererAdapter/RendererSource/TheSingularityWorkshop.Renderer.csproj -p:WorkshopUseRepositorySources=true -p:WorkshopSourceRoot="$PWD"
dotnet restore integrations/GuiSvg/ObserverFrameProof/ObserverFrameProof.csproj
dotnet run --project integrations/GuiSvg/ObserverFrameProof/ObserverFrameProof.csproj --configuration Release -- ./artifacts/observer-frame
```

The authoritative repeatable check is the **Observer-driven Renderer to Visualize presentation proof** workflow. It checks out current Renderer and GUI development sources, builds the executable, verifies the four SVG artifacts and report, and uploads them.

## Evidence boundary

This is a deterministic CPU/SVG artifact proof. It verifies the Renderer coordinator, bucket refresh acceptance, handoff readiness/coverage gate, immutable `RenderFrame`, adapter mapping, and Visualize/GUI.SVG output path together.

It does **not** prove GPU submission, native presentation, browser-host adoption, pixel-level visual quality, asynchronous GPU scheduling, performance, or a production fade/reprojection implementation. Renderer remains independent of Visualize; Visualize owns visual manifestation; GUI owns host interaction and semantic controls.