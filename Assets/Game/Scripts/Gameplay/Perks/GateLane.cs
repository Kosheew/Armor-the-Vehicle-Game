using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The strip of the road a gate has to cover so that every shot fired from the car toward a spot of the HUD gate
    /// meets it, however far away the gate stands.
    /// </summary>
    public static class GateLane
    {
        /// <summary>
        /// The points are where the corners of the HUD gate fall on the road. False when none is ahead of the car.
        /// </summary>
        public static bool TryGet(Vector3 car, Vector3[] points, float gateZ, out float left, out float right)
        {
            left = float.MaxValue;
            right = float.MinValue;
            foreach (var point in points)
            {
                float ahead = point.z - car.z;
                if (ahead <= 0f) continue;

                float x = car.x + (point.x - car.x) * (gateZ - car.z) / ahead;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
            }

            return left <= right;
        }
    }
}
