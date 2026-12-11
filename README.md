# Night Sky Light Pollution

A Unity simulation of artificial skyglow from cities and industrial zones. Edit light sources on a 150 × 150 km heatmap, then choose an observation point to see how the same sources brighten the sky from the ground. Developed as a student project.

## Run locally

Requires Unity **6000.3.10f1**. Unity installs Universal Render Pipeline 17.3.0 and Input System 1.18.0 from the project manifest.

```sh
git clone --branch 3d https://github.com/Urteusz/NightskyPolution.git
```

1. In Unity Hub, choose **Add > Add project from disk** and select the cloned folder.
2. Open [Simulation.unity](Assets/NightSkySimulation/Scenes/Simulation.unity).
3. Enter Play Mode.

## Explore the simulation

Use the side panel to add, move, or remove sources. City emissions scale with population. Industrial zone emissions scale with illuminated area and lighting intensity. Each zone can use high-pressure sodium or 4100 K LED lamps. This choice changes the color and directional distribution of skyglow in the observer view. The heatmap uses the same zenith brightness for either spectrum.

Presets **A**, **B**, and **C** set every zone to **0%**, **50%**, and **100%** emission respectively. City emissions stay fixed during preset comparisons. To enter the observer view, right-click a point on the map and select **Niebo z tego miejsca**. The interface labels are in Polish.

| Input | Map | Observer |
| --- | --- | --- |
| Left click | Select a source | |
| Left drag | Move a source or pan the map | Look around |
| Middle drag | Pan the map | |
| Right click | Set the observation point | |
| Scroll wheel | Zoom around the pointer | |
| R | Fit the entire map | |
| Esc | | Return to the map |

Play Mode starts with one city and three zones. In-app edits apply to a temporary copy. To change the defaults, edit [InitialScenario.asset](Assets/NightSkySimulation/Scenarios/InitialScenario.asset) in the Inspector outside Play Mode.

## Model

The map samples zenith skyglow on a 151 × 151 grid at 1 km intervals. Its logarithmic color scale spans 0.01–10 times the natural background. At each point, the model sums the contributions from all sources.

```text
K(d) = (1 + (d / r0)^2)^(-alpha / 2)
E_city = (population / P_ref) × emission
E_zone = gamma × (illuminated_area / A_ref) × emission
R = c × sum(E_i × K(d_i))
mu = mu0 - 2.5 × log10(1 + R)
```

`R` is artificial luminance relative to the natural background. `mu` is total sky brightness in magnitudes per square arcsecond. Defaults and zone emission factors are defined in [GlowModelParameters.cs](Assets/NightSkySimulation/Scripts/Simulation/GlowModelParameters.cs).

The observer view combines spectral scattering in CIE XYZ and normalizes each source's contribution to its zenith value on the map. The model assumes a clear, moonless sky and omits terrain occlusion. Its parameters have not been calibrated against measurements from a specific site. [Directional model, spectral data, and rendering notes (Polish)](docs/obserwator_3d.md)

## Code and tests

| Directory | Responsibility |
| --- | --- |
| [Model](Assets/NightSkySimulation/Scripts/Model) | Scenario data and map coordinates |
| [Simulation](Assets/NightSkySimulation/Scripts/Simulation) | Zenith skyglow, grid sampling, and directional scattering |
| [Presentation](Assets/NightSkySimulation/Scripts/Presentation) | Map, controls, and observer view |
| [Validation](Assets/NightSkySimulation/Scripts/Validation) and [Editor](Assets/NightSkySimulation/Scripts/Editor) | Scenario validation and custom Inspector |
| [Tests/EditMode](Assets/NightSkySimulation/Tests/EditMode) | Model, grid, directional profile, and scenario editing tests |

In Unity, open **Window > General > Test Runner**, select **EditMode**, and click **Run All**.

## Licensing

The project has no repository-wide license file. Attribution and licensing for the CIE spectral data are recorded alongside the derived coefficients. [LampSpectralBands.cs](Assets/NightSkySimulation/Scripts/Simulation/LampSpectralBands.cs)
