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
        private RectTransform controlsPanel;
        private RectTransform selectedSourceMarker;
        private GameObject ownedEventSystem;
        private Text sourceTitle, sizeCaption, emissionCaption, scenarioCaption, formError;
        private InputField xInput, yInput, sizeInput;
        private Slider xSlider, ySlider, sizeSlider, emissionSlider, lightingSlider;
        private Button previousSource, nextSource, removeSourceButton;
        private Text lightingCaption;
        private int selectedSourceIndex;
        private float? lastPresetEmission;
        private MapLabel draggedSource;
        private Vector2 dragStart;
        private Vector2 dragOffsetKm;
        private bool sourceMoved;

        private int SourceCount => cities.Count + zones.Count;
        private bool SelectedIsCity => selectedSourceIndex < cities.Count;
        private SourceData SelectedSource => SourceCount == 0 ? null
            : SelectedIsCity ? (SourceData)cities[selectedSourceIndex] : zones[selectedSourceIndex - cities.Count];

        private void BuildControls()
        {
            if (EventSystem.current == null)
                ownedEventSystem = new GameObject("Simulation input", typeof(EventSystem), typeof(InputSystemUIInputModule));

            controlsPanel = CreatePanel("Scenario controls", canvasRect, PanelColor);
            controlsPanel.GetComponent<Image>().raycastTarget = true;
            var scroll = controlsPanel.gameObject.AddComponent<ScrollRect>();
            var viewport = CreatePanel("Controls viewport", controlsPanel, PanelColor);
            StretchText(viewport, Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(14f, 10f);
            viewport.offsetMax = new Vector2(-14f, -10f);
            viewport.GetComponent<Image>().raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Controls content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 788f);
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;

            ControlText("Scenariusze emisji stref", content, 0f, 27f, 18);
            ControlButton("A: wyłączone", content, 0f, 0.32f, 36f, () => ApplyPreset(0f));
            ControlButton("B: pełne", content, 0.34f, 0.66f, 36f, () => ApplyPreset(1f));
            ControlButton("C: połowa", content, 0.68f, 1f, 36f, () => ApplyPreset(0.5f));
            scenarioCaption = ControlText("", content, 80f, 48f, 13);
            ControlText("Edycja źródła", content, 132f, 36f, 16, 0f, 0.34f);
            var hint = ControlText("Wybierz źródło strzałkami lub kliknij jego znacznik. Przeciągnij znacznik, aby go przesunąć.",
                content, 172f, 40f, 12);
            var choices = new GameObject("New source type", typeof(RectTransform)).GetComponent<RectTransform>();
            choices.SetParent(content, false);
            ControlRect(choices, 0f, 1f, 172f, 36f);
            ControlButton("Miasto", choices, 0f, 0.49f, 0f, AddCity);
            ControlButton("Strefa", choices, 0.51f, 1f, 0f, AddZone);
            choices.gameObject.SetActive(false);
            ControlButton("Dodaj źródło", content, 0.36f, 0.67f, 132f, () =>
            {
                bool showChoices = !choices.gameObject.activeSelf;
                choices.gameObject.SetActive(showChoices);
                hint.gameObject.SetActive(!showChoices);
            });
            removeSourceButton = ControlButton("Usuń wybrane", content, 0.69f, 1f, 132f, RemoveSelectedSource);
            removeSourceButton.image.color = new Color32(92, 48, 45, 255);
            previousSource = ControlButton("<", content, 0f, 0.13f, 216f, () => SelectSource(selectedSourceIndex - 1));
            nextSource = ControlButton(">", content, 0.87f, 1f, 216f, () => SelectSource(selectedSourceIndex + 1));
            sourceTitle = ControlText("", content, 216f, 36f, 14, 0.16f, 0.84f);
            sourceTitle.alignment = TextAnchor.MiddleCenter;
            sourceTitle.supportRichText = false;

            ControlText("x [km]: -75 do 75", content, 262f, 24f, 13, 0f, 0.48f);
            ControlText("y [km]: -75 do 75", content, 262f, 24f, 13, 0.52f, 1f);
            xInput = ControlInput(content, 0f, 0.48f, 286f);
            yInput = ControlInput(content, 0.52f, 1f, 286f);
            xSlider = ControlSlider(content, 0f, 0.48f, 328f, SimulationScenario.MinCoordinateKm, SimulationScenario.MaxCoordinateKm);
            ySlider = ControlSlider(content, 0.52f, 1f, 328f, SimulationScenario.MinCoordinateKm, SimulationScenario.MaxCoordinateKm);
            xSlider.onValueChanged.AddListener(value => ChangeCoordinate(value, horizontal: true));
            ySlider.onValueChanged.AddListener(value => ChangeCoordinate(value, horizontal: false));

            sizeCaption = ControlText("", content, 368f, 24f, 13);
            sizeInput = ControlInput(content, 0f, 0.36f, 394f);
            sizeSlider = ControlSlider(content, 0.4f, 1f, 398f);
            sizeSlider.onValueChanged.AddListener(ChangeSize);

            emissionCaption = ControlText("", content, 444f, 24f, 13);
            emissionSlider = ControlSlider(content, 0f, 1f, 474f);
            emissionSlider.onValueChanged.AddListener(ChangeEmission);
            lightingCaption = ControlText("", content, 514f, 36f, 13);
            lightingSlider = ControlSlider(content, 0f, 1f, 554f, 0f, (int)ZoneLightingType.Conventional, wholeNumbers: true);
            lightingSlider.onValueChanged.AddListener(ChangeLightingType);
            formError = ControlText("", content, 592f, 48f, 12);
            formError.color = new Color32(255, 174, 145, 255);
            ControlText("Zmiany po Enter lub opuszczeniu pola. Przecinek i kropka są dozwolone.\n"
                + "Edytujesz kopię na to uruchomienie. Panel można przewijać kółkiem.", content, 648f, 62f, 12);
            ControlButton("Przywróć dane początkowe", content, 0f, 1f, 720f, Rebuild);

            selectedSourceMarker = new GameObject("Selected source", typeof(RectTransform)).GetComponent<RectTransform>();
            selectedSourceMarker.SetParent(canvasRect, false);
            PlaceRect(selectedSourceMarker, Vector2.zero, new Vector2(28f, 28f));
            var color = new Color32(235, 174, 90, 255);
            PlaceRect(CreatePanel("Selection top", selectedSourceMarker, color), new Vector2(0f, 14f), new Vector2(28f, 2f));
            PlaceRect(CreatePanel("Selection bottom", selectedSourceMarker, color), new Vector2(0f, -14f), new Vector2(28f, 2f));
            PlaceRect(CreatePanel("Selection left", selectedSourceMarker, color), new Vector2(-14f, 0f), new Vector2(2f, 28f));
            PlaceRect(CreatePanel("Selection right", selectedSourceMarker, color), new Vector2(14f, 0f), new Vector2(2f, 28f));
            selectedSourceMarker.gameObject.SetActive(false);
            UpdateControlsLayout();
        }

        private void UpdateControlsLayout()
        {
            bool landscape = Screen.width >= Screen.height;
            Rect viewport = landscape ? new Rect(0f, 0f, 0.72f, MapViewportHeight)
                : new Rect(0f, 0.36f, 1f, MapViewportHeight - 0.36f);
            if (mapCamera.rect != viewport) mapCamera.rect = viewport;
            if (controlsPanel == null) return;
            StretchText(controlsPanel, landscape ? new Vector2(0.72f, 0f) : Vector2.zero,
                landscape ? new Vector2(1f, MapViewportHeight) : new Vector2(1f, 0.36f));
        }

        private static void ControlRect(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(left, 1f);
            rect.anchorMax = new Vector2(right, 1f);
            rect.offsetMin = new Vector2(0f, -top - height);
            rect.offsetMax = new Vector2(0f, -top);
        }

        private Text ControlText(string value, Transform parent, float top, float height, int size,
            float left = 0f, float right = 1f)
        {
            var text = CreateText("Control label", parent, value, TextColor, size);
            text.alignment = TextAnchor.MiddleLeft;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = size;
            ControlRect(text.rectTransform, left, right, top, height);
            return text;
        }

        private Button ControlButton(string caption, Transform parent, float left, float right,
            float top, UnityEngine.Events.UnityAction action)
        {
            var rect = CreatePanel("Control button", parent, BorderColor);
            ControlRect(rect, left, right, top, 36f);
            rect.GetComponent<Image>().raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var text = CreateText("Button caption", rect, caption, TextColor, 13);
            StretchText(text.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 13;
            button.onClick.AddListener(action);
            return button;
        }

        private InputField ControlInput(Transform parent, float left, float right, float top)
        {
            var rect = CreatePanel("Numeric field", parent, BorderColor);
            ControlRect(rect, left, right, top, 36f);
            rect.GetComponent<Image>().raycastTarget = true;
            var text = CreateText("Field value", rect, "", TextColor, 15);
            StretchText(text.rectTransform, Vector2.zero, Vector2.one);
            text.rectTransform.offsetMin = new Vector2(8f, 2f);
            text.rectTransform.offsetMax = new Vector2(-8f, -2f);
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            var input = rect.gameObject.AddComponent<InputField>();
            input.targetGraphic = rect.GetComponent<Image>();
            input.textComponent = text;
            input.characterLimit = 16;
            input.onEndEdit.AddListener(_ => CommitFields());
            return input;
        }

        private Slider ControlSlider(Transform parent, float left, float right, float top,
            float min = 0f, float max = 1f, bool wholeNumbers = false)
        {
            var track = CreatePanel("Parameter slider", parent, BorderColor);
            ControlRect(track, left, right, top, 28f);
            track.GetComponent<Image>().raycastTarget = true;
            var handleArea = new GameObject("Handle area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(track, false);
            StretchText(handleArea, Vector2.zero, Vector2.one);
            handleArea.offsetMin = new Vector2(8f, 0f);
            handleArea.offsetMax = new Vector2(-8f, 0f);
            var handle = CreatePanel("Slider handle", handleArea, TextColor);
            handle.sizeDelta = new Vector2(16f, 0f);
            handle.GetComponent<Image>().raycastTarget = true;
            var slider = track.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.handleRect = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            return slider;
        }

        private void RefreshControls(bool force = false)
        {
            if (sourceTitle == null) return;
            selectedSourceIndex = SourceCount == 0 ? 0 : Mathf.Clamp(selectedSourceIndex, 0, SourceCount - 1);
            var source = SelectedSource;
            bool hasSource = source != null;
            previousSource.interactable = nextSource.interactable = SourceCount > 1;
            xInput.interactable = yInput.interactable = sizeInput.interactable = hasSource;
            xSlider.interactable = ySlider.interactable = sizeSlider.interactable = emissionSlider.interactable = hasSource;
            lightingSlider.interactable = source is IndustrialZoneData;
            removeSourceButton.interactable = hasSource;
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
            string preset;
            switch (ActivePresetEmission())
            {
                case 0f: preset = "A: strefy wyłączone (f = 0)"; break;
                case 1f: preset = "B: pełna emisja stref (f = 1)"; break;
                case 0.5f: preset = "C: połowa emisji stref (f = 0,5)"; break;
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
            if (Glow == null || xInput == null) return;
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

        private bool TryUpdateSelectedSource(Vector2? positionKm = null, float? emission = null,
            int? population = null, float? areaKm2 = null, ZoneLightingType? lightingType = null)
        {
            bool changed;
            if (SelectedSource is CityData city)
                changed = liveScenario.TryUpdateCity(selectedSourceIndex, positionKm ?? city.PositionKm,
                    emission ?? city.Emission, population ?? city.Population);
            else if (SelectedSource is IndustrialZoneData zone)
                changed = liveScenario.TryUpdateZone(selectedSourceIndex - cities.Count, positionKm ?? zone.PositionKm,
                    emission ?? zone.Emission, areaKm2 ?? zone.IlluminatedAreaKm2, lightingType ?? zone.LightingType);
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
            if (selectedSourceMarker == null || sourceTitle == null) return;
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
            controlsPanel = selectedSourceMarker = null;
            sourceTitle = sizeCaption = emissionCaption = scenarioCaption = formError = lightingCaption = null;
            xInput = yInput = sizeInput = null;
            previousSource = nextSource = removeSourceButton = null;
            xSlider = ySlider = sizeSlider = emissionSlider = lightingSlider = null;
            draggedSource = null;
        }
    }
}
