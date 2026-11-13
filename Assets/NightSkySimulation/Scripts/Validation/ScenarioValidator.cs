using System.Collections.Generic;
using NightSkySimulation.Model;
using UnityEngine;

namespace NightSkySimulation.Validation
{
    public static class ScenarioValidator
    {
        public static List<string> Validate(SimulationScenario scenario)
        {
            var errors = new List<string>();
            if (scenario == null)
            {
                errors.Add("Nie przypisano scenariusza symulacji.");
                return errors;
            }

            var ids = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < scenario.Cities.Count; i++)
            {
                var city = scenario.Cities[i];
                string label = $"Miasto {i + 1}";
                ValidateSource(city, label, ids, errors);
                if (city != null && (city.Population < CityData.MinPopulation || city.Population > CityData.MaxPopulation))
                    errors.Add($"{label}: populacja musi mieścić się w zakresie 5 000-200 000 osób.");
            }
            for (int i = 0; i < scenario.Zones.Count; i++)
            {
                var zone = scenario.Zones[i];
                string label = $"Strefa {i + 1}";
                ValidateSource(zone, label, ids, errors);
                if (zone != null && !InRange(zone.IlluminatedAreaKm2, IndustrialZoneData.MinAreaKm2, IndustrialZoneData.MaxAreaKm2))
                    errors.Add($"{label}: powierzchnia musi mieścić się w zakresie 0,05-5 km².");
            }
            return errors;
        }

        private static void ValidateSource(SourceData source, string label, HashSet<string> ids, List<string> errors)
        {
            if (source == null)
            {
                errors.Add($"{label}: brak danych źródła.");
                return;
            }
            if (string.IsNullOrWhiteSpace(source.Id))
                errors.Add($"{label}: identyfikator jest wymagany.");
            else if (!ids.Add(source.Id.Trim()))
                errors.Add($"{label}: powtórzony identyfikator '{source.Id}'.");
            if (string.IsNullOrWhiteSpace(source.DisplayName))
                errors.Add($"{label}: nazwa jest wymagana.");
            if (!InRange(source.PositionKm.x, SimulationScenario.MinCoordinateKm, SimulationScenario.MaxCoordinateKm)
                || !InRange(source.PositionKm.y, SimulationScenario.MinCoordinateKm, SimulationScenario.MaxCoordinateKm))
                errors.Add($"{label}: współrzędne muszą mieścić się w zakresie -75 do 75 km.");
            if (!InRange(source.Emission, 0f, 1f))
                errors.Add($"{label}: emisja musi mieścić się w zakresie 0-1.");
        }

        private static bool InRange(float value, float min, float max)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= min && value <= max;
        }
    }
}
