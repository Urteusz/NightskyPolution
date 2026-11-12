using System.Collections.Generic;
using System.Globalization;
using NightSkySimulation.Model;
using NightSkySimulation.Validation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NightSkySimulation.Presentation
{
    [DisallowMultipleComponent]
    public sealed class SimulationMapView : MonoBehaviour
    {
        [SerializeField] private SimulationScenario scenario;
        [SerializeField] private Camera mapCamera;
        [SerializeField] private Material unlitMaterial;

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
        private static readonly Color CityColor = new Color32(59, 99, 139, 255);
        private static readonly Color ZoneColor = new Color32(151, 110, 65, 255);
        private static readonly Color TextColor = new Color32(39, 47, 57, 255);
        private static readonly Color MutedTextColor = new Color32(93, 103, 114, 255);
        private static readonly Color BorderColor = new Color32(206, 212, 219, 255);
        private static readonly Color WorkspaceColor = new Color32(245, 246, 248, 255);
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

            generatedRoot = new GameObject("Generated map");
            // Presentation uses absolute model coordinates, independent of the host transform.
            generatedRoot.transform.SetParent(transform, false);
            generatedRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            generatedRoot.transform.localScale = Vector3.one;

            mapCamera.orthographic = true;
            mapCamera.transform.SetPositionAndRotation(new Vector3(0f, 200f, 0f), Quaternion.Euler(90f, 0f, 0f));
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = WorkspaceColor;
            mapCamera.rect = new Rect(0f, 0f, 1f, 0.82f);
            mapCamera.nearClipPlane = 0.1f;
            mapCamera.farClipPlane = 400f;
            navigation.ResetView();

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildMap();
            Canvas.ForceUpdateCanvases();
            UpdateLayout();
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
            var background = MakeMaterial(Color.white);
            var grid = MakeMaterial(new Color32(228, 232, 237, 255));
            var axes = MakeMaterial(new Color32(164, 174, 185, 255));
            var border = MakeMaterial(BorderColor);
            var cityMaterial = MakeMaterial(CityColor);
            var zoneMaterial = MakeMaterial(ZoneColor);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddQuad(vertices, triangles, new Vector2(-75f, -75f), new Vector2(75f, 75f), 0f);
            CreateMesh("Map background", vertices, triangles, background);

            vertices.Clear(); triangles.Clear();
            gridMesh = CreateMesh("Adaptive grid", vertices, triangles, grid);
            axesMesh = CreateMesh("Axes", vertices, triangles, axes);
            borderMesh = CreateMesh("Map boundary", vertices, triangles, border);
            gridMesh.MarkDynamic();
            axesMesh.MarkDynamic();
            borderMesh.MarkDynamic();

            foreach (var city in scenario.Cities)
                BuildMarker(city, true, cityMaterial);
            foreach (var zone in scenario.Zones)
                BuildMarker(zone, false, zoneMaterial);
        }

        private void BuildMarker(SourceData source, bool isCity, Material material)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int segments = isCity ? 32 : 4;
            float radius = isCity ? 1.8f : 1.6f;
            vertices.Add(MapCoordinates.ToWorld(source.PositionKm, height: 0.15f));
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                var p = source.PositionKm + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vertices.Add(MapCoordinates.ToWorld(p, height: 0.15f));
                triangles.Add(0); triangles.Add((i + 1) % segments + 1); triangles.Add(i + 1);
            }
            CreateMesh(source.DisplayName + " [" + source.Id + "]", vertices, triangles, material);
            string size = isCity
                ? ((CityData)source).Population.ToString("N0", Polish) + " osób"
                : ((IndustrialZoneData)source).IlluminatedAreaKm2.ToString("0.##", Polish) + " km²";
            AddMapLabel(source.DisplayName + "\n" + size + "  |  Emisja: " + source.Emission.ToString("0.##", Polish)
                + "\nx: " + source.PositionKm.x.ToString("0.##", Polish) + " km, y: " + source.PositionKm.y.ToString("0.##", Polish) + " km",
                source.PositionKm, TextColor, new Vector2(0f, 52f), 13, new Vector2(260f, 80f), true, radius, !isCity);
        }

        private void BuildCanvas()
        {
            var go = new GameObject("Map information", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(generatedRoot.transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 800f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = go.GetComponent<RectTransform>();

            rulers = new GameObject("Coordinate rulers", typeof(RectTransform)).GetComponent<RectTransform>();
            rulers.SetParent(canvasRect, false);
            StretchText(rulers, Vector2.zero, Vector2.one);
            bottomRuler = CreatePanel("X ruler", rulers, Color.white);
            leftRuler = CreatePanel("Y ruler", rulers, Color.white);
            xAxisTitle = CreateText("X unit", rulers, "x [km]", TextColor, 11);
            yAxisTitle = CreateText("Y unit", rulers, "y [km]", TextColor, 11);

            var headerRect = CreatePanel("Header", go.transform, Color.white);
            headerRect.anchorMin = new Vector2(0f, 0.82f);
            headerRect.anchorMax = Vector2.one;
            headerRect.offsetMin = headerRect.offsetMax = Vector2.zero;
            var title = CreateText("Title", headerRect, "Sztuczna poświata nieba", TextColor, 24);
            title.alignment = TextAnchor.MiddleLeft;
            StretchText(title.rectTransform, new Vector2(0.03f, 0.63f), new Vector2(0.97f, 0.94f));
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 16; title.resizeTextMaxSize = 24;
            var legend = CreateText("Legend", headerRect,
                "<color=#" + ColorUtility.ToHtmlStringRGB(CityColor) + ">●</color> Miasto     <color=#"
                + ColorUtility.ToHtmlStringRGB(ZoneColor) + ">◆</color> Strefa przemysłowo-logistyczna",
                TextColor, 14);
            legend.alignment = TextAnchor.MiddleLeft;
            StretchText(legend.rectTransform, new Vector2(0.03f, 0.43f), new Vector2(0.97f, 0.62f));
            legend.resizeTextForBestFit = true; legend.resizeTextMinSize = 11; legend.resizeTextMaxSize = 14;
            var help = CreateText("Navigation help", headerRect,
                "Scroll = zoom\nLPM lub środkowy = przesuwanie\nR = reset", MutedTextColor, 12);
            help.alignment = TextAnchor.MiddleLeft;
            StretchText(help.rectTransform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.43f));
            help.resizeTextForBestFit = true; help.resizeTextMinSize = 10; help.resizeTextMaxSize = 12;

            var divider = CreatePanel("Header divider", headerRect, BorderColor);
            divider.anchorMin = Vector2.zero;
            divider.anchorMax = new Vector2(1f, 0f);
            divider.pivot = new Vector2(0.5f, 0f);
            divider.sizeDelta = new Vector2(0f, 1f);
            divider.anchoredPosition = Vector2.zero;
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

        private void AddMapLabel(string text, Vector2 position, Color color, Vector2 offset, int fontSize, Vector2 size,
            bool hoverOnly = false, float hitRadius = 0f, bool diamond = false)
        {
            RectTransform leader = null;
            if (hoverOnly)
            {
                var go = new GameObject("Label connector", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(canvasRect, false);
                var image = go.GetComponent<Image>();
                image.color = BorderColor;
                image.raycastTarget = false;
                leader = go.GetComponent<RectTransform>();
                leader.anchorMin = leader.anchorMax = new Vector2(0.5f, 0.5f);
            }
            RectTransform labelRect;
            if (hoverOnly)
            {
                labelRect = CreatePanel("Source details", canvasRect, Color.white);
                var outline = labelRect.gameObject.AddComponent<Outline>();
                outline.effectColor = BorderColor;
                outline.effectDistance = new Vector2(1f, -1f);
                var content = CreateText("Source description", labelRect, text, color, fontSize);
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
            labels.Add(new MapLabel { Rect = labelRect,
                WorldPosition = MapCoordinates.ToWorld(position, height: hoverOnly ? 0.15f : 0f),
                Offset = offset, HoverOnly = hoverOnly, HitRadius = hitRadius, Diamond = diamond, Leader = leader });
        }

        private void LateUpdate()
        {
            if (generatedRoot != null)
                UpdateLayout();
        }

        private void UpdateLayout()
        {
            UpdateGridAndRulers();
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
            int usedLabels = 0;
            foreach (double tick in MapScale.Ticks(minX, maxX, step))
            {
                float value = (float)tick;
                if (value != 0f && minY <= maxY)
                    AddLine(gridVertices, gridTriangles, new Vector2(value, minY), new Vector2(value, maxY), worldPerPixel, 0.02f);
                Vector2 point = ScreenToCanvas(mapCamera.WorldToScreenPoint(MapCoordinates.ToWorld(new Vector2(value, 0f))));
                // Suppress ticks near the corner and unit caption instead of moving them off their grid line.
                if (point.x > min.x + RulerWidth + 25f && point.x < max.x - 75f)
                    PlaceRulerLabel(ref usedLabels, tick, new Vector2(point.x, min.y + RulerHeight * 0.5f));
            }
            foreach (double tick in MapScale.Ticks(minY, maxY, step))
            {
                float value = (float)tick;
                if (value != 0f && minX <= maxX)
                    AddLine(gridVertices, gridTriangles, new Vector2(minX, value), new Vector2(maxX, value), worldPerPixel, 0.02f);
                Vector2 point = ScreenToCanvas(mapCamera.WorldToScreenPoint(MapCoordinates.ToWorld(new Vector2(0f, value))));
                if (point.y > min.y + RulerHeight + 12f && point.y < max.y - 36f)
                    PlaceRulerLabel(ref usedLabels, tick, new Vector2(min.x + RulerWidth * 0.5f, point.y));
            }
            UpdateGridMesh(gridMesh);
            for (int i = usedLabels; i < rulerLabels.Count; i++) rulerLabels[i].gameObject.SetActive(false);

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

        private void PlaceRulerLabel(ref int index, double value, Vector2 position)
        {
            if (index == rulerLabels.Count)
            {
                var label = CreateText("Coordinate tick", rulers, "", MutedTextColor, 11);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                rulerLabels.Add(label);
            }
            var text = rulerLabels[index++];
            text.gameObject.SetActive(true);
            text.text = value.ToString("0.###", Polish);
            PlaceRect(text.rectTransform, position, new Vector2(46f, 22f));
        }

        private MapLabel FindHoveredSource()
        {
            var mouse = Mouse.current;
            if (mouse == null || !Application.isFocused || navigation.IsDragging) return null;
            Vector2 pointer = mouse.position.ReadValue();
            if (!mapContentBounds.Contains(ScreenToCanvas(pointer))) return null;
            MapLabel nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var label in labels)
            {
                if (!label.HoverOnly) continue;
                Vector3 screen = mapCamera.WorldToScreenPoint(label.WorldPosition);
                if (screen.z <= 0f || !mapContentBounds.Contains(ScreenToCanvas(screen))) continue;
                Vector3 edge = mapCamera.WorldToScreenPoint(label.WorldPosition + Vector3.right * label.HitRadius);
                float radius = Mathf.Max(8f, Vector2.Distance(screen, edge));
                Vector2 delta = pointer - (Vector2)screen;
                float distance = label.Diamond ? Mathf.Abs(delta.x) + Mathf.Abs(delta.y) : delta.magnitude;
                if (distance <= radius && delta.sqrMagnitude < nearestDistance)
                {
                    nearest = label;
                    nearestDistance = delta.sqrMagnitude;
                }
            }
            return nearest;
        }

        private Mesh CreateMesh(string label, List<Vector3> vertices, List<int> triangles, Material material)
        {
            var mesh = new Mesh { name = label };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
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
            return mesh;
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

        private void OnDisable() => ClearGenerated();

        private void ClearGenerated()
        {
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
            gridMesh = axesMesh = borderMesh = null;
            lastGridSize = -1f;
            canvasRect = null;
        }
    }
}
