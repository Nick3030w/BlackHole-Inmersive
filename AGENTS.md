# Repository Guidelines

## Project Structure

Black Hole Immersive Experience is an educational Unity project about traveling into a black hole. Gameplay C# scripts live in `Assets/Scripts/`, grouped by feature, including `BlackHole/`, `Space/`, `Education/`, `Ship/`, `Player/`, and `UI/`. Game scenes live in `Assets/Scenes/`, including `SalaContexto.unity`, `Space_Travel.unity`, and `BlackHole_Core.unity`. Reusable assets live in `Assets/Prefabs/`, `Assets/Materials/`, `Assets/Shaders/`, `Assets/Audio/`, and `Assets/VFX/`. Imported content includes `Assets/DeepSpaceEffects/` and `Assets/Samples/`. Package dependencies and editor settings live in `Packages/` and `ProjectSettings/`.

## Run and Build

- Add the repository root in Unity Hub and open it with Unity **2022.3.62f1**, as pinned in `ProjectSettings/ProjectVersion.txt`.
- Open the scene relevant to your change from `Assets/Scenes/` and press **Play** to run it locally.
- Use **File > Build Settings** to select a target, add the intended scenes in load order, and build. The checked-in build scene list is empty.

## C# and Asset Conventions

Use four spaces and put opening braces on their own lines. Use PascalCase for types and methods, camelCase for fields and locals, and match each `MonoBehaviour` class name to its filename, as in `ShipDoor.cs`. Preserve serialized field names or migrate them with `FormerlySerializedAs` to retain Inspector values. Move or rename assets through Unity and commit their `.meta` files with them.

## Testing

Run Unity Test Framework tests through **Window > General > Test Runner** in Edit Mode or Play Mode as appropriate. The repository has no dedicated project test suite or documented coverage threshold. Name new tests for their scenario and expected result. For scene changes, check the Console and exercise the affected interaction in Play Mode, including XR input when relevant.

## Commits and Pull Requests

Recent commits use short, descriptive subjects, often in Spanish, such as “Mensajes interactivos”. Describe the specific change. In pull requests, identify affected scenes or prefabs, summarize verification, link related issues when available, and attach screenshots or a short recording for visible changes.
# CAPERS — Agent Operating Instructions

## Project

CAPERS Black Hole Immersive Experience is an educational and cinematic virtual reality experience developed in Unity, focused on astrophysics, light propagation, gravitational lensing and black holes.

## Development principles

- Use MCP for Unity to inspect and interact with the Unity Editor.
- Reuse existing assets, prefabs, scenes, scripts and configurations.
- Inspect the existing project before implementing new functionality.
- Preserve all existing Unity asset GUIDs and metadata.
- Do not modify original third-party assets unnecessarily.
- Do not upgrade Unity, change the render pipeline or install dependencies without approval.
- Do not delete existing scenes or working functionality.
- Keep all new first-party functionality organized under Assets/_CAPERS when appropriate.

## Software architecture

- Use modular C# components and clear responsibilities.
- Prefer composition over inheritance.
- Use ScriptableObjects for configurable educational content and simulation parameters.
- Avoid unnecessary singleton classes and tightly coupled systems.
- Separate visual rendering, simulation, interaction and educational content.
- Avoid unnecessary allocations during Update.

## Art direction

- Cinematic astrophysical environments.
- Dark minimalist futuristic interfaces.
- Realistic-looking black holes and celestial bodies.
- Cyan scientific visualizations.
- Warm accretion disk lighting.
- Restrained post-processing.
- Immersive narration and spatial audio.
- Avoid generic arcade aesthetics.

## Scientific integrity

- Distinguish educational approximations from physically accurate simulations.
- Do not invent scientific facts.
- Use verified scientific sources.
- Represent the event horizon as a point of no return.
- Clearly distinguish the galaxy CAPERS-LRD-z9 from the black hole it hosts.
- Use compressed spatial and temporal scales explicitly.

## VR requirements

- Preserve native headset tracking.
- Avoid forced camera rotations.
- Provide comfort settings.
- Validate stereoscopic shader compatibility.
- Support desktop testing independently of XR hardware.

## Validation

- Check Unity compilation and console errors after changes.
- Validate affected scenes and prefabs.
- Use Edit Mode and Play Mode tests where appropriate.
- Never claim tests passed without executing them.
- Report modified files, assumptions, limitations and manual testing requirements.

## Workflow

1. Inspect.
2. Plan.
3. Implement approved changes.
4. Validate.
5. Document.

Keep changes incremental and reversible.
