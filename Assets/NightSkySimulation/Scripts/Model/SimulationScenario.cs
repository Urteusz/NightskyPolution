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
        [Tooltip("Model coordinates in kilometres, independent of Unity transforms.")]
        [SerializeField] private Vector2 positionKm;
        [Range(0f, 1f)] [SerializeField] private float emission = 1f;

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

        [Tooltip("Population used as a scenario parameter, not measured light output.")]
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

        [Tooltip("Illuminated yards, parking and roads in square kilometres, not building area.")]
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
        public const float MinCoordinateKm = -75f;
        public const float MaxCoordinateKm = 75f;
        public const float MapSizeKm = MaxCoordinateKm - MinCoordinateKm;

        [SerializeField] private List<CityData> cities = new List<CityData>();
        [SerializeField] private List<IndustrialZoneData> zones = new List<IndustrialZoneData>();

        public IReadOnlyList<CityData> Cities => cities;
        public IReadOnlyList<IndustrialZoneData> Zones => zones;
    }
}
