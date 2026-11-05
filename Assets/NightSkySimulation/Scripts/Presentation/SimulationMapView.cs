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
        private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
        private static readonly Color CityColor = new Color(0.36f, 0.82f, 1f);
        private static readonly Color ZoneColor = new Color(1f, 0.69f, 0.3f);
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
            mapCamera.backgroundColor = new Color(0.025f, 0.04f, 0.065f);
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
            var background = MakeMaterial(new Color(0.055f, 0.085f, 0.12f));
            var grid = MakeMaterial(new Color(0.12f, 0.18f, 0.23f));
            var axes = MakeMaterial(new Color(0.26f, 0.4f, 0.49f));
            var border = MakeMaterial(new Color(0.43f, 0.57f, 0.65f));
            var cityMaterial = MakeMaterial(CityColor);
            var zoneMaterial = MakeMaterial(ZoneColor);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddQuad(vertices, triangles, new Vector2(-75f, -75f), new Vector2(75f, 75f), 0f);
            CreateMesh("Map background", vertices, triangles, background);

            vertices.Clear(); triangles.Clear();
            for (int value = -70; value <= 70; value += 10)
            {
                if (value == 0) continue;
                AddLine(vertices, triangles, new Vector2(value, -75f), new Vector2(value, 75f), 0.12f, 0.02f);
                AddLine(vertices, triangles, new Vector2(-75f, value), new Vector2(75f, value), 0.12f, 0.02f);
            }
            CreateMesh("Grid (10 km)", vertices, triangles, grid);

            vertices.Clear(); triangles.Clear();
            AddLine(vertices, triangles, new Vector2(-75f, 0f), new Vector2(75f, 0f), 0.25f, 0.04f);
            AddLine(vertices, triangles, new Vector2(0f, -75f), new Vector2(0f, 75f), 0.25f, 0.04f);
            CreateMesh("Axes", vertices, triangles, axes);

            vertices.Clear(); triangles.Clear();
            var corners = new[] { new Vector2(-75f, -75f), new Vector2(75f, -75f), new Vector2(75f, 75f), new Vector2(-75f, 75f) };
            for (int i = 0; i < corners.Length; i++)
                AddLine(vertices, triangles, corners[i], corners[(i + 1) % 4], 0.35f, 0.06f);
            CreateMesh("Map boundary", vertices, triangles, border);

            foreach (var city in scenario.Cities)
                BuildMarker(city, true, cityMaterial);
            foreach (var zone in scenario.Zones)
                BuildMarker(zone, false, zoneMaterial);

            foreach (int tick in new[] { -75, -50, -25, 0, 25, 50, 75 })
            {
                AddMapLabel(tick.ToString(Polish), new Vector2(tick, -79f), Color.gray, Vector2.zero, 11, new Vector2(40f, 20f));
                AddMapLabel(tick.ToString(Polish), new Vector2(-80f, tick), Color.gray, Vector2.zero, 11, new Vector2(40f, 20f));
            }
            AddMapLabel("x [km]", new Vector2(86f, -79f), Color.white, Vector2.zero, 12, new Vector2(55f, 20f));
            AddMapLabel("y [km]", new Vector2(-80f, 83f), Color.white, Vector2.zero, 12, new Vector2(55f, 20f));
            AddMapLabel("(0, 0)", Vector2.zero, new Color(0.65f, 0.72f, 0.78f), new Vector2(0f, -18f), 11, new Vector2(60f, 20f));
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
            AddMapLabel(source.DisplayName + "\n" + size + " | f=" + source.Emission.ToString("0.##", Polish),
                source.PositionKm, isCity ? CityColor : ZoneColor, new Vector2(0f, 30f), 13, new Vector2(190f, 42f), true, radius, !isCity);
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

            var header = new GameObject("Header", typeof(RectTransform), typeof(Image));
            header.transform.SetParent(go.transform, false);
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 0.82f);
            headerRect.anchorMax = Vector2.one;
            headerRect.offsetMin = headerRect.offsetMax = Vector2.zero;
            header.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.09f);
            header.GetComponent<Image>().raycastTarget = false;
            var title = CreateText("Title", header.transform, "SZTUCZNA POŚWIATA NIEBA", Color.white, 23);
            StretchText(title.rectTransform, new Vector2(0.03f, 0.52f), new Vector2(0.97f, 0.94f));
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 12; title.resizeTextMaxSize = 23;
            var legend = CreateText("Legend", header.transform,
                "<color=#5CD1FF>● Miasto</color>     <color=#FFB04D>◆ Strefa przemysłowo-logistyczna</color>\n"
                + "Kółko: zoom | LPM / środkowy: przesuwanie | Home: cała mapa | Najedź na źródło, aby zobaczyć opis\n"
                + "Mapa 150 × 150 km | siatka co 10 km", new Color(0.72f, 0.79f, 0.85f), 14);
            StretchText(legend.rectTransform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.53f));
            legend.resizeTextForBestFit = true; legend.resizeTextMinSize = 9; legend.resizeTextMaxSize = 14;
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
                image.color = new Color(color.r, color.g, color.b, 0.5f);
                image.raycastTarget = false;
                leader = go.GetComponent<RectTransform>();
                leader.anchorMin = leader.anchorMax = new Vector2(0.5f, 0.5f);
            }
            var label = CreateText(text, canvasRect, text, color, fontSize);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.sizeDelta = size;
            labels.Add(new MapLabel { Rect = label.rectTransform,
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
            MapLabel hovered = FindHoveredSource();
            foreach (var label in labels)
            {
                Vector3 screen = mapCamera.WorldToScreenPoint(label.WorldPosition);
                bool visible = screen.z > 0f && mapCamera.pixelRect.Contains(screen)
                    && (!label.HoverOnly || label == hovered);
                label.Rect.gameObject.SetActive(visible);
                if (label.Leader != null) label.Leader.gameObject.SetActive(false);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 point);
                Vector2 desired = point + label.Offset;
                Vector2 half = label.Rect.sizeDelta * 0.5f;
                Rect bounds = canvasRect.rect;
                desired.x = Mathf.Clamp(desired.x, bounds.xMin + half.x, bounds.xMax - half.x);
                desired.y = Mathf.Clamp(desired.y, bounds.yMin + half.y, bounds.yMin + bounds.height * 0.82f - half.y);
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

        private MapLabel FindHoveredSource()
        {
            var mouse = Mouse.current;
            if (mouse == null || !Application.isFocused || navigation.IsDragging) return null;
            Vector2 pointer = mouse.position.ReadValue();
            if (!mapCamera.pixelRect.Contains(pointer)) return null;
            MapLabel nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var label in labels)
            {
                if (!label.HoverOnly) continue;
                Vector3 screen = mapCamera.WorldToScreenPoint(label.WorldPosition);
                if (screen.z <= 0f || !mapCamera.pixelRect.Contains(screen)) continue;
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

        private void CreateMesh(string label, List<Vector3> vertices, List<int> triangles, Material material)
        {
            var mesh = new Mesh { name = label };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            ownedResources.Add(mesh);
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(generatedRoot.transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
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
            canvasRect = null;
        }
    }
}
