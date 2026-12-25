using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The boss: walks up to a set distance from the car, stops and every few seconds winds up one of its two attacks,
    /// taking turns. The wind-up is shown by a red pulse, a growing disc under the car and a brighter weak spot. Enough
    /// damage during the wind-up cancels the attack and stuns the boss. Frost does not slow it, it never leaves the road.
    /// </summary>
    public class BossBehaviour : EnemyAbility
    {
        private static readonly Color Warning = new Color(1f, 0.2f, 0.15f, 1f);
        private static readonly Color Stunned = new Color(0.56f, 0.85f, 1f, 1f);

        private IPoolService _pools;
        private Car _car;
        private BossRun _boss;
        private RunModifiers _run;
        private IAnalytics _analytics;
        private ISoundService _sound;
        private IVibrationService _vibration;

        private bool _holding;
        private bool _telegraph;
        private bool _tinted;
        private float _age;
        private float _telegraphTime;
        private float _cooldown;
        private float _stun;
        private float _absorbed;
        private bool _enraged;
        private SlamZone _zone;
        private BossProfile _profile;
        private BossAttack _attack;
        private int _turn;
        private int _shotsLeft;
        private float _shotTimer;
        private float _windUp = 1f;
        private bool _charging;
        private bool _retreating;

        public override EnemyBehavior Behavior => EnemyBehavior.Boss;
        public override bool HurtsOnTouch => false;
        public override bool Persistent => true;
        public override bool IgnoresFrost => true;

        [Inject]
        public void Construct(IPoolService pools, Car car, BossRun boss, RunModifiers run, IAnalytics analytics,
            ISoundService sound, IVibrationService vibration)
        {
            _pools = pools;
            _car = car;
            _boss = boss;
            _run = run;
            _analytics = analytics;
            _sound = sound;
            _vibration = vibration;
        }

        public override void Begin()
        {
            _holding = false;
            _telegraph = false;
            _tinted = false;
            _enraged = false;
            _age = 0f;
            _stun = 0f;
            _absorbed = 0f;
            _cooldown = BossConstants.FirstAttackDelay;
            _turn = 0;
            Settle();
            _profile = _boss.Profile;
            Owner.WeakSpot.Show(_profile.WeakBone, _profile.WeakOffset, Owner.Size);
            _boss.Appear(this);
            Track("boss_start");
        }

        public override void End()
        {
            CancelSlam(false);
            Owner.WeakSpot.Hide();
            _boss.Forget(this);
            base.End();
        }

        public override bool Holds(float sqrDistance)
        {
            if (!_holding && sqrDistance <= BossConstants.HoldDistance * BossConstants.HoldDistance) _holding = true;
            return _holding;
        }

        public override void Tick()
        {
            if (!_car.TargetAlive)
            {
                CancelSlam(false);
                Settle();
                return;
            }

            _age += Time.deltaTime;
            if (!_enraged && _age >= BossConstants.EnrageSeconds)
            {
                _enraged = true;
                _boss.ReportEnrage();
            }

            if (_stun > 0f)
            {
                _stun -= Time.deltaTime;
                if (_stun <= 0f) ShowTint(Color.white, false);
                return;
            }

            if (_telegraph)
            {
                _telegraphTime += Time.deltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(_telegraphTime * 18f);
                ShowTint(Color.Lerp(Color.white, Warning, 0.35f + 0.65f * pulse), true);
                if (_attack == BossAttack.Slam) Jump(_telegraphTime / _windUp);
                if (_telegraphTime >= _windUp) Strike();
                return;
            }

            if (_shotsLeft > 0)
            {
                _shotTimer -= Time.deltaTime;
                if (_shotTimer <= 0f) Spit();
                return;
            }

            if (!_holding || _charging || _retreating) return;

            _cooldown -= Time.deltaTime * (_enraged ? 2f : 1f);
            if (_cooldown <= 0f) WindUp();
        }

        public override int Absorb(int damage, bool piercing) =>
            _holding ? damage : Mathf.Max(1, Mathf.RoundToInt(damage * BossConstants.EntryDamageShare));

        public override void Damaged(int damage)
        {
            _boss.ReportHealth(Share());
            if (!_telegraph) return;

            _absorbed += damage;
            float needed = BossConstants.StaggerShare * Owner.HealthMax;
            _boss.StaggerProgress = needed > 0f ? Mathf.Clamp01(_absorbed / needed) : 1f;
            if (_absorbed < needed) return;

            CancelSlam(false);
            _stun = BossConstants.StaggerSeconds;
            _cooldown = BossConstants.SlamCooldown;
            ShowTint(Stunned, true);
            _boss.ReportStagger();
            Track("boss_staggered");
        }

        public override void Killed()
        {
            CancelSlam(false);
            _pools.Spawn<PooledFx>(PoolKeys.BlastFx, transform.position + Vector3.up * (2f * Owner.Size), Quaternion.identity);
            Track("boss_killed", ("time_to_kill", Mathf.RoundToInt(_age)));
            _boss.ReportDefeat();
        }

        /// <summary>The car came back to life: no slam right away.</summary>
        public void Revive()
        {
            CancelSlam(false);
            Settle();
            // A charge may have been cut off right at the car; Drives ends the retreat at once when the boss is far enough.
            _retreating = true;
            _stun = BossConstants.ReviveStunSeconds;
            _cooldown = BossConstants.SlamCooldown;
            ShowTint(Stunned, true);
        }

        private float Share() => Owner.HealthMax > 0 ? Mathf.Clamp01((float)Owner.Health / Owner.HealthMax) : 0f;

        // Forgets the rest of an attack that has already begun.
        private void Settle()
        {
            _shotsLeft = 0;
            _charging = false;
            _retreating = false;
        }

        // The charge runs up to the car, hits and falls back to the fighting distance.
        public override bool Drives(Vector3 toCar, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (_stun > 0f && !_retreating) return false;

            toCar.y = 0f;
            if (!_charging && !_retreating)
            {
                // Runs in from the horizon: the fight must happen where the player sees it.
                if (_holding || toCar.sqrMagnitude <= BossConstants.HoldDistance * BossConstants.HoldDistance) return false;

                velocity = toCar.normalized * BossConstants.EntrySpeed;
                return true;
            }

            if (_charging)
            {
                if (toCar.sqrMagnitude > BossConstants.ChargeReach * BossConstants.ChargeReach)
                {
                    velocity = toCar.normalized * BossConstants.ChargeSpeed;
                    return true;
                }

                _charging = false;
                _retreating = true;
                HitCar(BossConstants.ChargeArmorShare, "charge");
            }

            if (toCar.sqrMagnitude < BossConstants.HoldDistance * BossConstants.HoldDistance)
            {
                velocity = -toCar.normalized * BossConstants.RetreatSpeed;
                return true;
            }

            _retreating = false;
            return false;
        }

        private void WindUp()
        {
            _attack = _profile.Attack(_turn++);
            _windUp = _attack == BossAttack.Slam ? BossConstants.SlamSeconds : BossConstants.WindUpSeconds;
            Owner.WeakSpot.Alert = true;
            _telegraph = true;
            _telegraphTime = 0f;
            _absorbed = 0f;
            _boss.StaggerProgress = 0f;
            // The disc means "the ground under you": a summon does not touch the car, so it has none.
            if (_attack != BossAttack.Summon)
            {
                _zone = _pools.Spawn<SlamZone>(PoolKeys.SlamZone, _car.TargetPosition.position, Quaternion.identity);
                _zone.Show(_car.TargetPosition.position, BossConstants.SlamZoneRadius, _windUp);
            }

            _boss.ReportSlamStart(_windUp);
        }

        // Stands, goes up and comes down at the very end of the wind-up.
        private void Jump(float share) =>
            Owner.Lift(BossConstants.JumpHeight * Mathf.Sin(Mathf.InverseLerp(0.45f, 1f, share) * Mathf.PI));

        private void Strike()
        {
            CancelSlam(true);
            _cooldown = BossConstants.SlamCooldown;
            switch (_attack)
            {
                case BossAttack.Slam:
                    HitCar(BossConstants.SlamArmorShare, "slam");
                    break;
                case BossAttack.Throw:
                    _pools.Spawn<ThrownBarrel>(PoolKeys.ThrownBarrel, Mouth(), Quaternion.identity).Launch(
                        _car.TargetPosition.position + Vector3.up, BossConstants.ThrowFlight,
                        ArmorDamage(BossConstants.ThrowArmorShare), Owner.HealthMax * BossConstants.ThrowHealthShare);
                    break;
                case BossAttack.Volley:
                    _shotsLeft = BossConstants.VolleyShots;
                    _shotTimer = 0f;
                    break;
                case BossAttack.Summon:
                    Summon();
                    break;
                case BossAttack.Charge:
                    _charging = true;
                    break;
            }
        }

        private void Spit()
        {
            _shotsLeft--;
            _shotTimer = BossConstants.VolleyGap;
            _pools.Spawn<SpitProjectile>(PoolKeys.SpitProjectile, Mouth(), Quaternion.identity).Launch(
                _car.TargetPosition.position + Vector3.up, BossConstants.VolleyFlight,
                ArmorDamage(BossConstants.VolleyArmorShare));
        }

        private void Summon()
        {
            Vector3 center = transform.position;
            for (int i = 0; i < BossConstants.SummonCount; i++)
            {
                float lane = i - (BossConstants.SummonCount - 1) * 0.5f;
                Owner.Call(_profile.Helpers, center + new Vector3(lane * 2.6f, 0f, 6f + Mathf.Abs(lane) * 2f));
            }
        }

        private Vector3 Mouth() => transform.position + Vector3.up * (3.2f * Owner.Size) + Vector3.back * Owner.Size;

        private int ArmorDamage(float share) =>
            Mathf.RoundToInt(_car.MaxHealth * share * _run.BossDamage * Mathf.Min(_run.EnemyDamage, BossConstants.SlamDamageCap));

        private void HitCar(float share, string attack)
        {
            if (_car.Invulnerable) return;

            int damage = ArmorDamage(share);
            _car.TakeDamage(damage);
            _sound.Play(SoundId.Explosion);
            _vibration.Play(VibrationId.Heavy);
            Track("boss_slam", ("damage", damage), ("attack", attack));
        }

        private void CancelSlam(bool landed)
        {
            if (_zone != null)
            {
                _pools.Despawn(_zone);
                _zone = null;
            }

            if (!_telegraph) return;

            _telegraph = false;
            Owner.WeakSpot.Alert = false;
            Owner.Lift(0f);
            _boss.ReportSlamEnd(landed);
            ShowTint(Color.white, false);
        }

        // Paints only when the colour is meant to change every frame or the zombie is not already white.
        private void ShowTint(Color color, bool on)
        {
            if (!on && !_tinted) return;

            _tinted = on;
            Tint(color);
        }

        // Analytics must never break a fight.
        private void Track(string name, params (string key, object value)[] extra)
        {
            try
            {
                var parameters = new (string key, object value)[extra.Length + 1];
                parameters[0] = ("level", _run.Level);
                for (int i = 0; i < extra.Length; i++) parameters[i + 1] = extra[i];
                _analytics.Track(name, parameters);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"[Analytics] {name} was lost: {exception.Message}");
            }
        }
    }
}
