using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NightSkySimulation.Model;
using NightSkySimulation.Simulation;
using NightSkySimulation.Validation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NightSkySimulation.Presentation
{
    [DisallowMultipleComponent]
    public sealed partial class SimulationMapView : MonoBehaviour
    {
        [SerializeField] private SimulationScenario scenario;
        [SerializeField] private Camera mapCamera;
        [SerializeField] private Material unlitMaterial;
        [SerializeField, Range(0f, 10f), Tooltip("Mnożnik γ do analizy wrażliwości (1 = wartości ze źródeł; typ strefy ustawia się w scenariuszu)")]
        private float gammaScale = 1f;

        public GlowGrid Glow { get; private set; }

        // Play Mode copy of the scenario; the live Inspector edits this, never the asset.
        private SimulationScenario liveScenario;
        private IReadOnlyList<CityData> cities => liveScenario.Cities;
        private IReadOnlyList<IndustrialZoneData> zones => liveScenario.Zones;
        private readonly Color32[] glowPixels = new Color32[GlowGrid.Size * GlowGrid.Size];
        private Texture2D glowTexture;
        private float logAt = -1f;
        private const float MapViewportHeight = 0.74f;
        private Vector2? observerPointKm;
        private Text observerReadout;
        private RectTransform observerMarker;
        // Display-only colour scale for R (log10), not a model constant.
        private const float GlowScaleMinR = 0.01f;
        private const float GlowScaleMaxR = 10f;
        private static readonly Color32[] GlowStops =
        {
            // First stop is the map ground, so the glow rises out of the night instead of covering it.
            new Color32(18, 18, 18, 255), new Color32(42, 31, 24, 255), new Color32(78, 48, 32, 255),
            new Color32(138, 74, 34, 255), new Color32(199, 116, 44, 255), new Color32(235, 174, 90, 255),
            new Color32(255, 241, 214, 255)
        };

        private readonly List<Object> ownedResources = new List<Object>();
        private readonly List<MapLabel> labels = new List<MapLabel>();
        private GameObject generatedRoot;
        private RectTransform canvasRect;
        private Font font;
        private MapNavigation navigation;
        private Mesh gridMesh;
        private Mesh axesMesh;
        private Mesh borderMesh;
        private readonly List<Vector3> gridVertices = new List<Vector3>();
        private readonly List<int> gridTriangles = new List<int>();
        private readonly List<Text> rulerLabels = new List<Text>();
        private readonly List<RectTransform> rulerTicks = new List<RectTransform>();
        private RectTransform rulers;
        private RectTransform bottomRuler;
        private RectTransform leftRuler;
        private Text xAxisTitle;
        private Text yAxisTitle;
        private Rect lastGridViewport;
        private Vector3 lastGridPosition;
        private float lastGridSize = -1f;
        private Vector2 lastCanvasSize;
        private float lastCanvasScale;
        private Rect mapContentBounds;
        private const float RulerWidth = 48f;
        private const float RulerHeight = 28f;
        private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        private const float MajorTickLength = 7f;
        private const float MinorTickLength = 4f;
        private static readonly Color MarkerColor = new Color32(242, 240, 236, 255);
        private static readonly Color GroundColor = new Color32(18, 18, 18, 255);
        // Header, rulers, tooltips and the camera background share one colour.
        private static readonly Color PanelColor = new Color32(15, 15, 15, 255);
        private static readonly Color TextColor = new Color32(237, 235, 231, 255);
        private static readonly Color MutedTextColor = new Color32(161, 158, 153, 255);
        private static readonly Color BorderColor = new Color32(42, 42, 42, 255);
        private static readonly Color TooltipBorderColor = new Color32(51, 50, 48, 255);
        private static readonly Color LeaderColor = new Color32(107, 104, 100, 255);
        private static readonly Color GridColor = new Color32(94, 91, 87, 255);
        private static readonly Color AxesColor = new Color32(143, 139, 133, 255);
        public SimulationScenario Scenario => scenario;

        private sealed class MapLabel
        {
            public RectTransform Rect;
            public Vector3 WorldPosition;
            public Vector2 Offset;
            public bool HoverOnly;
            public float HitRadius;
            public bool Diamond;
            public RectTransform Leader;
            public Text Content;
            public bool IsCity;
            public int SourceIndex = -1;
            public Transform Marker;
            public Vector2 BuiltAtKm;
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
                Rebuild();
        }

        [ContextMenu("Rebuild map (Play Mode)")]
        public void Rebuild()
        {
            if (!Application.isPlaying)
                return;
            ClearGenerated();
            DestroyLiveScenario();
            var errors = ScenarioValidator.Validate(scenario);
            if (mapCamera == null)
                errors.Add("Nie przypisano kamery mapy.");
            else if (!mapCamera.TryGetComponent(out navigation))
                errors.Add("Kamera mapy wymaga komponentu MapNavigation.");
            if (unlitMaterial == null)
                errors.Add("Nie przypisano materiału mapy.");
            if (errors.Count > 0)
            {
                Debug.LogError("Nie można utworzyć mapy:\n" + string.Join("\n", errors), this);
                return;
            }

            liveScenario = Instantiate(scenario);
            liveScenario.name = scenario.name + " (na żywo)";
            liveScenario.hideFlags = HideFlags.DontSave;
            selectedSourceIndex = 0;
            lastPresetEmission = null;
            Build(resetView: true);
        }

        private void Build(bool resetView)
        {
            generatedRoot = new GameObject("Generated map");
            // Presentation uses absolute model coordinates, independent of the host transform.
            generatedRoot.transform.SetParent(transform, false);
            generatedRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            generatedRoot.transform.localScale = Vector3.one;

            if (resetView)
            {
                mapCamera.orthographic = true;
                mapCamera.transform.SetPositionAndRotation(new Vector3(0f, 200f, 0f), Quaternion.Euler(90f, 0f, 0f));
                mapCamera.clearFlags = CameraClearFlags.SolidColor;
                mapCamera.backgroundColor = PanelColor;
                UpdateControlsLayout();
                mapCamera.nearClipPlane = 0.1f;
                mapCamera.farClipPlane = 400f;
                navigation.ResetView();
            }

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildMap();
            RecomputeGlow();
            RefreshControls(true);
            LogGlow();
            Canvas.ForceUpdateCanvases();
            UpdateGridAndRulers();
            UpdateLayout();
            navigation.SetSourceView(this);
        }

        private void RecomputeGlow()
        {
            var p = GlowModelParameters.Default.WithGammaScale(gammaScale);
            Glow = GlowGrid.Compute(cities, zones, p);
            float minLog = Mathf.Log10(GlowScaleMinR);
            float span = Mathf.Log10(GlowScaleMaxR) - minLog;
            for (int k = 0; k < glowPixels.Length; k++)
            {
                float r = Glow.Rm[k] + Glow.Rs[k];
                glowPixels[k] = GlowColor(r <= GlowScaleMinR ? 0f : (Mathf.Log10(r) - minLog) / span);
            }
            // Texture row j / column i matches the grid index j * Size + i (model y up, x right).
            glowTexture.SetPixels32(glowPixels);
            glowTexture.Apply(false);
            foreach (var label in labels)
                if (label.SourceIndex >= 0)
                    label.Content.text = SourceLabelText(label, p);
            UpdateObserverReadout();
            RefreshControls();
            if (observerCamera != null && !skyPresetChanging)
            {
                skyFieldDirty = true;
                skyPreset = ActivePresetEmission() ?? -1f;
            }
        }

        private void UpdateObserverReadout()
        {
            if (observerReadout == null) return;
            openObserver.interactable = observerPointKm.HasValue;
            if (!observerPointKm.HasValue)
            {
                observerReadout.text = "Punkt obserwacyjny: kliknij PPM na mapie.\n"
                    + "Odczyt pokaże Rm, Rs, R i μ w wybranym miejscu.";
                return;
            }

            Vector2 point = observerPointKm.Value;
            // Liczymy w miejscu kliknięcia, bez zaokrąglania do węzła siatki.
            var sample = SampleAt(point);
            observerReadout.text = "Punkt: x = " + point.x.ToString("0.00", Polish)
                + " km, y = " + point.y.ToString("0.00", Polish) + " km"
                + "  |  Rm = " + sample.Rm.ToString("0.#####", Polish)
                + "  |  Rs = " + sample.Rs.ToString("0.#####", Polish)
                + "  |  R = " + sample.R.ToString("0.#####", Polish)
                + "\nμ = " + sample.Mu.ToString("0.00", Polish) + " mag/arcsec²"
                + "  |  Udział stref = " + sample.ZoneSharePercent.ToString("0.##", Polish) + "%"
                + "  |  Rm, Rs, R: względem naturalnego tła. PPM zmienia punkt.";
        }

        private void UpdateObserverSelection()
        {
            var mouse = Mouse.current;
            if (mouse == null || !Application.isFocused || navigation.IsDragging
                || mouse.leftButton.isPressed || mouse.middleButton.isPressed
                || !mouse.rightButton.wasPressedThisFrame) return;

            Vector2 pointer = mouse.position.ReadValue();
            if (!mapCamera.pixelRect.Contains(pointer)
                || !mapContentBounds.Contains(ScreenToCanvas(pointer))) return;
            if (!navigation.TryMapPoint(pointer, out Vector3 world)) return;
            Vector2 point = MapCoordinates.ToModel(world);
            if (point.x < SimulationScenario.MinCoordinateKm || point.x > SimulationScenario.MaxCoordinateKm
                || point.y < SimulationScenario.MinCoordinateKm || point.y > SimulationScenario.MaxCoordinateKm) return;

            observerPointKm = point;
            UpdateObserverReadout();
        }

        private void UpdateObserverMarker()
        {
            if (observerMarker == null) return;
            if (!observerPointKm.HasValue)
            {
                observerMarker.gameObject.SetActive(false);
                return;
            }
            Vector3 screen = mapCamera.WorldToScreenPoint(MapCoordinates.ToWorld(observerPointKm.Value));
            Vector2 position = ScreenToCanvas(screen);
            bool visible = screen.z > 0f && mapCamera.pixelRect.Contains(screen)
                && mapContentBounds.Contains(position);
            observerMarker.gameObject.SetActive(visible);
            if (!visible) return;

            observerMarker.anchoredPosition = position;
            observerMarker.SetAsLastSibling();
        }

        private static Color32 GlowColor(float t)
        {
            float x = Mathf.Clamp01(t) * (GlowStops.Length - 1);
            int k = Mathf.Min((int)x, GlowStops.Length - 2);
            return Color32.Lerp(GlowStops[k], GlowStops[k + 1], x - k);
        }

        private SourceData Source(MapLabel label) =>
            label.IsCity ? (SourceData)cities[label.SourceIndex] : zones[label.SourceIndex];

        private string SourceLabelText(MapLabel label, in GlowModelParameters p)
        {
            var source = Source(label);
            string size = label.IsCity
                ? ((CityData)source).Population.ToString("N0", Polish) + " osób"
                : ((IndustrialZoneData)source).IlluminatedAreaKm2.ToString("0.##", Polish) + " km²";
            var text = new StringBuilder(source.DisplayName).Append('\n').Append(size)
                .Append("  |  Emisja: ").Append(source.Emission.ToString("0.##", Polish))
                .Append("\nx: ").Append(source.PositionKm.x.ToString("0.##", Polish))
                .Append(" km, y: ").Append(source.PositionKm.y.ToString("0.##", Polish)).Append(" km");
            if (!label.IsCity)
            {
                var lighting = ((IndustrialZoneData)source).LightingType;
                text.Append("\nTyp: ").Append(LightingTypeName(lighting)).Append(" (γ = ")
                    .Append(GlowModelParameters.BaseGamma(lighting).ToString("0.###", Polish)).Append(')');
            }
            var s = GlowModel.Evaluate(cities, zones, source.PositionKm, p);
            text.Append("\nR = ").Append(s.R.ToString("0.###", Polish))
                .Append("  |  μ = ").Append(s.Mu.ToString("0.00", Polish)).Append(" mag/arcsec²");
            return text.ToString();
        }

        private void Update()
        {
            if (generatedRoot == null || Glow == null) return;
            if (!Mathf.Approximately(gammaScale, Glow.Parameters.GammaScale))
                RecomputeGlow();
            // Log once the values settle, not on every slider step.
            if (logAt >= 0f && Time.unscaledTime >= logAt)
            {
                logAt = -1f;
                LogGlow();
            }
        }

        /// <summary>Play Mode copy of the scenario; edit it, then call ApplyLiveChanges.</summary>
        public SimulationScenario LiveScenario => liveScenario;

        public GlowSample SampleAt(Vector2 positionKm) =>
            GlowModel.Evaluate(cities, zones, positionKm, Glow.Parameters);

        public void ApplyLiveChanges()
        {
            if (generatedRoot == null) return;
            int sourceLabels = 0;
            int cityLabels = 0;
            foreach (var label in labels)
                if (label.SourceIndex >= 0)
                {
                    sourceLabels++;
                    if (label.IsCity) cityLabels++;
                }
            if (sourceLabels != cities.Count + zones.Count || cityLabels != cities.Count)
            {
                // Sources were added or removed: rebuild markers, keep the live copy and the view.
                ClearGenerated();
                Build(resetView: false);
                return;
            }
            foreach (var label in labels)
            {
                if (label.SourceIndex < 0) continue;
                Vector2 positionKm = Source(label).PositionKm;
                // Marker vertices are built in absolute coordinates, so the transform holds only the displacement.
                label.Marker.position = MapCoordinates.ToWorld(positionKm) - MapCoordinates.ToWorld(label.BuiltAtKm);
                label.WorldPosition = MapCoordinates.ToWorld(positionKm, height: 0.15f);
            }
            RecomputeGlow();
            logAt = Time.unscaledTime + 0.5f;
        }

        private void LogGlow()
        {
            var log = new StringBuilder("Poświata (mnożnik γ = " + gammaScale.ToString("0.##", Polish) + "):");
            var parameters = Glow.Parameters;
            foreach (var city in cities)
                AppendSample(log, city, parameters);
            foreach (var zone in zones)
                AppendSample(log, zone, parameters);

            int best = 0;
            for (int k = 1; k < Glow.Rm.Count; k++)
                if (Glow.Rm[k] + Glow.Rs[k] > Glow.Rm[best] + Glow.Rs[best]) best = k;
            Vector2 at = GlowGrid.PointKm(best % GlowGrid.Size, best / GlowGrid.Size);
            log.Append("\nMaksimum na siatce: R = ").Append((Glow.Rm[best] + Glow.Rs[best]).ToString("0.###", Polish))
                .Append(" w (").Append(at.x.ToString("0", Polish)).Append(", ").Append(at.y.ToString("0", Polish)).Append(") km");
            Debug.Log(log.ToString(), this);
        }

        private void AppendSample(StringBuilder log, SourceData source, in GlowModelParameters parameters)
        {
            var s = GlowModel.Evaluate(cities, zones, source.PositionKm, parameters);
            log.Append('\n').Append(source.DisplayName)
                .Append(": Rm = ").Append(s.Rm.ToString("0.###", Polish))
                .Append(", Rs = ").Append(s.Rs.ToString("0.###", Polish))
                .Append(", R = ").Append(s.R.ToString("0.###", Polish))
                .Append(", μ = ").Append(s.Mu.ToString("0.00", Polish)).Append(" mag/arcsec²")
                .Append(", udział stref = ").Append(s.ZoneSharePercent.ToString("0.#", Polish)).Append('%');
        }

        private static string LightingTypeName(ZoneLightingType type)
        {
            switch (type)
            {
                case ZoneLightingType.IndustrialAverage: return "Przemysł przeciętny";
                case ZoneLightingType.AirfieldLike: return "Węzeł całonocny (jak lotnisko)";
                case ZoneLightingType.Conventional: return "Bardzo intensywne oświetlenie";
                default: return type.ToString();
            }
        }

        private Material MakeMaterial(Color color)
        {
            var material = new Material(unlitMaterial) { name = "Map " + color };
            material.SetColor("_BaseColor", color);
            ownedResources.Add(material);
            return material;
        }

        private void BuildMap()
        {
            var background = MakeMaterial(GroundColor);
            var grid = MakeMaterial(GridColor);
            var axes = MakeMaterial(AxesColor);
            var border = MakeMaterial(MutedTextColor);
            var markerMaterial = MakeMaterial(MarkerColor);
            var outlineMaterial = MakeMaterial(GroundColor);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddQuad(vertices, triangles, new Vector2(-75f, -75f), new Vector2(75f, 75f), 0f);
            CreateMesh("Map background", vertices, triangles, background);

            // Glow layer: texel centres sit on the grid nodes at -75..75 km.
            glowTexture = new Texture2D(GlowGrid.Size, GlowGrid.Size, TextureFormat.RGBA32, false)
                { name = "Glow", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            ownedResources.Add(glowTexture);
            var glowMaterial = MakeMaterial(Color.white);
            glowMaterial.mainTexture = glowTexture;
            if (glowMaterial.HasProperty("_BaseMap")) glowMaterial.SetTexture("_BaseMap", glowTexture);
            vertices.Clear(); triangles.Clear();
            AddQuad(vertices, triangles, new Vector2(-75f, -75f), new Vector2(75f, 75f), 0.01f);
            float u0 = 0.5f / GlowGrid.Size, u1 = 1f - u0;
            var uv = new List<Vector2> { new Vector2(u0, u0), new Vector2(u0, u1), new Vector2(u1, u1), new Vector2(u1, u0) };
            CreateMeshObject("Glow", vertices, triangles, glowMaterial, uv);

            vertices.Clear(); triangles.Clear();
            gridMesh = CreateMesh("Adaptive grid", vertices, triangles, grid);
            axesMesh = CreateMesh("Axes", vertices, triangles, axes);
            borderMesh = CreateMesh("Map boundary", vertices, triangles, border);
            gridMesh.MarkDynamic();
            axesMesh.MarkDynamic();
            borderMesh.MarkDynamic();

            for (int i = 0; i < cities.Count; i++)
                BuildMarker(cities[i], true, i, markerMaterial, outlineMaterial);
            for (int i = 0; i < zones.Count; i++)
                BuildMarker(zones[i], false, i, markerMaterial, outlineMaterial);
        }

        private void BuildMarker(SourceData source, bool isCity, int index, Material fill, Material outline)
        {
            // Flat light shape over a ground-coloured rim, so it reads on the night and in the glow core.
            int segments = isCity ? 32 : 4;
            float radius = isCity ? 1.4f : 1.6f;
            var marker = CreateMeshObject(source.DisplayName + " [" + source.Id + "]",
                MarkerShape(source.PositionKm, segments, radius * 0.72f, 0.15f, out var triangles), triangles, fill);
            var rim = CreateMeshObject("Outline", MarkerShape(source.PositionKm, segments, radius, 0.14f, out triangles),
                triangles, outline);
            rim.transform.SetParent(marker.transform, true);
            // Text is filled by RecomputeGlow, which also adds R and μ at the source.
            var label = AddMapLabel("", source.PositionKm, TextColor, new Vector2(0f, isCity ? 62f : 72f), 13,
                new Vector2(300f, isCity ? 100f : 118f), true, radius, !isCity);
            label.IsCity = isCity;
            label.SourceIndex = index;
            label.Marker = marker.transform;
            label.BuiltAtKm = source.PositionKm;
        }

        private static List<Vector3> MarkerShape(Vector2 center, int segments, float radius, float height,
            out List<int> triangles)
        {
            var vertices = new List<Vector3> { MapCoordinates.ToWorld(center, height: height) };
            triangles = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                var p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vertices.Add(MapCoordinates.ToWorld(p, height: height));
                triangles.Add(0); triangles.Add((i + 1) % segments + 1); triangles.Add(i + 1);
            }
            return vertices;
        }

        private void BuildCanvas()
        {
            var go = new GameObject("Map information", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(generatedRoot.transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            // In linear colour space UI vertex colours are stored as 8-bit linear values, which crushes
            // dark panels (#0F0F0F renders as #0D0D0D) and breaks the match with the camera background.
            canvas.vertexColorAlwaysGammaSpace = true;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 800f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = go.GetComponent<RectTransform>();

            rulers = new GameObject("Coordinate rulers", typeof(RectTransform)).GetComponent<RectTransform>();
            rulers.SetParent(canvasRect, false);
            StretchText(rulers, Vector2.zero, Vector2.one);
            bottomRuler = CreatePanel("X ruler", rulers, PanelColor);
            leftRuler = CreatePanel("Y ruler", rulers, PanelColor);
            xAxisTitle = CreateText("X unit", rulers, "x [km]", TextColor, 11);
            yAxisTitle = CreateText("Y unit", rulers, "y [km]", TextColor, 11);

            var header = CreatePanel("Header", go.transform, PanelColor);
            StretchText(header, new Vector2(0f, MapViewportHeight), Vector2.one);
            var headerRect = new GameObject("Title and legend", typeof(RectTransform)).GetComponent<RectTransform>();
            headerRect.SetParent(header, false);
            StretchText(headerRect, new Vector2(0f, 0.38f), Vector2.one);
            var title = CreateText("Title", headerRect, "Sztuczna poświata nieba", TextColor, 24);
            title.alignment = TextAnchor.MiddleLeft;
            StretchText(title.rectTransform, new Vector2(0.03f, 0.63f), new Vector2(0.58f, 0.94f));
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 16; title.resizeTextMaxSize = 24;
            var legend = CreateText("Legend", headerRect,
                "<color=#" + ColorUtility.ToHtmlStringRGB(MarkerColor) + ">●</color> Miasto     <color=#"
                + ColorUtility.ToHtmlStringRGB(MarkerColor) + ">◆</color> Strefa przemysłowo-logistyczna",
                TextColor, 14);
            legend.alignment = TextAnchor.MiddleLeft;
            StretchText(legend.rectTransform, new Vector2(0.03f, 0.43f), new Vector2(0.58f, 0.62f));
            legend.resizeTextForBestFit = true; legend.resizeTextMinSize = 11; legend.resizeTextMaxSize = 14;
            var help = CreateText("Navigation help", headerRect,
                "LPM: źródło lub mapa   |   ŚPM: mapa   |   PPM: punkt   |   Kółko: zoom   |   R: reset",
                MutedTextColor, 12);
            help.alignment = TextAnchor.MiddleLeft;
            StretchText(help.rectTransform, new Vector2(0.03f, 0.04f), new Vector2(0.58f, 0.43f));
            help.resizeTextForBestFit = true; help.resizeTextMinSize = 9; help.resizeTextMaxSize = 12;
            BuildGlowLegend(headerRect);

            observerReadout = CreateText("Observer readout", header, "", TextColor, 14);
            observerReadout.alignment = TextAnchor.MiddleLeft;
            observerReadout.resizeTextForBestFit = true;
            observerReadout.resizeTextMinSize = 10;
            observerReadout.resizeTextMaxSize = 14;
            StretchText(observerReadout.rectTransform, new Vector2(0.03f, 0.03f), new Vector2(0.75f, 0.36f));
            BuildObserverButton(header);

            observerMarker = new GameObject("Observer marker", typeof(RectTransform)).GetComponent<RectTransform>();
            observerMarker.SetParent(canvasRect, false);
            PlaceRect(observerMarker, Vector2.zero, new Vector2(24f, 24f));
            PlaceRect(CreatePanel("Observer horizontal border", observerMarker, PanelColor), Vector2.zero, new Vector2(24f, 6f));
            PlaceRect(CreatePanel("Observer vertical border", observerMarker, PanelColor), Vector2.zero, new Vector2(6f, 24f));
            var observerColor = new Color32(112, 214, 224, 255);
            PlaceRect(CreatePanel("Observer horizontal", observerMarker, observerColor), Vector2.zero, new Vector2(20f, 2f));
            PlaceRect(CreatePanel("Observer vertical", observerMarker, observerColor), Vector2.zero, new Vector2(2f, 20f));
            observerMarker.gameObject.SetActive(false);

            var divider = CreatePanel("Header divider", header, BorderColor);
            divider.anchorMin = Vector2.zero;
            divider.anchorMax = new Vector2(1f, 0f);
            divider.pivot = new Vector2(0.5f, 0f);
            divider.sizeDelta = new Vector2(0f, 1f);
            divider.anchoredPosition = Vector2.zero;
            BuildControls();
        }

        private void BuildGlowLegend(RectTransform header)
        {
            const float left = 0.62f, right = 0.95f;
            var caption = CreateText("Glow legend caption", header,
                "Poświata R (względem naturalnego tła), skala logarytmiczna", TextColor, 12);
            caption.alignment = TextAnchor.LowerLeft;
            StretchText(caption.rectTransform, new Vector2(left, 0.64f), new Vector2(0.98f, 0.84f));
            caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 9; caption.resizeTextMaxSize = 12;

            var texture = new Texture2D(64, 1, TextureFormat.RGBA32, false)
                { name = "Glow legend", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < texture.width; x++)
                texture.SetPixel(x, 0, GlowColor(x / (texture.width - 1f)));
            texture.Apply(false);
            ownedResources.Add(texture);
            var bar = new GameObject("Glow legend", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            bar.transform.SetParent(header, false);
            var image = bar.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            var outline = bar.AddComponent<Outline>();
            outline.effectColor = BorderColor;
            outline.effectDistance = new Vector2(1f, -1f);
            StretchText((RectTransform)bar.transform, new Vector2(left, 0.48f), new Vector2(right, 0.60f));

            int decades = Mathf.RoundToInt(Mathf.Log10(GlowScaleMaxR / GlowScaleMinR));
            for (int k = 0; k <= decades; k++)
            {
                float x = Mathf.Lerp(left, right, k / (float)decades);
                var mark = CreatePanel("Glow tick mark", header, MutedTextColor);
                mark.anchorMin = mark.anchorMax = new Vector2(x, 0.48f);
                mark.pivot = new Vector2(0.5f, 1f);
                mark.sizeDelta = new Vector2(1f, 5f);
                mark.anchoredPosition = Vector2.zero;
                string value = (GlowScaleMinR * Mathf.Pow(10f, k)).ToString("0.##", Polish);
                var tick = CreateText("Glow tick", header, k == decades ? "≥ " + value : value, MutedTextColor, 11);
                StretchText(tick.rectTransform, new Vector2(x - 0.04f, 0.26f), new Vector2(x + 0.04f, 0.46f));
            }
        }

        private static RectTransform CreatePanel(string label, Transform parent, Color color)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static void StretchText(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private Text CreateText(string label, Transform parent, string content, Color color, int size)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.color = color;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private MapLabel AddMapLabel(string text, Vector2 position, Color color, Vector2 offset, int fontSize, Vector2 size,
            bool hoverOnly = false, float hitRadius = 0f, bool diamond = false)
        {
            Text content = null;
            RectTransform leader = null;
            if (hoverOnly)
            {
                var go = new GameObject("Label connector", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(canvasRect, false);
                var image = go.GetComponent<Image>();
                image.color = LeaderColor;
                image.raycastTarget = false;
                leader = go.GetComponent<RectTransform>();
                leader.anchorMin = leader.anchorMax = new Vector2(0.5f, 0.5f);
            }
            RectTransform labelRect;
            if (hoverOnly)
            {
                labelRect = CreatePanel("Source details", canvasRect, PanelColor);
                var outline = labelRect.gameObject.AddComponent<Outline>();
                outline.effectColor = TooltipBorderColor;
                outline.effectDistance = new Vector2(1f, -1f);
                content = CreateText("Source description", labelRect, text, color, fontSize);
                content.alignment = TextAnchor.MiddleLeft;
                content.verticalOverflow = VerticalWrapMode.Truncate;
                StretchText(content.rectTransform, Vector2.zero, Vector2.one);
                content.rectTransform.offsetMin = new Vector2(12f, 8f);
                content.rectTransform.offsetMax = new Vector2(-12f, -8f);
                content.resizeTextForBestFit = true;
                content.resizeTextMinSize = 10;
                content.resizeTextMaxSize = fontSize;
            }
            else
            {
                labelRect = CreateText(text, canvasRect, text, color, fontSize).rectTransform;
            }
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = size;
            var label = new MapLabel { Rect = labelRect,
                WorldPosition = MapCoordinates.ToWorld(position, height: hoverOnly ? 0.15f : 0f),
                Offset = offset, HoverOnly = hoverOnly, HitRadius = hitRadius, Diamond = diamond, Leader = leader,
                Content = content };
            labels.Add(label);
            return label;
        }

        private void LateUpdate()
        {
            if (generatedRoot == null) return;
            if (observerCamera != null)
            {
                UpdateObserverView();
                return;
            }
            UpdateControlsLayout();
            UpdateGridAndRulers();
            UpdateObserverSelection();
            UpdateLayout();
        }

        private void UpdateLayout()
        {
            MapLabel hovered = FindHoveredSource();
            foreach (var label in labels)
            {
                Vector3 screen = mapCamera.WorldToScreenPoint(label.WorldPosition);
                bool visible = screen.z > 0f && mapCamera.pixelRect.Contains(screen)
                    && (!label.HoverOnly || label == hovered);
                label.Rect.gameObject.SetActive(visible);
                if (label.Leader != null) label.Leader.gameObject.SetActive(false);
                if (!visible) continue;
                if (label.HoverOnly) label.Rect.SetAsLastSibling();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 point);
                Vector2 desired = point + label.Offset;
                Vector2 half = label.Rect.sizeDelta * 0.5f;
                Vector2 min = ScreenToCanvas(mapCamera.pixelRect.min);
                Vector2 max = ScreenToCanvas(mapCamera.pixelRect.max);
                desired.x = Mathf.Clamp(desired.x, min.x + RulerWidth + half.x, max.x - half.x);
                desired.y = Mathf.Clamp(desired.y, min.y + RulerHeight + half.y, max.y - half.y);
                label.Rect.anchoredPosition = desired;
                if (label.Leader != null)
                {
                    Vector2 end = new Vector2(Mathf.Clamp(point.x, desired.x - half.x, desired.x + half.x),
                        Mathf.Clamp(point.y, desired.y - half.y, desired.y + half.y));
                    Vector2 delta = end - point;
                    label.Leader.anchoredPosition = (point + end) * 0.5f;
                    label.Leader.sizeDelta = new Vector2(delta.magnitude, 1f);
                    label.Leader.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    label.Leader.gameObject.SetActive(delta.magnitude > 4f);
                }
            }
            UpdateObserverMarker();
            UpdateSelectedSourceMarker();
        }

        private Vector2 ScreenToCanvas(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 point);
            return point;
        }

        private static void PlaceRect(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
        }

        private void UpdateGridAndRulers()
        {
            Rect viewport = mapCamera.pixelRect;
            if (gridMesh == null || viewport.width <= 0f || viewport.height <= 0f) return;
            float uiScale = canvasRect.GetComponent<Canvas>().scaleFactor;
            Vector3 center = mapCamera.transform.position;
            if (lastGridViewport == viewport && lastGridPosition == center
                && lastGridSize == mapCamera.orthographicSize && lastCanvasSize == canvasRect.rect.size
                && lastCanvasScale == uiScale) return;
            lastGridViewport = viewport;
            lastGridPosition = center;
            lastGridSize = mapCamera.orthographicSize;
            lastCanvasSize = canvasRect.rect.size;
            lastCanvasScale = uiScale;

            float worldPerPixel = 2f * mapCamera.orthographicSize / viewport.height;
            double step = MapScale.ChooseStep(worldPerPixel, uiScale);
            float halfWidth = viewport.width * worldPerPixel * 0.5f;
            float minX = Mathf.Max(-75f, center.x - halfWidth);
            float maxX = Mathf.Min(75f, center.x + halfWidth);
            float minY = Mathf.Max(-75f, center.z - mapCamera.orthographicSize);
            float maxY = Mathf.Min(75f, center.z + mapCamera.orthographicSize);

            Vector2 viewportMin = ScreenToCanvas(viewport.min);
            Vector2 viewportMax = ScreenToCanvas(viewport.max);
            Vector2 mapMin = ScreenToCanvas(mapCamera.WorldToScreenPoint(
                MapCoordinates.ToWorld(new Vector2(-75f, -75f))));
            Vector2 mapMax = ScreenToCanvas(mapCamera.WorldToScreenPoint(
                MapCoordinates.ToWorld(new Vector2(75f, 75f))));
            // Follow the map border while there is room for the rulers outside it.
            // Once that border leaves the view, keep the rulers inside the viewport.
            Vector2 min = Vector2.Max(viewportMin, mapMin - new Vector2(RulerWidth, RulerHeight));
            Vector2 max = Vector2.Min(viewportMax, mapMax);
            bool rulersVisible = max.x - min.x > RulerWidth && max.y - min.y > RulerHeight;
            rulers.gameObject.SetActive(rulersVisible);
            mapContentBounds = rulersVisible
                ? Rect.MinMaxRect(min.x + RulerWidth, min.y + RulerHeight, max.x, max.y)
                : Rect.zero;
            PlaceRect(bottomRuler, new Vector2((min.x + max.x) * 0.5f, min.y + RulerHeight * 0.5f),
                new Vector2(max.x - min.x, RulerHeight));
            PlaceRect(leftRuler, new Vector2(min.x + RulerWidth * 0.5f, (min.y + max.y) * 0.5f),
                new Vector2(RulerWidth, max.y - min.y));
            PlaceRect(xAxisTitle.rectTransform, new Vector2(max.x - 27f, min.y + RulerHeight * 0.5f), new Vector2(50f, 22f));
            PlaceRect(yAxisTitle.rectTransform, new Vector2(min.x + RulerWidth * 0.5f, max.y - 14f), new Vector2(46f, 22f));

            gridVertices.Clear(); gridTriangles.Clear();
            int usedLabels = 0, usedTicks = 0;
            float xEdge = min.y + RulerHeight, yEdge = min.x + RulerWidth;
            // Half steps give the minor tick marks; only major steps get a grid line and a label.
            foreach (double tick in MapScale.Ticks(minX, maxX, step * 0.5d))
            {
                float value = (float)tick;
                bool major = System.Math.Abs(System.Math.IEEERemainder(tick, step)) < step * 1e-3d;
                Vector2 point = ScreenToCanvas(mapCamera.WorldToScreenPoint(MapCoordinates.ToWorld(new Vector2(value, 0f))));
                if (point.x >= yEdge && point.x <= max.x)
                {
                    float length = major ? MajorTickLength : MinorTickLength;
                    PlaceRulerTick(ref usedTicks, new Vector2(point.x, xEdge - length * 0.5f), new Vector2(1f, length));
                }
                if (!major) continue;
                if (value != 0f && minY <= maxY)
                    AddLine(gridVertices, gridTriangles, new Vector2(value, minY), new Vector2(value, maxY), worldPerPixel, 0.02f);
                // Suppress labels near the corner and unit caption instead of moving them off their grid line.
                if (point.x > yEdge + 25f && point.x < max.x - 75f)
                    PlaceRulerLabel(ref usedLabels, tick, new Vector2(point.x, min.y + RulerHeight * 0.5f - 3f),
                        TextAnchor.MiddleCenter);
            }
            foreach (double tick in MapScale.Ticks(minY, maxY, step * 0.5d))
            {
                float value = (float)tick;
                bool major = System.Math.Abs(System.Math.IEEERemainder(tick, step)) < step * 1e-3d;
                Vector2 point = ScreenToCanvas(mapCamera.WorldToScreenPoint(MapCoordinates.ToWorld(new Vector2(0f, value))));
                if (point.y >= xEdge && point.y <= max.y)
                {
                    float length = major ? MajorTickLength : MinorTickLength;
                    PlaceRulerTick(ref usedTicks, new Vector2(yEdge - length * 0.5f, point.y), new Vector2(length, 1f));
                }
                if (!major) continue;
                if (value != 0f && minX <= maxX)
                    AddLine(gridVertices, gridTriangles, new Vector2(minX, value), new Vector2(maxX, value), worldPerPixel, 0.02f);
                if (point.y > xEdge + 12f && point.y < max.y - 36f)
                    PlaceRulerLabel(ref usedLabels, tick, new Vector2(yEdge - MajorTickLength - 3f - 23f, point.y),
                        TextAnchor.MiddleRight);
            }
            UpdateGridMesh(gridMesh);
            for (int i = usedLabels; i < rulerLabels.Count; i++) rulerLabels[i].gameObject.SetActive(false);
            for (int i = usedTicks; i < rulerTicks.Count; i++) rulerTicks[i].gameObject.SetActive(false);

            gridVertices.Clear(); gridTriangles.Clear();
            if (minY <= 0f && maxY >= 0f && minX <= maxX)
                AddLine(gridVertices, gridTriangles, new Vector2(minX, 0f), new Vector2(maxX, 0f), worldPerPixel * 1.5f, 0.04f);
            if (minX <= 0f && maxX >= 0f && minY <= maxY)
                AddLine(gridVertices, gridTriangles, new Vector2(0f, minY), new Vector2(0f, maxY), worldPerPixel * 1.5f, 0.04f);
            UpdateGridMesh(axesMesh);

            gridVertices.Clear(); gridTriangles.Clear();
            var corners = new[] { new Vector2(-75f, -75f), new Vector2(75f, -75f), new Vector2(75f, 75f), new Vector2(-75f, 75f) };
            for (int i = 0; i < corners.Length; i++)
                AddLine(gridVertices, gridTriangles, corners[i], corners[(i + 1) % 4], worldPerPixel * 1.5f, 0.06f);
            UpdateGridMesh(borderMesh);
        }

        private void UpdateGridMesh(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(gridVertices);
            mesh.SetTriangles(gridTriangles, 0);
            mesh.RecalculateBounds();
        }

        private void PlaceRulerLabel(ref int index, double value, Vector2 position, TextAnchor alignment)
        {
            if (index == rulerLabels.Count)
            {
                var label = CreateText("Coordinate tick", rulers, "", MutedTextColor, 11);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                rulerLabels.Add(label);
            }
            var text = rulerLabels[index++];
            text.gameObject.SetActive(true);
            text.alignment = alignment;
            text.text = value.ToString("0.###", Polish);
            PlaceRect(text.rectTransform, position, new Vector2(46f, 22f));
        }

        private void PlaceRulerTick(ref int index, Vector2 center, Vector2 size)
        {
            if (index == rulerTicks.Count)
                rulerTicks.Add(CreatePanel("Coordinate tick mark", rulers, MutedTextColor));
            var mark = rulerTicks[index++];
            mark.gameObject.SetActive(true);
            PlaceRect(mark, center, size);
        }

        private MapLabel FindHoveredSource()
        {
            var mouse = Mouse.current;
            if (mouse == null || !Application.isFocused || navigation.IsDragging) return null;
            return FindSourceAt(mouse.position.ReadValue());
        }

        private MapLabel FindSourceAt(Vector2 pointer)
        {
            if (!mapContentBounds.Contains(ScreenToCanvas(pointer))) return null;
            MapLabel nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var label in labels)
            {
                if (label.SourceIndex < 0) continue;
                Vector3 screen = mapCamera.WorldToScreenPoint(label.WorldPosition);
                if (screen.z <= 0f || !mapContentBounds.Contains(ScreenToCanvas(screen))) continue;
                Vector3 edge = mapCamera.WorldToScreenPoint(label.WorldPosition + Vector3.right * label.HitRadius);
                float radius = Mathf.Max(8f, Vector2.Distance(screen, edge));
                Vector2 delta = pointer - (Vector2)screen;
                float distance = label.Diamond ? Mathf.Abs(delta.x) + Mathf.Abs(delta.y) : delta.magnitude;
                float distanceSquared = delta.sqrMagnitude;
                bool selectedAtSameDistance = Mathf.Approximately(distanceSquared, nearestDistance)
                    && SourceSelectionIndex(label) == selectedSourceIndex;
                if (distance <= radius && (distanceSquared < nearestDistance || selectedAtSameDistance))
                {
                    nearest = label;
                    nearestDistance = distanceSquared;
                }
            }
            return nearest;
        }

        private Mesh CreateMesh(string label, List<Vector3> vertices, List<int> triangles, Material material) =>
            CreateMeshObject(label, vertices, triangles, material).GetComponent<MeshFilter>().sharedMesh;

        private GameObject CreateMeshObject(string label, List<Vector3> vertices, List<int> triangles, Material material,
            List<Vector2> uv = null)
        {
            var mesh = new Mesh { name = label };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            if (uv != null) mesh.SetUVs(0, uv);
            if (vertices.Count > 0) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            ownedResources.Add(mesh);
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(generatedRoot.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static void AddQuad(List<Vector3> vertices, List<int> indices, Vector2 min, Vector2 max, float height)
        {
            int first = vertices.Count;
            vertices.Add(MapCoordinates.ToWorld(min, height: height));
            vertices.Add(MapCoordinates.ToWorld(new Vector2(min.x, max.y), height: height));
            vertices.Add(MapCoordinates.ToWorld(max, height: height));
            vertices.Add(MapCoordinates.ToWorld(new Vector2(max.x, min.y), height: height));
            indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        private static void AddLine(List<Vector3> vertices, List<int> indices, Vector2 start, Vector2 end, float width, float height)
        {
            int first = vertices.Count;
            Vector2 direction = (end - start).normalized;
            Vector2 perpendicular = new Vector2(-direction.y, direction.x) * width * 0.5f;
            vertices.Add(MapCoordinates.ToWorld(start - perpendicular, height: height));
            vertices.Add(MapCoordinates.ToWorld(start + perpendicular, height: height));
            vertices.Add(MapCoordinates.ToWorld(end + perpendicular, height: height));
            vertices.Add(MapCoordinates.ToWorld(end - perpendicular, height: height));
            indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        private void OnDisable()
        {
            ClearGenerated();
            DestroyLiveScenario();
            if (ownedEventSystem != null)
            {
                ownedEventSystem.SetActive(false);
                Destroy(ownedEventSystem);
                ownedEventSystem = null;
            }
        }

        private void DestroyLiveScenario()
        {
            if (liveScenario != null) Destroy(liveScenario);
            liveScenario = null;
        }

        private void ClearGenerated()
        {
            CloseObserver();
            observerView = null;
            openObserver = null;
            skyReadout = null;
            skyMaterial = null;
            skyField = null;
            skySamples = null;
            skyPixels = null;
            if (navigation != null) navigation.SetSourceView(null);
            Glow = null;
            glowTexture = null;
            logAt = -1f;
            if (generatedRoot != null)
            {
                generatedRoot.SetActive(false);
                Destroy(generatedRoot);
                generatedRoot = null;
            }
            foreach (var resource in ownedResources)
                if (resource != null) Destroy(resource);
            ownedResources.Clear();
            labels.Clear();
            rulerLabels.Clear();
            rulerTicks.Clear();
            gridMesh = axesMesh = borderMesh = null;
            lastGridSize = -1f;
            canvasRect = null;
            observerReadout = null;
            observerMarker = null;
            ClearControlsReferences();
        }
    }
}
