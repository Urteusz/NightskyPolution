using System;
using UnityEngine;

namespace NightSkySimulation.Model
{
    public static class MapCoordinates
    {
        // Model Y is north on the flat map. Unity Y remains available for height.
        public static Vector3 ToWorld(Vector2 positionKm, float unitsPerKm = 1f, float height = 0f)
        {
            ValidateScale(unitsPerKm);
            return new Vector3(positionKm.x * unitsPerKm, height, positionKm.y * unitsPerKm);
        }

        public static Vector2 ToModel(Vector3 worldPosition, float unitsPerKm = 1f)
        {
            ValidateScale(unitsPerKm);
            return new Vector2(worldPosition.x / unitsPerKm, worldPosition.z / unitsPerKm);
        }

        private static void ValidateScale(float unitsPerKm)
        {
            if (float.IsNaN(unitsPerKm) || float.IsInfinity(unitsPerKm) || unitsPerKm <= 0f)
                throw new ArgumentOutOfRangeException(nameof(unitsPerKm), "Scale must be finite and positive.");
        }
    }
}
