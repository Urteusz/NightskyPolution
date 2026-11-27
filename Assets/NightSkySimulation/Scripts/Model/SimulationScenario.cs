using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightSkySimulation.Model
{
    [Serializable]
    public abstract class SourceData
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [Tooltip("Koordynaty w kilometrach")]
        [SerializeField] private Vector2 positionKm;
        [Range(0f, 1f)] [SerializeField] private float emission = 1f; // f: 0 to wyłączone, 1 to pełna emisja.

        public string Id => id;
        public string DisplayName => displayName;
        public Vector2 PositionKm => positionKm;
        public float Emission => emission;

        protected SourceData() { }

        protected SourceData(string id, string displayName, Vector2 positionKm, float emission)
        {
            this.id = id;
            this.displayName = displayName;
            this.positionKm = positionKm;
            this.emission = emission;
        }
    }

    [Serializable]
    public sealed class CityData : SourceData
    {
        public const int MinPopulation = 5000;
        public const int MaxPopulation = 200000;
        public const int DefaultPopulation = 100000;
        [Tooltip("Populacja jako parametr")]
        [Range(MinPopulation, MaxPopulation)] [SerializeField] private int population = DefaultPopulation;
        public int Population => population;

        public CityData() { }

        public CityData(string id, string displayName, Vector2 positionKm, float emission, int population)
            : base(id, displayName, positionKm, emission)
        {
            this.population = population;
        }
    }

    [Serializable]
    public sealed class IndustrialZoneData : SourceData
    {
        public const float MinAreaKm2 = 0.05f;
        public const float MaxAreaKm2 = 5f;
        public const float DefaultAreaKm2 = 1f;
        [Tooltip("Strefa w kilometrach kwadratowych")]
        [Range(MinAreaKm2, MaxAreaKm2)] [SerializeField] private float illuminatedAreaKm2 = DefaultAreaKm2;
        [InspectorName("Typ oświetlenia")]
        [Tooltip("Typ określa bazowy współczynnik gamma emisji strefy.")]
        [SerializeField] private ZoneLightingType lightingType = ZoneLightingType.IndustrialAverage;
        [InspectorName("Rodzaj lamp")]
        [Tooltip("Widmo światła strefy. Zmienia barwę łuny w widoku nieba, nie zmienia R na mapie.")]
        [SerializeField] private LampSpectrum lampSpectrum = LampSpectrum.HighPressureSodium;
        public float IlluminatedAreaKm2 => illuminatedAreaKm2;
        public ZoneLightingType LightingType => lightingType;
        public LampSpectrum LampSpectrum => lampSpectrum;

        public IndustrialZoneData() { }

        public IndustrialZoneData(string id, string displayName, Vector2 positionKm, float emission,
            float illuminatedAreaKm2, ZoneLightingType lightingType = ZoneLightingType.IndustrialAverage,
            LampSpectrum lampSpectrum = LampSpectrum.HighPressureSodium)
            : base(id, displayName, positionKm, emission)
        {
            this.illuminatedAreaKm2 = illuminatedAreaKm2;
            this.lightingType = lightingType;
            this.lampSpectrum = lampSpectrum;
        }
    }

    [CreateAssetMenu(menuName = "Night Sky/Simulation Scenario", fileName = "Scenario")]
    public sealed class SimulationScenario : ScriptableObject
    {
        // Mapa 150 x 150 km.
        public const float MinCoordinateKm = -75f;
        public const float MaxCoordinateKm = 75f;
        public const float MapSizeKm = MaxCoordinateKm - MinCoordinateKm;
        [SerializeField] private List<CityData> cities = new List<CityData>();
        [SerializeField] private List<IndustrialZoneData> zones = new List<IndustrialZoneData>();

        public IReadOnlyList<CityData> Cities => cities;
        public IReadOnlyList<IndustrialZoneData> Zones => zones;

        public bool TryUpdateCity(int index, Vector2 positionKm, float emission, int population)
        {
            if (index < 0 || index >= cities.Count || cities[index] == null
                || !ValidPosition(positionKm) || !InRange(emission, 0f, 1f)
                || population < CityData.MinPopulation || population > CityData.MaxPopulation) return false;
            var city = cities[index];
            cities[index] = new CityData(city.Id, city.DisplayName, positionKm, emission, population);
            return true;
        }

        /// <summary>Bez lampSpectrum strefa zachowuje swój rodzaj lamp.</summary>
        public bool TryUpdateZone(int index, Vector2 positionKm, float emission,
            float areaKm2, ZoneLightingType lightingType, LampSpectrum? lampSpectrum = null)
        {
            if (index < 0 || index >= zones.Count || zones[index] == null
                || !ValidPosition(positionKm) || !InRange(emission, 0f, 1f)
                || !InRange(areaKm2, IndustrialZoneData.MinAreaKm2, IndustrialZoneData.MaxAreaKm2)
                || !Enum.IsDefined(typeof(ZoneLightingType), lightingType)
                || lampSpectrum.HasValue && !Enum.IsDefined(typeof(LampSpectrum), lampSpectrum.Value)) return false;
            var zone = zones[index];
            zones[index] = new IndustrialZoneData(zone.Id, zone.DisplayName, positionKm, emission, areaKm2, lightingType,
                lampSpectrum ?? zone.LampSpectrum);
            return true;
        }

        public bool TryAddCity(Vector2 positionKm)
        {
            if (!ValidPosition(positionKm)) return false;
            cities.Add(new CityData($"city-{Guid.NewGuid():N}", NextName(cities, "Miasto"),
                positionKm, 1f, CityData.DefaultPopulation));
            return true;
        }

        public bool TryRemoveCity(int index)
        {
            if (index < 0 || index >= cities.Count) return false;
            cities.RemoveAt(index);
            return true;
        }

        public bool TryAddZone(Vector2 positionKm, float emission)
        {
            if (!ValidPosition(positionKm) || !InRange(emission, 0f, 1f)) return false;

            zones.Add(new IndustrialZoneData($"zone-{Guid.NewGuid():N}", NextName(zones, "Strefa"),
                positionKm, emission, IndustrialZoneData.DefaultAreaKm2));
            return true;
        }

        private static string NextName<T>(List<T> sources, string prefix) where T : SourceData
        {
            int number = sources.Count + 1;
            string name;
            do
            {
                name = $"{prefix} {number++}";
            } while (sources.Exists(source => string.Equals(source?.DisplayName?.Trim(), name, StringComparison.OrdinalIgnoreCase)));
            return name;
        }

        public bool TryRemoveZone(int index)
        {
            if (index < 0 || index >= zones.Count) return false;
            zones.RemoveAt(index);
            return true;
        }

        // Scenariusze A/B/C zmieniają tylko emisję stref, bez ruszania geometrii i miast.
        public bool TrySetZoneEmission(float emission)
        {
            if (!InRange(emission, 0f, 1f) || zones.Exists(zone => zone == null)) return false;
            for (int i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];
                zones[i] = new IndustrialZoneData(zone.Id, zone.DisplayName, zone.PositionKm,
                    emission, zone.IlluminatedAreaKm2, zone.LightingType, zone.LampSpectrum);
            }
            return true;
        }

        private static bool ValidPosition(Vector2 point) =>
            InRange(point.x, MinCoordinateKm, MaxCoordinateKm) && InRange(point.y, MinCoordinateKm, MaxCoordinateKm);

        private static bool InRange(float value, float min, float max) =>
            !float.IsNaN(value) && !float.IsInfinity(value) && value >= min && value <= max;
    }
}
