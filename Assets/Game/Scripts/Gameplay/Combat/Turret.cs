using ArmorRush.Core;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    public class Turret : MonoBehaviour, IUpdatable
    {
        private const float MaxAimAngle = 80f;

        [SerializeField] private TurretSettings turretSettings;
        [SerializeField] private Transform muzzlePoint;

        private Camera _mainCamera;
        private Plane _aimPlane;
        private float _muzzleYawOffset;
        private float _cooldownCounter;

        private CustomPool<Bullet> _bulletPool;
        private ITouchHandler _touchHandler;
        private RunModifiers _run;
        private SoundService _sound;

        public float BaseCooldown => turretSettings.Cooldown;

        [Inject]
        public void Construct(CustomPool<Bullet> bulletPool, ITouchHandler touchHandler, RunModifiers run, SoundService sound)
        {
            _bulletPool = bulletPool;
            _touchHandler = touchHandler;
            _run = run;
            _sound = sound;
        }

        public void Init()
        {
            _mainCamera = Camera.main;
            _aimPlane = new Plane(Vector3.up, new Vector3(0, muzzlePoint.position.y, 0));
            // The barrel does not point along the turret's own forward axis.
            _muzzleYawOffset = Vector3.SignedAngle(Flat(transform.forward), Flat(muzzlePoint.forward), Vector3.up);
        }

        public void UpdateObject()
        {
            if (_touchHandler.IsTouchActive())
            {
                AimAt(_touchHandler.GetTouchPosition());
            }

            Shoot();
        }

        private void AimAt(Vector2 screenPosition)
        {
            Ray ray = _mainCamera.ScreenPointToRay(screenPosition);
            if (!_aimPlane.Raycast(ray, out float distance)) return;

            Vector3 direction = Flat(ray.GetPoint(distance) - transform.position);
            if (direction.sqrMagnitude < 0.01f) return;

            float yaw = Mathf.Clamp(Vector3.SignedAngle(Vector3.forward, direction, Vector3.up), -MaxAimAngle, MaxAimAngle);
            Quaternion target = Quaternion.Euler(0, yaw - _muzzleYawOffset, 0);
            transform.rotation = Quaternion.Lerp(transform.rotation, target, turretSettings.TurnSpeed * Time.deltaTime);
        }

        private void Shoot()
        {
            _cooldownCounter += Time.deltaTime;
            if (_cooldownCounter < turretSettings.Cooldown / _run.FireRate) return;

            Bullet bullet = _bulletPool.Get();
            bullet.transform.position = muzzlePoint.position;
            bullet.Launch(muzzlePoint.forward, _run.Damage);
            _sound.Play(SoundId.Shot);
            _cooldownCounter = 0;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
