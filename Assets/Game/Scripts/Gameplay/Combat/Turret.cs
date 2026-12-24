using System;
using ArmorRush.Core;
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
        private const float SlideForce = 110f;
        private const float SlideDrag = 11f;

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
        private float _yaw;
        private float _yawSpeed;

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
        public void LookAround() => TurnTo(Mathf.Sin(Time.time * 0.6f) * 30f, 2f);

        public void Center()
        {
            _aimYaw = 0f;
            TurnTo(0f, 5f);
        }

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

            foreach (var enemy in _pools.GetActive(PoolKeys.Enemy))
            {
                Vector3 offset = Flat(enemy.transform.position - transform.position);
                if (offset.z <= 0f || offset.sqrMagnitude > AssistRange * AssistRange) continue;

                Prefer(offset, yaw, ref best, ref result);
                var spot = ((Enemy)enemy).WeakSpot;
                if (spot.isActiveAndEnabled) Prefer(Flat(spot.transform.position - transform.position), yaw, ref best, ref result);
            }

            return result;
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
            _cooldownCounter += Time.deltaTime;
            float cooldown = turretSettings.Cooldown / _run.FireRate;
            if (_cooldownCounter < cooldown) return;

            Vector3 forward = Flat(muzzlePoint.forward).normalized;
            var rotation = Quaternion.LookRotation(forward);
            _pools.Spawn<Bullet>(PoolKeys.Bullet, muzzlePoint.position, rotation).Launch(forward, _run.Damage);
            if (_run.ExtraBullets > 0) ShootFan(forward);
            _pools.Spawn<PooledFx>(PoolKeys.MuzzleFx, muzzlePoint.position, rotation);
            _sound.Play(SoundId.Shot);
            // The rest is kept, so the fire rate does not depend on the frame rate.
            _cooldownCounter = Mathf.Min(_cooldownCounter - cooldown, cooldown);
            if (_recoil != null) _recoil.Kick(forward);
            Fired?.Invoke(1f);
        }

        // Multishot perk: extra bullets at reduced damage, 7°, 14°... off the aim, taking turns left and right.
        // With a single extra bullet the side swaps every shot, so the fan stays even over time.
        private void ShootFan(Vector3 forward)
        {
            int count = _run.ExtraBullets;
            float damage = _run.Damage * PerkConstants.ExtraBulletDamage;

            for (int i = 0; i < count; i++)
            {
                float side = (i + _fanSide) % 2 == 0 ? 1f : -1f;
                float angle = side * PerkConstants.FanStepAngle * (i / 2 + 1);
                Vector3 direction = Quaternion.Euler(0, angle, 0) * forward;
                _pools.Spawn<Bullet>(PoolKeys.Bullet, muzzlePoint.position, Quaternion.LookRotation(direction))
                    .Launch(direction, damage);
            }

            _fanSide ^= 1;
        }

        private static float Yaw(Vector3 direction) => Vector3.SignedAngle(Vector3.forward, direction, Vector3.up);

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
