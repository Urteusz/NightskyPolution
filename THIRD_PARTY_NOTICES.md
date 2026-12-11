# Third-party notices

The [MIT License](LICENSE) covers the original project code and documentation. The materials below are covered by their respective terms.

## CIE spectral data

The spectral coefficients in [LampSpectralBands.cs](Assets/NightSkySimulation/Scripts/Simulation/LampSpectralBands.cs) are adapted from datasets published by the International Commission on Illumination (CIE). The coefficients are distributed under [Creative Commons Attribution-ShareAlike 4.0 International](https://creativecommons.org/licenses/by-sa/4.0/).

- CIE (2018), relative spectral power distributions of typical LED lamps (LED-B3). [Dataset](https://cie.co.at/datatable/relative-spectral-power-distributions-illuminants-representing-typical-led-lamps)
- CIE (2018), relative spectral power distributions of high-pressure discharge lamp illuminants (HP1). [Dataset](https://cie.co.at/datatable/relative-spectral-power-distributions-high-pressure-discharge-lamp-illuminants)
- CIE (2019), CIE 1931 colour-matching functions for the 2° standard observer. [Dataset](https://cie.co.at/datatable/cie-1931-colour-matching-functions-2-degree-observer)

The project interpolates HP1 to 1 nm, weights both lamp spectra by the CIE XYZ colour-matching functions, integrates them into six wavelength bands, and normalizes the results by total Y. [Derivation notes (Polish)](docs/obserwator_3d.md)

## Unity

Unity template content, including the tutorial files in `Assets/TutorialInfo/` and the starter scene in `Assets/Scenes/`, remains subject to Unity's applicable terms. Unity packages are resolved through the [package manifest](Packages/manifest.json) and carry their own terms.
