using System;
using ArmorRush.Core;
using ArmorRush.Meta;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class Turret : MonoBehaviour, IUpdatable
    {
        private const float MaxAimAngle = 80f;
        // A zombie this close to the aimed direction pulls the barrel onto itself.
        private const float AssistAngle = 7f;
        private const float AssistRange = 75f;
        // A machine gun bullet and the turn of the barrel take about this long to reach what a boss has thrown.
        private const float LeadSeconds = 0.2f;
        private const float SlideForce = 110f;
        private const float SlideDrag = 11f;

        // Spin-Up perk: how fast the barrels wind up while the aim is held, and the turn that counts as holding it.
        private const float SpinUpSeconds = 1.5f;
        private const float SteadyDegreesPerSecond = 60f;

        [SerializeField] private TurretSettings turretSettings;
        [SerializeField] private Transform muzzlePoint;

        private Camera _mainCamera;
        private Plane _aimPlane;
        private float _muzzleYawOffset;
        private float _cooldownCounter;
        private float _aimYaw;
        private int _fanSide;
        private TurretRecoil _recoil;
        private bool _slides;
        private Transform _car;
        private float _yaw;
        private float _yawSpeed;
        private float _spin;
        private float _lastYaw;

        private IPoolService _pools;
        private ITouchHandler _touchHandler;
        private RunModifiers _run;
        private ISoundService _sound;

        /// <summary>A shot has left the barrel; 1 is the strength of one machine gun shot.</summary>
        public event Action<float> Fired;

        public float BaseCooldown => turretSettings.Cooldown;

        [Inject]
        public void Construct(IPoolService pools, ITouchHandler touchHandler, RunModifiers run, ISoundService sound, BiomeConfig biome)
        {
            _slides = biome.rule == BiomeRule.Ice;
            _pools = pools;
            _touchHandler = touchHandler;
            _run = run;
            _sound = sound;
        }

        public void Init()
        {
            _mainCamera = Camera.main;
            _car = GetComponentInParent<Car>().transform;
            _recoil = GetComponentInChildren<TurretRecoil>(true);
            _aimPlane = new Plane(Vector3.up, new Vector3(0, muzzlePoint.position.y, 0));
            // The barrel does not point along the turret's own forward axis.
            _muzzleYawOffset = Vector3.SignedAngle(Flat(transform.forward), Flat(muzzlePoint.forward), Vector3.up);
        }

        public void UpdateObject()
        {
            if (_touchHandler.IsTouchActive()) ReadAim(_touchHandler.GetTouchPosition());

            if (_slides) SlideTo(Assist(_aimYaw));
            else TurnTo(Assist(_aimYaw), turretSettings.TurnSpeed);
            Shoot();
        }

        /// <summary>Idle movement while the car waits in the menu.</summary>
        public void LookAround() => TurnTo(CarYaw + Mathf.Sin(Time.time * 0.6f) * 30f, 2f);

        public void Center()
        {
            _aimYaw = 0f;
            TurnTo(CarYaw, 5f);
        }

        // On the way to the garage and on its lift the car does not look along the road.
        private float CarYaw => _car.eulerAngles.y;

        private void ReadAim(Vector2 screenPosition)
        {
            Ray ray = _mainCamera.ScreenPointToRay(screenPosition);
            if (!_aimPlane.Raycast(ray, out float distance)) return;

            Vector3 direction = Flat(ray.GetPoint(distance) - transform.position);
            if (direction.sqrMagnitude < 0.01f) return;

            _aimYaw = Mathf.Clamp(Yaw(direction), -MaxAimAngle, MaxAimAngle);
        }

        private float Assist(float yaw)
        {
            float best = AssistAngle;
            float result = yaw;

            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                Vector3 offset = Flat(enemy.transform.position - transform.position);
                if (offset.z <= 0f || offset.sqrMagnitude > AssistRange * AssistRange) continue;

                Prefer(offset, yaw, ref best, ref result);
                var spot = ((Enemy)enemy).WeakSpot;
                if (spot.isActiveAndEnabled) Prefer(Flat(spot.transform.position - transform.position), yaw, ref best, ref result);
            }

            PreferShots(PoolKeys.ThrownBarrel, yaw, ref best, ref result);
            PreferShots(PoolKeys.BossSpit, yaw, ref best, ref result);
            return result;
        }

        // Without this the boss next to it pulls the aim away. The finger is on the projectile, the barrel goes ahead of it.
        private void PreferShots(string key, float yaw, ref float best, ref float result)
        {
            var active = _pools.GetActive(key);
            for (int i = 0; i < active.Count; i++)
            {
                var shot = (BossProjectile)active[i];
                if (!shot.Shootable) continue;

                float difference = Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw(Flat(shot.transform.position - transform.position))));
                if (difference >= best) continue;

                best = difference;
                Vector3 ahead = shot.Ahead(LeadSeconds / _run.Weapon.speed);
                result = Mathf.Clamp(Yaw(Flat(ahead - transform.position)), -MaxAimAngle, MaxAimAngle);
            }
        }

        private static void Prefer(Vector3 offset, float yaw, ref float best, ref float result)
        {
            float candidate = Yaw(offset);
            float difference = Mathf.Abs(Mathf.DeltaAngle(yaw, candidate));
            if (difference >= best) return;

            best = difference;
            result = Mathf.Clamp(candidate, -MaxAimAngle, MaxAimAngle);
        }

        private void TurnTo(float yaw, float speed)
        {
            Quaternion target = Quaternion.Euler(0, yaw - _muzzleYawOffset, 0);
            transform.rotation = Quaternion.Lerp(transform.rotation, target, speed * Time.deltaTime);
        }

        // On ice the barrel is a loose spring: it lags behind the finger and slides a little past the target.
        private void SlideTo(float yaw)
        {
            // Even at a low frame rate the spring must not blow up.
            float deltaTime = Mathf.Min(Time.deltaTime, 0.033f);
            _yawSpeed += ((yaw - _yaw) * SlideForce - _yawSpeed * SlideDrag) * deltaTime;
            _yaw += _yawSpeed * deltaTime;
            transform.rotation = Quaternion.Euler(0f, _yaw - _muzzleYawOffset, 0f);
        }

        private void Shoot()
        {
            var weapon = _run.Weapon;
            if (_run.SpinUp > 0f) Spin();
            _cooldownCounter += Time.deltaTime;
            float cooldown = turretSettings.Cooldown * weapon.cooldown / (_run.FireRate * (1f + _run.SpinUp * _spin));
            if (_cooldownCounter < cooldown) return;

            Vector3 forward = Flat(muzzlePoint.forward).normalized;
            var rotation = Quaternion.LookRotation(forward);
            float damage = _run.Damage * weapon.damage;
            int pellets = weapon.pellets + (weapon.kind == WeaponKind.Shotgun ? _run.ExtraPellets : 0);
            for (int i = 0; i < pellets; i++)
            {
                float angle = pellets > 1 ? weapon.spread * ((float)i / (pellets - 1) - 0.5f) : 0f;
                Launch(weapon, forward, angle, damage);
            }

            if (_run.ExtraBullets > 0) ShootFan(weapon, forward, damage);
            _pools.Spawn<PooledFx>(PoolKeys.MuzzleFx, muzzlePoint.position, rotation);
            _sound.Play(weapon.sound);
            // The rest is kept, so the fire rate does not depend on the frame rate.
            _cooldownCounter = Mathf.Min(_cooldownCounter - cooldown, cooldown);
            if (_recoil != null) _recoil.Kick(forward, weapon.kick);
            Fired?.Invoke(weapon.kick);
        }

        private void Spin()
        {
            float yaw = transform.eulerAngles.y;
            bool steady = Mathf.Abs(Mathf.DeltaAngle(yaw, _lastYaw)) <= SteadyDegreesPerSecond * Time.deltaTime;
            _lastYaw = yaw;
            // Losing the aim costs the speed three times faster than it was won.
            _spin = Mathf.Clamp01(_spin + Time.deltaTime / SpinUpSeconds * (steady ? 1f : -3f));
        }

        private void Launch(WeaponItem weapon, Vector3 forward, float angle, float damage)
        {
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * forward;
            _pools.Spawn<Bullet>(weapon.bullet, muzzlePoint.position, Quaternion.LookRotation(direction))
                .Launch(direction, damage, weapon);
        }

        // Multishot perk: extra bullets at reduced damage, 7°, 14°... off the aim, taking turns left and right.
        // With a single extra bullet the side swaps every shot, so the fan stays even over time.
        private void ShootFan(WeaponItem weapon, Vector3 forward, float shotDamage)
        {
            int count = _run.ExtraBullets;
            float damage = shotDamage * PerkConstants.ExtraBulletDamage;

            for (int i = 0; i < count; i++)
            {
                float side = (i + _fanSide) % 2 == 0 ? 1f : -1f;
                // Outside the shotgun's own cone.
                float angle = side * (weapon.spread * 0.5f + PerkConstants.FanStepAngle * (i / 2 + 1));
                Launch(weapon, forward, angle, damage);
            }

            _fanSide ^= 1;
        }

        private static float Yaw(Vector3 direction) => Vector3.SignedAngle(Vector3.forward, direction, Vector3.up);

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
