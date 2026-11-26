using NightSkySimulation.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NightSkySimulation.Presentation
{
    public sealed partial class SimulationMapView
    {
        private Button openObserver;
        private GameObject observerView;
        private Camera observerCamera;
        private Material skyMaterial;
        private Texture2D skyField;
        private DirectionalSky.Sample[] skySamples;
        private Color[] skyPixels;
        private Text skyReadout;
        private float skyYaw, skyPitch;
        private float skyPreset = -1f;
        private float uploadedSkyPreset, skyMeanR, skyFieldScale;
        private bool skyDragging, skyPresetChanging, skyFieldDirty;
        private static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        private void BuildObserverButton(RectTransform header)
        {
            var row = new GameObject("Observer entry", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(header, false);
            StretchText(row, new Vector2(0.77f, 0.19f), new Vector2(0.97f, 0.19f));
            row.anchoredPosition += new Vector2(0f, 18f);
            openObserver = ControlButton("Niebo z tego miejsca", row, 0f, 1f, 0f, OpenObserver);
        }

        private void OpenObserver()
        {
            if (!observerPointKm.HasValue || observerCamera != null) return;
            if (observerView == null && !BuildObserverView()) return;

            navigation.SetSourceView(null);
            mapCamera.enabled = false;
            canvasRect.gameObject.SetActive(false);
            observerView.SetActive(true);
            observerCamera = observerView.GetComponentInChildren<Camera>();
            skyPreset = ActivePresetEmission() ?? -1f;
            skyFieldDirty = true;
            skyYaw = 0f;
            skyPitch = 10f;
            UpdateObserverView();
        }

        private void CloseObserver()
        {
            if (observerCamera == null) return;
            observerView.SetActive(false);
            observerCamera = null;
            skyDragging = false;
            mapCamera.enabled = true;
            canvasRect.gameObject.SetActive(true);
            navigation.SetSourceView(this);
        }

        private bool BuildObserverView()
        {
            var shader = Resources.Load<Shader>("ObserverSky");
            if (shader == null || !shader.isSupported || !SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf))
            {
                observerReadout.text = "Widok nieba wymaga obsługi shadera URP i tekstur HDR.";
                return false;
            }

            observerView = new GameObject("Ground observer");
            observerView.SetActive(false);
            observerView.transform.SetParent(generatedRoot.transform, false);
            // Osobna przestrzeń renderowania. Kierunki nadal wynikają z osi X/Z mapy.
            observerView.transform.position = Vector3.down * 1000f;
            var camera = new GameObject("Observer camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(observerView.transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = 66f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 30f;

            skyMaterial = new Material(shader);
            skySamples = new DirectionalSky.Sample[DirectionalSky.Width * DirectionalSky.Height];
            skyPixels = new Color[skySamples.Length];
            skyField = new Texture2D(DirectionalSky.Width, DirectionalSky.Height, TextureFormat.RGBAHalf, false, true)
            {
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var stars = BuildStarField();
            skyMaterial.SetTexture("_SkyField", skyField);
            skyMaterial.SetVector("_SkyField_TexelSize", new Vector4(1f / DirectionalSky.Width,
                1f / DirectionalSky.Height, DirectionalSky.Width, DirectionalSky.Height));
            skyMaterial.SetTexture("_Stars", stars);
            ownedResources.Add(skyMaterial);
            ownedResources.Add(skyField);
            ownedResources.Add(stars);

            var dome = new GameObject("Sky", typeof(MeshFilter), typeof(MeshRenderer));
            dome.transform.SetParent(observerView.transform, false);
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-10, -10, -10), new Vector3(10, -10, -10),
                    new Vector3(10, 10, -10), new Vector3(-10, 10, -10), new Vector3(-10, -10, 10),
                    new Vector3(10, -10, 10), new Vector3(10, 10, 10), new Vector3(-10, 10, 10) },
                triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 4, 5, 0, 5, 1,
                    3, 2, 6, 3, 6, 7, 0, 3, 7, 0, 7, 4, 1, 5, 6, 1, 6, 2 }
            };
            ownedResources.Add(mesh);
            dome.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = dome.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = skyMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            BuildObserverHud();
            return true;
        }

        private void BuildObserverHud()
        {
            var hud = new GameObject("Observer HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hud.transform.SetParent(observerView.transform, false);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 11;
            canvas.vertexColorAlwaysGammaSpace = true;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.matchWidthOrHeight = 0.5f;
            var toolbar = CreatePanel("Observer toolbar", hud.transform, new Color32(17, 21, 30, 235));
            StretchText(toolbar, new Vector2(0.025f, 0f), new Vector2(0.975f, 0f));
            toolbar.offsetMin = new Vector2(0f, 16f);
            toolbar.offsetMax = new Vector2(0f, 119f);
            toolbar.GetComponent<Image>().raycastTarget = true;
            skyReadout = ControlText("", toolbar, 5f, 42f, 15, 0.025f, 0.975f);
            ControlButton("A · 0%", toolbar, 0.025f, 0.15f, 51f, () => ApplySkyPreset(0f));
            ControlButton("B · 100%", toolbar, 0.16f, 0.285f, 51f, () => ApplySkyPreset(1f));
            ControlButton("C · 50%", toolbar, 0.295f, 0.42f, 51f, () => ApplySkyPreset(0.5f));
            ControlButton("Powrót · Esc", toolbar, 0.74f, 0.975f, 51f, CloseObserver);
            ControlText("Przeciągnij LPM, by się rozejrzeć", toolbar, 49f, 40f, 12, 0.44f, 0.72f);
        }

        private void ApplySkyPreset(float emission)
        {
            skyPresetChanging = true;
            ApplyPreset(emission);
            skyPresetChanging = false;
            skyPreset = ActivePresetEmission() ?? -1f;
        }

        private void UpdateObserverView()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseObserver();
                return;
            }
            var mouse = Mouse.current;
            if (!Application.isFocused || mouse == null || !mouse.leftButton.isPressed) skyDragging = false;
            else if (mouse.leftButton.wasPressedThisFrame)
                skyDragging = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(mouse.deviceId);
            else if (skyDragging)
            {
                Vector2 delta = mouse.delta.ReadValue() * 0.17f;
                skyYaw = Mathf.Repeat(skyYaw + delta.x, 360f);
                skyPitch = Mathf.Clamp(skyPitch + delta.y, -30f, 90f);
            }

            if (skyFieldDirty || uploadedSkyPreset != skyPreset)
            {
                if (skyFieldDirty)
                    DirectionalSky.Fill(liveScenario, observerPointKm.Value, Glow.Parameters, skySamples);
                UploadSkyField();
                skyFieldDirty = false;
            }

            observerCamera.transform.rotation = Quaternion.Euler(-skyPitch, skyYaw, 0f);
            var point = observerPointKm.Value;
            string heading = Compass[Mathf.RoundToInt(skyYaw / 45f) % Compass.Length];
            string scenario = skyPreset == 0f ? "A" : skyPreset == 1f ? "B" : skyPreset == 0.5f ? "C" : "własny";
            skyReadout.text = $"({point.x.ToString("0.0", Polish)}, {point.y.ToString("0.0", Polish)}) km  |  {heading} {skyYaw:0}°"
                + $"  |  Nad horyzontem {skyPitch:0}°  |  Scenariusz {scenario}"
                + $"\nŚrednia R półsfery {skyMeanR.ToString("0.###", Polish)}";
            if (skyPitch < 0f) return;
            float artificial = SampleSkyLuminance();
            skyReadout.text += $"  |  R w kierunku {artificial.ToString("0.#####", Polish)}"
                + $"  |  μ {GlowModel.Magnitude(artificial, Glow.Parameters).ToString("0.00", Polish)} mag/arcsec²";
        }

        private void UploadSkyField()
        {
            float peak = 0f;
            for (int i = 0; i < skySamples.Length; i++)
            {
                Vector3 xyz = skySamples[i].Xyz(skyPreset);
                skyPixels[i] = new Color(xyz.x, xyz.y, xyz.z, 0f);
                peak = Mathf.Max(peak, Mathf.Max(xyz.x, Mathf.Max(xyz.y, xyz.z)));
            }
            // Wspólny mnożnik zachowuje liniową interpolację XYZ w teksturze RGBAHalf.
            skyFieldScale = Mathf.Max(1f, peak / 32768f);
            if (skyFieldScale > 1f)
            {
                float inverseScale = 1f / skyFieldScale;
                for (int i = 0; i < skyPixels.Length; i++)
                    skyPixels[i] *= inverseScale;
            }
            skyMaterial.SetFloat("_SkyFieldScale", skyFieldScale);
            skyField.SetPixels(skyPixels);
            skyField.Apply(false);
            skyMeanR = DirectionalSky.MeanLuminance(skySamples, skyPreset);
            uploadedSkyPreset = skyPreset;
        }

        private float SampleSkyLuminance()
        {
            float x = skyYaw / 360f * DirectionalSky.Width;
            float y = skyPitch / 90f * (DirectionalSky.Height - 1);
            int xIndex = Mathf.FloorToInt(x);
            int left = xIndex % DirectionalSky.Width;
            int bottom = Mathf.FloorToInt(y);
            int right = (left + 1) % DirectionalSky.Width;
            int top = Mathf.Min(bottom + 1, DirectionalSky.Height - 1);
            int bottomRow = bottom * DirectionalSky.Width;
            int topRow = top * DirectionalSky.Width;
            float low = Mathf.Lerp(skyPixels[bottomRow + left].g, skyPixels[bottomRow + right].g, x - xIndex);
            float high = Mathf.Lerp(skyPixels[topRow + left].g, skyPixels[topRow + right].g, x - xIndex);
            return Mathf.Lerp(low, high, y - bottom) * skyFieldScale;
        }

        private static Texture2D BuildStarField()
        {
            const int width = 2048;
            const int height = 512;
            var random = new System.Random(8247);
            var pixels = new Color32[width * height];
            for (int i = 0; i < 6200; i++)
            {
                int x = random.Next(width);
                int y = (int)(System.Math.Asin(random.NextDouble()) * (2.0 / System.Math.PI) * height);
                byte brightness = (byte)(12 + 243 * System.Math.Pow(random.NextDouble(), 8));
                int index = y * width + x;
                if (brightness > pixels[index].r)
                    pixels[index] = new Color32(brightness, brightness, brightness, 255);
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, true)
            {
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
