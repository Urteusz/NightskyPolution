using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightSkySimulation.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class MapNavigation : MonoBehaviour
    {
        private static readonly Plane MapPlane = new Plane(Vector3.up, Vector3.zero);
        private Camera mapCamera;
        private float zoom = 1f;
        private Vector2 previousPointer;
        private Rect lastViewport;
        private int dragButton = -1;
        private SimulationMapView sourceView;
        private bool draggingSource;
        public bool IsDragging => dragButton >= 0;

        private void OnEnable() => ResetView();

        internal void SetSourceView(SimulationMapView view)
        {
            if (sourceView == view) return;
            EndDrag();
            sourceView = view;
        }

        public void ResetView()
        {
            mapCamera = GetComponent<Camera>();
            zoom = 1f;
            EndDrag();
            mapCamera.transform.position = new Vector3(0f, mapCamera.transform.position.y, 0f);
            ApplyZoomAndBounds();
        }

        private void Update()
        {
            if (!mapCamera.enabled) return;
            if (mapCamera.pixelRect != lastViewport)
            {
                EndDrag();
                ApplyZoomAndBounds();
            }

            var mouse = Mouse.current;
            if (!Application.isFocused || mouse == null)
            {
                EndDrag();
                return;
            }

            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool editingText = selected != null && selected.TryGetComponent<InputField>(out var input) && input.isFocused;
            if (!editingText && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                ResetView();

            Vector2 pointer = mouse.position.ReadValue();
            bool inside = mapCamera.pixelRect.Contains(pointer);
            if (!IsDragging && inside)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    dragButton = 0;
                    draggingSource = sourceView != null && TryMapPoint(pointer, out Vector3 world)
                        && sourceView.TryStartSourceDrag(pointer, world);
                }
                else if (mouse.middleButton.wasPressedThisFrame) dragButton = 1;
                if (IsDragging) previousPointer = pointer;
            }

            if (IsDragging)
            {
                bool held = dragButton == 0 ? mouse.leftButton.isPressed : mouse.middleButton.isPressed;
                if (draggingSource)
                {
                    if (inside && sourceView != null && TryMapPoint(pointer, out Vector3 world))
                        sourceView.MoveDraggedSource(pointer, world);
                    if (!held) EndDrag(selectSource: inside);
                    return;
                }
                if (!held) EndDrag();
                else if (inside && TryMapPoint(previousPointer, out Vector3 previous)
                    && TryMapPoint(pointer, out Vector3 current))
                {
                    mapCamera.transform.position += previous - current;
                    ClampPosition();
                }
                previousPointer = pointer;
            }

            if (!inside || IsDragging) return;
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Approximately(scroll, 0f) || !TryMapPoint(pointer, out Vector3 before)) return;

           
            zoom = Mathf.Clamp(zoom * Mathf.Exp(-Mathf.Clamp(scroll, -1200f, 1200f) * 0.1f), 5f / FittedSize(), 1f);
            ApplyZoomAndBounds();
            if (TryMapPoint(pointer, out Vector3 after))
                mapCamera.transform.position += before - after;
            ClampPosition();
        }

        internal bool TryMapPoint(Vector2 screen, out Vector3 point)
        {
            Ray ray = mapCamera.ScreenPointToRay(screen);
            if (MapPlane.Raycast(ray, out float distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }
            point = default;
            return false;
        }

        private float FittedSize()
        {
            Rect viewport = mapCamera.pixelRect;
            float aspect = Mathf.Max(0.01f, viewport.width / Mathf.Max(1f, viewport.height));
            return Mathf.Max(90f, 95f / aspect);
        }

        private void ApplyZoomAndBounds()
        {
            lastViewport = mapCamera.pixelRect;
            float fittedSize = FittedSize();
            zoom = Mathf.Clamp(zoom, 5f / fittedSize, 1f);
            mapCamera.orthographicSize = fittedSize * zoom;
            ClampPosition();
        }

        private void ClampPosition()
        {
            float halfHeight = mapCamera.orthographicSize;
            Rect viewport = mapCamera.pixelRect;
            float halfWidth = halfHeight * viewport.width / Mathf.Max(1f, viewport.height);
            // Retain the same margins as the full-map view and prevent losing the map by panning.
            float limitX = Mathf.Max(0f, 95f - halfWidth);
            float limitZ = Mathf.Max(0f, 90f - halfHeight);
            Vector3 position = mapCamera.transform.position;
            position.x = Mathf.Clamp(position.x, -limitX, limitX);
            position.z = Mathf.Clamp(position.z, -limitZ, limitZ);
            mapCamera.transform.position = position;
        }

        private void EndDrag(bool selectSource = false)
        {
            if (draggingSource && sourceView != null)
                sourceView.EndSourceDrag(selectSource);
            draggingSource = false;
            dragButton = -1;
        }

        private void OnDisable() => EndDrag();
    }
}
