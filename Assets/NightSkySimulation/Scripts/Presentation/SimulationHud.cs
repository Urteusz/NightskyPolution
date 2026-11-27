using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightSkySimulation.Presentation
{
    /// <summary>
    /// Interfejs ułożony w scenie. Wygląd i położenie ustawia się w edytorze;
    /// SimulationMapView tylko podpina akcje i wpisuje wartości.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SimulationHud : MonoBehaviour
    {
        public static readonly float[] PresetEmissions = { 0f, 0.5f, 1f };

        [Header("Mapa")]
        [Tooltip("Canvas z nagłówkiem i panelem. Linijki, znaczniki i opisy źródeł są do niego dokładane w czasie gry.")]
        public Canvas mapCanvas;
        [Tooltip("Pusty prostokąt, w którym kamera rysuje mapę. Ustaw go tak, żeby nie zachodził na panele.")]
        public RectTransform mapArea;
        [Tooltip("Pasek skali poświaty; teksturę wypełnia kod.")]
        public RawImage glowLegend;
        public Text observerReadout;
        public Button openObserver;

        [Header("Scenariusze A, B, C (0%, 50%, 100%)")]
        public Button[] presetButtons = new Button[3];
        public Text scenarioCaption;

        [Header("Edycja źródła")]
        public Button addSource;
        [Tooltip("Wiersz z wyborem Miasto / Strefa, pokazywany po kliknięciu Dodaj źródło.")]
        public GameObject sourceTypeChoices;
        public Button addCity;
        public Button addZone;
        [Tooltip("Podpowiedź chowana na czas wyboru typu nowego źródła.")]
        public GameObject sourceHint;
        public Button removeSource;
        public Button previousSource;
        public Button nextSource;
        public Text sourceTitle;
        public InputField xInput;
        public InputField yInput;
        public Slider xSlider;
        public Slider ySlider;
        public Text sizeCaption;
        public InputField sizeInput;
        public Slider sizeSlider;
        public Text emissionCaption;
        public Slider emissionSlider;
        public Text lightingCaption;
        public Slider lightingSlider;
        [Tooltip("Opcjonalny przycisk przełączający lampy strefy (sód / LED). Podpis ustawia kod.")]
        public Button lampButton;
        public Text formError;
        public Button resetData;

        [Header("Widok z ziemi")]
        [Tooltip("Osobny Canvas, ukryty do czasu otwarcia widoku nieba.")]
        public GameObject observerHud;
        [Tooltip("Kolejno: pozycja, kierunek, wysokość nad horyzontem, średnia R półsfery, R w kierunku, μ.")]
        public Text[] skyValues = new Text[6];
        public Button[] skyPresetButtons = new Button[3];
        public Button closeObserver;

        [Header("Kolory stanów")]
        public Color activeFill = UiKit.AccentColor;
        public Color activeHover = UiKit.AccentHoverColor;
        public Color activeText = UiKit.AccentTextColor;
        public Color disabledText = UiKit.DisabledTextColor;
        public Color disabledSliderFill = UiKit.BorderColor;

        // Kolory ustawione w scenie, zapamiętane przy pierwszej zmianie stanu.
        private readonly Dictionary<Graphic, Color> baseColors = new Dictionary<Graphic, Color>();
        private readonly Dictionary<Button, ColorBlock> baseBlocks = new Dictionary<Button, ColorBlock>();

        public List<string> MissingReferences()
        {
            var missing = new List<string>();
            void Need(Object value, string name)
            {
                if (value == null) missing.Add("Interfejs: brak pola " + name + ".");
            }
            void NeedAll<T>(T[] values, int count, string name) where T : Object
            {
                if (values == null || values.Length != count) missing.Add($"Interfejs: {name} musi mieć {count} elementy.");
                else for (int i = 0; i < count; i++) Need(values[i], $"{name}[{i}]");
            }

            Need(mapCanvas, nameof(mapCanvas)); Need(mapArea, nameof(mapArea)); Need(glowLegend, nameof(glowLegend));
            Need(observerReadout, nameof(observerReadout)); Need(openObserver, nameof(openObserver));
            NeedAll(presetButtons, PresetEmissions.Length, nameof(presetButtons)); Need(scenarioCaption, nameof(scenarioCaption));
            Need(addSource, nameof(addSource)); Need(sourceTypeChoices, nameof(sourceTypeChoices));
            Need(addCity, nameof(addCity)); Need(addZone, nameof(addZone)); Need(sourceHint, nameof(sourceHint));
            Need(removeSource, nameof(removeSource)); Need(previousSource, nameof(previousSource)); Need(nextSource, nameof(nextSource));
            Need(sourceTitle, nameof(sourceTitle)); Need(xInput, nameof(xInput)); Need(yInput, nameof(yInput));
            Need(xSlider, nameof(xSlider)); Need(ySlider, nameof(ySlider)); Need(sizeCaption, nameof(sizeCaption));
            Need(sizeInput, nameof(sizeInput)); Need(sizeSlider, nameof(sizeSlider)); Need(emissionCaption, nameof(emissionCaption));
            Need(emissionSlider, nameof(emissionSlider)); Need(lightingCaption, nameof(lightingCaption));
            Need(lightingSlider, nameof(lightingSlider)); Need(formError, nameof(formError)); Need(resetData, nameof(resetData));
            Need(observerHud, nameof(observerHud)); NeedAll(skyValues, 6, nameof(skyValues));
            NeedAll(skyPresetButtons, PresetEmissions.Length, nameof(skyPresetButtons)); Need(closeObserver, nameof(closeObserver));
            return missing;
        }

        public void ShowActivePreset(float? active)
        {
            ShowActivePreset(presetButtons, active);
            ShowActivePreset(skyPresetButtons, active);
        }

        private void ShowActivePreset(Button[] buttons, float? active)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                if (!baseBlocks.TryGetValue(button, out var block)) baseBlocks[button] = block = button.colors;
                bool on = active == PresetEmissions[i];
                var highlighted = block;
                highlighted.normalColor = highlighted.pressedColor = activeFill;
                highlighted.highlightedColor = highlighted.selectedColor = activeHover;
                button.colors = on ? highlighted : block;
                var caption = button.GetComponentInChildren<Text>(true);
                if (caption == null) continue;
                Color baseColor = BaseColor(caption);
                caption.color = on ? activeText : baseColor;
            }
        }

        /// <summary>Wyłączona kontrolka gasi też tekst i wypełnienie suwaka, nie tylko tło.</summary>
        public void SetInteractable(Selectable control, bool on)
        {
            if (control.interactable == on) return;
            control.interactable = on;
            foreach (var text in control.GetComponentsInChildren<Text>(true))
            {
                Color baseColor = BaseColor(text);
                text.color = on ? baseColor : disabledText;
            }
            if (control is Slider slider && slider.fillRect != null && slider.fillRect.TryGetComponent(out Image fill))
            {
                Color baseColor = BaseColor(fill);
                fill.color = on ? baseColor : disabledSliderFill;
            }
        }

        private Color BaseColor(Graphic graphic)
        {
            if (!baseColors.TryGetValue(graphic, out var color)) baseColors[graphic] = color = graphic.color;
            return color;
        }
    }
}
