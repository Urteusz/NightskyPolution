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
        [SerializeField] private Vector2 positionKm; // Położenie źródła w km.
        [Range(0f, 1f)] [SerializeField] private float emission = 1f; // f: od wyłączenia do pełnej emisji.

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
        [Tooltip("Populacja jako parametr")]
        [Range(MinPopulation, MaxPopulation)] [SerializeField] private int population = 100000;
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
        [Tooltip("Strefa w kilometrach kwadratowych")]
        [Range(MinAreaKm2, MaxAreaKm2)] [SerializeField] private float illuminatedAreaKm2 = 1f;
        [InspectorName("Typ oświetlenia")]
        [Tooltip("Typ określa bazowy współczynnik gamma emisji strefy.")]
        [SerializeField] private ZoneLightingType lightingType = ZoneLightingType.IndustrialAverage;
        public float IlluminatedAreaKm2 => illuminatedAreaKm2;
        public ZoneLightingType LightingType => lightingType;

        public IndustrialZoneData() { }

        public IndustrialZoneData(string id, string displayName, Vector2 positionKm, float emission,
            float illuminatedAreaKm2, ZoneLightingType lightingType = ZoneLightingType.IndustrialAverage)
            : base(id, displayName, positionKm, emission)
        {
            this.illuminatedAreaKm2 = illuminatedAreaKm2;
            this.lightingType = lightingType;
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
    }
}
