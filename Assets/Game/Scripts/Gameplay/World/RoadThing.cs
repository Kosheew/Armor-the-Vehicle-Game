using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>Something that stands on the road, rides past the car with it and can be shot.</summary>
    public abstract class RoadThing : MonoBehaviour, IPooledObject, IBulletTarget
    {
        private const float BehindCar = 16f;

        [SerializeField, Tooltip("Bullets it takes")]
        private int shots = 1;

        private int _shotsLeft;
        private Ground _ground;

        protected IPoolService Pools { get; private set; }
        protected Car Car { get; private set; }
        protected RunModifiers Run { get; private set; }

        /// <summary>1 when whole, 0 when shot to the end.</summary>
        protected float Left => shots > 0 ? (float)_shotsLeft / shots : 0f;

        [Inject]
        public void Construct(IPoolService pools, Car car, Ground ground, RunModifiers run)
        {
            Pools = pools;
            Car = car;
            Run = run;
            _ground = ground;
        }

        public virtual void OnSpawned() => _shotsLeft = shots;

        public void OnDespawned() => _shotsLeft = 0;

        public void Hit(int damage)
        {
            if (_shotsLeft <= 0) return;

            _shotsLeft--;
            if (_shotsLeft == 0) Broken();
            else Struck();
        }

        /// <summary>The last bullet: the thing takes itself off the road here.</summary>
        protected abstract void Broken();

        protected virtual void Struck()
        {
        }

        protected virtual void Tick()
        {
        }

        private void Update()
        {
            if (_shotsLeft <= 0) return;

            transform.position += Vector3.back * _ground.Step;
            if (transform.position.z < Car.transform.position.z - BehindCar)
            {
                Pools.Despawn(this);
                return;
            }

            Tick();
        }
    }
}
