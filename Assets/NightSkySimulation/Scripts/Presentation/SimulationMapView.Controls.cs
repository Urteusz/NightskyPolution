using System.Globalization;
using NightSkySimulation.Model;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NightSkySimulation.Presentation
{
    public sealed partial class SimulationMapView
    {
        private RectTransform selectedSourceMarker;
        private GameObject ownedEventSystem;
        private int selectedSourceIndex;
        private float? lastPresetEmission;
        private MapLabel draggedSource;
        private Vector2 dragStart;
        private Vector2 dragOffsetKm;
        private bool sourceMoved;

        private Text sourceTitle => hud.sourceTitle;
        private Text sizeCaption => hud.sizeCaption;
        private Text emissionCaption => hud.emissionCaption;
        private Text lightingCaption => hud.lightingCaption;
        private Text scenarioCaption => hud.scenarioCaption;
        private Text formError => hud.formError;
        private InputField xInput => hud.xInput;
        private InputField yInput => hud.yInput;
        private InputField sizeInput => hud.sizeInput;
        private Slider xSlider => hud.xSlider;
        private Slider ySlider => hud.ySlider;
        private Slider sizeSlider => hud.sizeSlider;
        private Slider emissionSlider => hud.emissionSlider;
        private Slider lightingSlider => hud.lightingSlider;

        private int SourceCount => cities.Count + zones.Count;
        private bool SelectedIsCity => selectedSourceIndex < cities.Count;
        private SourceData SelectedSource => SourceCount == 0 ? null
            : SelectedIsCity ? (SourceData)cities[selectedSourceIndex] : zones[selectedSourceIndex - cities.Count];

        // Podpinane przy włączeniu komponentu. RemoveAllListeners w UnbindUi nie usuwa akcji z Inspectora.
        private void BindUi()
        {
            if (EventSystem.current == null && ownedEventSystem == null)
                ownedEventSystem = new GameObject("Simulation input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            hud.sourceTypeChoices.SetActive(false);
            hud.sourceHint.SetActive(true);
            hud.observerHud.SetActive(false);
            hud.mapCanvas.gameObject.SetActive(true);
            if (uiBound) return;

            for (int i = 0; i < SimulationHud.PresetEmissions.Length; i++)
            {
                float emission = SimulationHud.PresetEmissions[i];
                hud.presetButtons[i].onClick.AddListener(() => ApplyPreset(emission));
                hud.skyPresetButtons[i].onClick.AddListener(() => ApplySkyPreset(emission));
            }
            hud.addSource.onClick.AddListener(() =>
            {
                bool showChoices = !hud.sourceTypeChoices.activeSelf;
                hud.sourceTypeChoices.SetActive(showChoices);
                hud.sourceHint.SetActive(!showChoices);
            });
            hud.addCity.onClick.AddListener(AddCity);
            hud.addZone.onClick.AddListener(AddZone);
            hud.removeSource.onClick.AddListener(RemoveSelectedSource);
            hud.previousSource.onClick.AddListener(() => SelectSource(selectedSourceIndex - 1));
            hud.nextSource.onClick.AddListener(() => SelectSource(selectedSourceIndex + 1));
            hud.resetData.onClick.AddListener(Rebuild);
            hud.openObserver.onClick.AddListener(OpenObserver);
            hud.closeObserver.onClick.AddListener(CloseObserver);
            if (hud.lampButton != null) hud.lampButton.onClick.AddListener(ToggleLampSpectrum);

            foreach (var input in new[] { xInput, yInput, sizeInput })
                input.onEndEdit.AddListener(_ => CommitFields());
            xSlider.minValue = ySlider.minValue = SimulationScenario.MinCoordinateKm;
            xSlider.maxValue = ySlider.maxValue = SimulationScenario.MaxCoordinateKm;
            lightingSlider.minValue = 0f;
            lightingSlider.maxValue = (int)ZoneLightingType.Conventional;
            lightingSlider.wholeNumbers = true;
            xSlider.onValueChanged.AddListener(value => ChangeCoordinate(value, horizontal: true));
            ySlider.onValueChanged.AddListener(value => ChangeCoordinate(value, horizontal: false));
            sizeSlider.onValueChanged.AddListener(ChangeSize);
            emissionSlider.onValueChanged.AddListener(ChangeEmission);
            lightingSlider.onValueChanged.AddListener(ChangeLightingType);
            uiBound = true;
        }

        private void UnbindUi()
        {
            if (!uiBound) return;
            uiBound = false;
            if (hud == null) return;
            foreach (var button in hud.GetComponentsInChildren<Button>(true)) button.onClick.RemoveAllListeners();
            foreach (var input in hud.GetComponentsInChildren<InputField>(true)) input.onEndEdit.RemoveAllListeners();
            foreach (var slider in hud.GetComponentsInChildren<Slider>(true)) slider.onValueChanged.RemoveAllListeners();
        }

        private void RefreshControls(bool force = false)
        {
            if (!uiBound) return;
            selectedSourceIndex = SourceCount == 0 ? 0 : Mathf.Clamp(selectedSourceIndex, 0, SourceCount - 1);
            var source = SelectedSource;
            bool hasSource = source != null;
            hud.SetInteractable(hud.previousSource, SourceCount > 1);
            hud.SetInteractable(hud.nextSource, SourceCount > 1);
            hud.SetInteractable(xInput, hasSource);
            hud.SetInteractable(yInput, hasSource);
            hud.SetInteractable(sizeInput, hasSource);
            hud.SetInteractable(xSlider, hasSource);
            hud.SetInteractable(ySlider, hasSource);
            hud.SetInteractable(sizeSlider, hasSource);
            hud.SetInteractable(emissionSlider, hasSource);
            hud.SetInteractable(hud.removeSource, hasSource);
            hud.SetInteractable(lightingSlider, source is IndustrialZoneData);
            hud.ShowActivePreset(ActivePresetEmission());
            sourceTitle.text = hasSource ? (SelectedIsCity ? "Miasto: " : "Strefa: ") + source.DisplayName : "Brak źródeł";
            sizeCaption.text = hasSource && SelectedIsCity ? "Populacja [osoby]: 5 000-200 000" : "Powierzchnia [km²]: 0,05-5";
            emissionCaption.text = "Emisja f: " + (hasSource ? source.Emission.ToString("0.###", Polish) : "-");
            SetInput(xInput, hasSource ? source.PositionKm.x.ToString("R", Polish) : "", force);
            SetInput(yInput, hasSource ? source.PositionKm.y.ToString("R", Polish) : "", force);
            SetInput(sizeInput, !hasSource ? "" : SelectedIsCity ? ((CityData)source).Population.ToString(Polish)
                : ((IndustrialZoneData)source).IlluminatedAreaKm2.ToString("R", Polish), force);
            xSlider.SetValueWithoutNotify(source?.PositionKm.x ?? 0f);
            ySlider.SetValueWithoutNotify(source?.PositionKm.y ?? 0f);
            sizeSlider.SetValueWithoutNotify(NormalizedSize(source));
            emissionSlider.SetValueWithoutNotify(source?.Emission ?? 0f);
            var zone = source as IndustrialZoneData;
            lightingSlider.SetValueWithoutNotify(zone != null ? (int)zone.LightingType : 0f);
            lightingCaption.text = zone != null ? "Typ: " + LightingTypeName(zone.LightingType) : "Typ oświetlenia dotyczy stref";
            if (hud.lampButton != null)
            {
                hud.SetInteractable(hud.lampButton, zone != null);
                var lampCaption = hud.lampButton.GetComponentInChildren<Text>(true);
                if (lampCaption != null)
                    lampCaption.text = "Lampy: " + (zone != null ? LampName(zone.LampSpectrum) : "tylko strefy");
            }
            string preset;
            switch (ActivePresetEmission())
            {
                case 0f: preset = "A: strefy wyłączone (f = 0)"; break;
                case 0.5f: preset = "B: połowa emisji stref (f = 0,5)"; break;
                case 1f: preset = "C: pełna emisja stref (f = 1)"; break;
                default: preset = zones.Count == 0 ? "Brak stref" : "Własne ustawienia"; break;
            }
            scenarioCaption.text = preset + "\nSkala R jest stała: 0,01-10. Miasta bez zmian przy A/B/C.";
        }

        private float? ActivePresetEmission()
        {
            if (zones.Count == 0) return lastPresetEmission;

            float emission = zones[0].Emission;
            if (emission != 0f && emission != 0.5f && emission != 1f) return null;
            foreach (var zone in zones)
                if (zone.Emission != emission) return null;
            return emission;
        }

        private static void SetInput(InputField field, string value, bool force)
        {
            if (force || !field.isFocused) field.SetTextWithoutNotify(value);
        }

        private static float NormalizedSize(SourceData source)
        {
            if (source is CityData city)
                return Mathf.InverseLerp(CityData.MinPopulation, CityData.MaxPopulation, city.Population);
            if (source is IndustrialZoneData zone)
                return Mathf.InverseLerp(IndustrialZoneData.MinAreaKm2, IndustrialZoneData.MaxAreaKm2, zone.IlluminatedAreaKm2);
            return 0f;
        }

        private void SelectSource(int index)
        {
            if (SourceCount == 0) return;
            selectedSourceIndex = (index % SourceCount + SourceCount) % SourceCount;
            formError.text = "";
            RefreshControls(true);
        }

        private static bool TryNumber(string text, out float value) =>
            float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);

        private void CommitFields()
        {
            if (Glow == null || !uiBound) return;
            if (SelectedSource == null) return;
            // Osobne parsowanie pozwala odrzucić edycję bez zmiany żadnego pola modelu.
            if (!TryNumber(xInput.text, out float x) || !TryNumber(yInput.text, out float y))
            {
                formError.text = "Podaj poprawne współrzędne liczbowe.";
                return;
            }
            bool changed;
            if (SelectedIsCity)
                changed = int.TryParse(sizeInput.text.Trim(), out int population)
                    && TryUpdateSelectedSource(positionKm: new Vector2(x, y), population: population);
            else
                changed = TryNumber(sizeInput.text, out float area)
                    && TryUpdateSelectedSource(positionKm: new Vector2(x, y), areaKm2: area);
            if (!changed)
                formError.text = "Wartość poza zakresem. Sprawdź współrzędne i populację lub powierzchnię.";
        }

        private void ChangeCoordinate(float value, bool horizontal)
        {
            var source = SelectedSource;
            if (source == null) return;
            Vector2 point = source.PositionKm;
            if (horizontal) point.x = value;
            else point.y = value;
            ChangeSourcePosition(point);
        }

        private void ChangeSize(float value)
        {
            if (SelectedSource is CityData city)
            {
                int population = Mathf.RoundToInt(Mathf.Lerp(CityData.MinPopulation, CityData.MaxPopulation, value));
                if (population != city.Population) TryUpdateSelectedSource(population: population);
            }
            else if (SelectedSource is IndustrialZoneData zone)
            {
                float area = Mathf.Lerp(IndustrialZoneData.MinAreaKm2, IndustrialZoneData.MaxAreaKm2, value);
                if (area != zone.IlluminatedAreaKm2) TryUpdateSelectedSource(areaKm2: area);
            }
        }

        private void ChangeEmission(float emission) => TryUpdateSelectedSource(emission: emission);

        private void ChangeLightingType(float value) => TryUpdateSelectedSource(lightingType: (ZoneLightingType)(int)value);

        private void ChangeSourcePosition(Vector2 point)
        {
            if (SelectedSource is SourceData source && !source.PositionKm.Equals(point))
                TryUpdateSelectedSource(positionKm: point);
        }

        private void ToggleLampSpectrum()
        {
            if (SelectedSource is IndustrialZoneData zone)
                TryUpdateSelectedSource(lampSpectrum: zone.LampSpectrum == LampSpectrum.Led4100K
                    ? LampSpectrum.HighPressureSodium : LampSpectrum.Led4100K);
        }

        private bool TryUpdateSelectedSource(Vector2? positionKm = null, float? emission = null,
            int? population = null, float? areaKm2 = null, ZoneLightingType? lightingType = null,
            LampSpectrum? lampSpectrum = null)
        {
            bool changed;
            if (SelectedSource is CityData city)
                changed = liveScenario.TryUpdateCity(selectedSourceIndex, positionKm ?? city.PositionKm,
                    emission ?? city.Emission, population ?? city.Population);
            else if (SelectedSource is IndustrialZoneData zone)
                changed = liveScenario.TryUpdateZone(selectedSourceIndex - cities.Count, positionKm ?? zone.PositionKm,
                    emission ?? zone.Emission, areaKm2 ?? zone.IlluminatedAreaKm2, lightingType ?? zone.LightingType,
                    lampSpectrum);
            else return false;

            if (!changed) return false;
            formError.text = "";
            ApplyLiveChanges();
            return true;
        }

        private void ApplyPreset(float emission)
        {
            if (!liveScenario.TrySetZoneEmission(emission)) return;
            lastPresetEmission = emission;
            formError.text = "";
            ApplyLiveChanges();
            RefreshControls(true);
        }

        private void AddCity()
        {
            if (!liveScenario.TryAddCity(observerPointKm ?? Vector2.zero)) return;
            selectedSourceIndex = cities.Count - 1;
            ApplyLiveChanges();
        }

        private void AddZone()
        {
            Vector2 positionKm = observerPointKm ?? Vector2.zero;
            if (!liveScenario.TryAddZone(positionKm, ActivePresetEmission() ?? 1f)) return;

            selectedSourceIndex = SourceCount - 1;
            ApplyLiveChanges();
        }

        private void RemoveSelectedSource()
        {
            if (SelectedSource is CityData)
            {
                if (!liveScenario.TryRemoveCity(selectedSourceIndex)) return;
            }
            else if (SelectedSource is IndustrialZoneData)
            {
                float? preset = ActivePresetEmission();
                if (!liveScenario.TryRemoveZone(selectedSourceIndex - cities.Count)) return;
                if (zones.Count == 0) lastPresetEmission = preset;
            }
            else return;
            ApplyLiveChanges();
        }

        internal bool TryStartSourceDrag(Vector2 screen, Vector3 world)
        {
            UpdateGridAndRulers();
            draggedSource = FindSourceAt(screen);
            if (draggedSource == null) return false;

            dragStart = screen;
            dragOffsetKm = Source(draggedSource).PositionKm - MapCoordinates.ToModel(world);
            sourceMoved = false;
            return true;
        }

        internal void MoveDraggedSource(Vector2 screen, Vector3 world)
        {
            if (draggedSource == null) return;
            if (!sourceMoved && (screen - dragStart).sqrMagnitude <= 36f) return;
            sourceMoved = true;

            int index = SourceSelectionIndex(draggedSource);
            if (selectedSourceIndex != index) SelectSource(index);
            Vector2 point = MapCoordinates.ToModel(world) + dragOffsetKm;
            point.x = Mathf.Clamp(point.x, SimulationScenario.MinCoordinateKm, SimulationScenario.MaxCoordinateKm);
            point.y = Mathf.Clamp(point.y, SimulationScenario.MinCoordinateKm, SimulationScenario.MaxCoordinateKm);
            ChangeSourcePosition(point);
        }

        internal void EndSourceDrag(bool selectOnClick)
        {
            if (selectOnClick && !sourceMoved && draggedSource != null)
                SelectSource(SourceSelectionIndex(draggedSource));
            draggedSource = null;
        }

        private int SourceSelectionIndex(MapLabel label) => label.IsCity ? label.SourceIndex : cities.Count + label.SourceIndex;

        private void UpdateSelectedSourceMarker()
        {
            if (selectedSourceMarker == null) return;
            var source = SelectedSource;
            if (source == null)
            {
                selectedSourceMarker.gameObject.SetActive(false);
                return;
            }
            Vector3 screen = mapCamera.WorldToScreenPoint(MapCoordinates.ToWorld(source.PositionKm));
            Vector2 position = ScreenToCanvas(screen);
            bool visible = screen.z > 0f && mapCamera.pixelRect.Contains(screen) && mapContentBounds.Contains(position);
            selectedSourceMarker.gameObject.SetActive(visible);
            if (visible) selectedSourceMarker.anchoredPosition = position;
        }

        private void ClearControlsReferences()
        {
            selectedSourceMarker = null;
            draggedSource = null;
        }
    }
}
