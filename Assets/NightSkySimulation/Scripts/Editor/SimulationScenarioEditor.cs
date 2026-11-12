#if UNITY_EDITOR
using NightSkySimulation.Model;
using NightSkySimulation.Presentation;
using NightSkySimulation.Validation;
using UnityEditor;
using UnityEngine;

namespace NightSkySimulation.Editor
{
    [CustomEditor(typeof(SimulationScenario))]
    public sealed class SimulationScenarioEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Pozycje: km (-75 do 75). Populacja: osoby. Powierzchnia: oświetlone tereny w km². Emisja: 0-1. Zapisz projekt po edycji.", MessageType.Info);
            var errors = ScenarioValidator.Validate((SimulationScenario)target);
            foreach (string error in errors)
                EditorGUILayout.HelpBox(error, MessageType.Error);
            if (errors.Count == 0)
                EditorGUILayout.HelpBox("Dane scenariusza są poprawne.", MessageType.Info);
        }
    }

    [CustomEditor(typeof(SimulationMapView))]
    public sealed class SimulationMapViewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var view = (SimulationMapView)target;
            if (view.Scenario != null && GUILayout.Button("Pokaż dane scenariusza"))
                Selection.activeObject = view.Scenario;
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
                if (GUILayout.Button("Odśwież mapę")) view.Rebuild();
            EditorGUILayout.HelpBox("Mapa powstaje po wejściu w Play Mode. W Scene View włącz Gizmos, aby zobaczyć podgląd źródeł.", MessageType.Info);
            if (view.Glow == null) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Źródła (tylko to uruchomienie)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Suwaki zmieniają źródła na mapie, scenariusz pozostaje bez zmian. Odśwież mapę wczytuje go ponownie.", MessageType.None);
            for (int i = 0; i < view.LiveCities.Count; i++)
                DrawLiveSource(view, view.LiveCities[i], true, i);
            for (int i = 0; i < view.LiveZones.Count; i++)
                DrawLiveSource(view, view.LiveZones[i], false, i);
        }

        private static void DrawLiveSource(SimulationMapView view, SourceData source, bool city, int index)
        {
            EditorGUILayout.LabelField((city ? "● " : "◆ ") + source.DisplayName, EditorStyles.miniBoldLabel);
            EditorGUI.BeginChangeCheck();
            Vector2 position = EditorGUILayout.Vector2Field("Position Km", source.PositionKm);
            float f = EditorGUILayout.Slider("Emisja f", source.Emission, 0f, 1f);
            int population = city
                ? EditorGUILayout.IntSlider("Populacja", ((CityData)source).Population, CityData.MinPopulation, CityData.MaxPopulation)
                : 0;
            if (EditorGUI.EndChangeCheck())
            {
                if (city) view.SetCity(index, position, f, population);
                else view.SetZone(index, position, f);
                source = city ? (SourceData)view.LiveCities[index] : view.LiveZones[index];
            }
            var s = view.SampleAt(source.PositionKm);
            var pl = System.Globalization.CultureInfo.GetCultureInfo("pl-PL");
            EditorGUILayout.LabelField(" ", "R = " + s.R.ToString("0.###", pl) + "   μ = " + s.Mu.ToString("0.00", pl)
                + "   strefy " + s.ZoneSharePercent.ToString("0.#", pl) + "%");
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawPreview(SimulationMapView view, GizmoType gizmoType)
        {
            if (Application.isPlaying || view.Scenario == null) return;
            Gizmos.color = new Color(0.4f, 0.6f, 0.7f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(150f, 0f, 150f));
            foreach (var source in view.Scenario.Cities) DrawSource(source, true);
            foreach (var source in view.Scenario.Zones) DrawSource(source, false);
        }

        private static void DrawSource(SourceData source, bool city)
        {
            if (source == null || float.IsNaN(source.PositionKm.x) || float.IsNaN(source.PositionKm.y)
                || float.IsInfinity(source.PositionKm.x) || float.IsInfinity(source.PositionKm.y)) return;
            Vector3 world = MapCoordinates.ToWorld(source.PositionKm);
            Gizmos.color = city ? Color.cyan : new Color(1f, 0.7f, 0.3f);
            if (city) Gizmos.DrawWireSphere(world, 1.8f);
            else Gizmos.DrawWireCube(world, new Vector3(2.5f, 0.1f, 2.5f));
            Handles.Label(world + Vector3.forward * 3f, source.DisplayName);
        }
    }
}
#endif
