# Cinematic planetary descent: Visualize vertical slice

**Status:** implementation target and evidence gate  
**Branch:** `development`  
**Backend status:** no production real-time GPU backend selected or proven by this document.

## Target frame

The first flagship scene is one continuous planetary descent viewed from the pilot seat of a raWWar fighter. The exterior view should feel like a photographed, inhabitable world rather than a diagram: a luminous planetary limb, deep space, a believable atmosphere, cloud depth, terrain relief, a distant city, and a large spaceport whose approach geometry becomes legible as the craft closes.

The canopy and cockpit are a separate foreground composition. The exterior world remains a perspective 3D scene. HUD symbology is derived from flight/navigation state, not baked into the planet texture.

## Current verified foundation

Visualize already has:

- immutable frame snapshots with view/projection matrices;
- indexed geometry with positions, normals, UVs and vertex colors;
- indexed draw commands, transforms and resource identities;
- material base color and double-sided intent;
- resource catalogs/providers and frame validation;
- CPU SVG artifact output and a GUI.SVG integration path.

These are useful foundations, not a complete physically based renderer. The current material is not a full PBR model. The SVG backends are CPU artifact/proof backends, not real-time GPU presentation surfaces. The core project excludes experimental GPU source from its main compile and has not selected a production graphics API.

## Vertical-slice sequence

### 1. Establish a real-time surface proof

Before adding a cinematic shader stack, prove the smallest real presentation path in the intended host:

- create a host-owned surface without creating a second window or event loop;
- report API, adapter/device, driver/runtime, surface format and capabilities;
- present actual indexed geometry with depth testing;
- handle resize, DPI, repeated submissions, device loss and disposal;
- capture presented pixels or verified readback;
- separate CI compile/contract evidence from real-device evidence.

The existing Visualize GPU surface lifecycle plan and ADR-0005 remain governing constraints. No API is selected here. The browser WebGPU host and native desktop host have different surface lifecycles and must remain distinct adapters over shared frame/resource semantics.

### 2. Build the scene resource path

Use the existing array-first geometry and resource abstractions. Add only the vertex attributes and resource types demonstrated necessary by the first scene. Avoid introducing per-object managed wrappers in the hot path.

First scene resources:

- geodesic planetary sphere/icosphere with stable surface identity;
- atmosphere shell(s) with explicit optical/material parameters;
- cloud representation with independent revision and motion input;
- terrain patches or tiles with normals and stable spatial identity;
- city massing and major landmark geometry;
- spaceport runway/pad, towers, approach lights and collision-relevant landmarks;
- star/sun light direction and intensity;
- cockpit canopy/HUD as a separate composition layer.

The icosphere is a useful planetary topology foundation, but uniform surface subdivision alone does not solve terrain streaming, adaptive refinement, patch stitching, texture/material residency, or horizon selection. Those remain explicit tasks.

### 3. Camera and depth

The view must be derived from the pilot eye transform attached to the authoritative vehicle pose. Projection must use explicit field of view, viewport aspect, and clipping policy. Large planetary distances and nearby cockpit geometry cannot be thrown into one poorly conditioned depth range. Use a documented depth strategy and test precision at orbital, atmospheric, regional and landing scales.

### 4. Lighting and atmosphere

The first quality bar is coherent physical directionality and depth, not a pile of post-processing effects:

- star/sun direction and irradiance;
- planetary day/night terminator;
- atmospheric limb and distance-dependent transmittance;
- plausible horizon color and aerial perspective;
- cloud self-shadowing or a clearly bounded approximation;
- terrain shading from normals and light direction;
- consistent color-space handling and exposure.

Art direction may tune exposure, contrast and color grade, but physically sourced inputs and artistic controls must remain distinguishable. Do not label a stylized approximation as a validated scattering model.

### 5. Landing approach

The city and spaceport must emerge from the same world coordinate system and remain stable while the camera moves. As the craft descends, distant city massing resolves into districts, towers, roads, terminal structures, runway/pad markings, lighting and traffic. Renderer may promote relevant infrastructure because the Experience declares landing intent; Visualize must not independently decide gameplay importance.

### 6. Cockpit integration

The canopy frame, struts, glass reflections, restrained scratches/condensation, instrument emissives and HUD should occupy a deliberate foreground layer. Reflections and effects must not obscure the pilot's ability to judge the approach. Cockpit animation may communicate vibration or mechanical state, but must be driven by real vehicle/actuator observations or explicitly identified artistic effects.

## Frame pipeline

```text
Physics + Environment authoritative snapshots
                  |
Experience vehicle + pilot station + observer intent
                  |
Renderer horizon / visibility / refresh decisions
                  |
Renderer-neutral frame + resource revision references
                  |
Visualize resource preparation + backend execution
                  |
Host-owned surface + cockpit/HUD composition
                  |
Presented frame + diagnostics/evidence
```

A frame is not considered end-to-end integrated merely because each package can independently create a frame or SVG.

## Performance and quality instrumentation

Record at minimum:

- simulation tick and observer revision;
- visible/culled entities and selected horizon counts;
- geometry/material/instance resource revisions and bytes uploaded;
- CPU frame preparation, allocation and submission time;
- GPU execution time where timestamp queries are available;
- synchronization stalls and presentation interval;
- frame-time percentiles and dropped/missed frames;
- scene scale, viewport size, device/driver and backend capabilities.

Do not infer GPU execution time from CPU queue-submit duration. Do not claim a frame rate without a named device, scene, viewport, build and measurement method.

## Definition of done for the first cinematic proof

- real-time surface shows an indexed, depth-tested 3D scene;
- camera is tied to a moving authoritative vehicle pose;
- planet, atmosphere, cloud, terrain, city and spaceport share one continuous coordinate frame;
- lighting and atmospheric depth respond to world/camera position;
- near/far representation changes do not change authoritative Physics state;
- landing intent promotes approach-critical geometry;
- the same scene can be captured as a reproducible diagnostic artifact;
- build/tests and hardware-only evidence are reported separately.

## Quality principle

The image should be beautiful because the world has scale, depth, material response, lighting, motion and continuity. Cinematic post-processing is the final polish on a coherent scene—not a replacement for one.
