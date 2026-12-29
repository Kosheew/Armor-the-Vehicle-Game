using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The way between the road and the garage: a short straight along the road, a quarter turn and a straight up to
    /// the stand. The car backs in along it and leaves nose first, so both drives use the same line.
    /// </summary>
    public readonly struct GaragePath
    {
        private const float TurnRadius = 9f;

        private readonly Vector3 _road, _stand;
        private readonly float _radius, _straight, _arc;

        /// <summary>The stand must be to the right of the road pose and behind it; the car on the road looks to +z.</summary>
        public GaragePath(Vector3 road, Vector3 stand)
        {
            _road = road;
            _stand = stand;
            _radius = Mathf.Min(TurnRadius, stand.x - road.x, road.z - stand.z);
            _straight = road.z - stand.z - _radius;
            _arc = _radius * Mathf.PI * 0.5f;
            Length = _straight + _arc + stand.x - road.x - _radius;
        }

        public float Length { get; }

        /// <summary>Where the car is and where its nose looks after so many metres from the road.</summary>
        public Vector3 At(float metres, out float yaw)
        {
            if (metres <= _straight)
            {
                yaw = 0f;
                return _road + Vector3.back * metres;
            }

            if (metres >= _straight + _arc)
            {
                yaw = -90f;
                return new Vector3(_stand.x - (Length - metres), _road.y, _stand.z);
            }

            float angle = (metres - _straight) / _radius;
            yaw = -angle * Mathf.Rad2Deg;
            return new Vector3(_road.x + _radius * (1f - Mathf.Cos(angle)), _road.y,
                _stand.z + _radius * (1f - Mathf.Sin(angle)));
        }
    }
}
