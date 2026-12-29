using System.Collections.Generic;
using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The boss: leaps in, walks from side to side in front of the car and attacks by turns. Every attack has an answer:
    /// the weak spot breaks a slam or a charge, a barrel is shot back, poison and the brood are shot down. A good answer
    /// opens the boss for a moment. Its health is cut into phases, each with a roar, a look, a pace and attacks of its own.
    /// </summary>
    public class BossBehaviour : EnemyAbility
    {
        private static readonly Color Warning = new Color(1f, 0.2f, 0.15f, 1f);
        private static readonly Color Stunned = new Color(0.56f, 0.85f, 1f, 1f);
        private static readonly Color Guarded = new Color(0.55f, 1f, 0.45f, 1f);
        private static readonly Color[] PhaseLooks =
        {
            Color.white, new Color(1f, 0.76f, 0.58f, 1f), new Color(1f, 0.52f, 0.46f, 1f)
        };

        private static readonly WeakPoint OpenPoint = new WeakPoint("Spine2", 0f, 0.1f, 0.7f);

        // A helper that vanished this close to the car bit it, farther away it was shot.
        private const float BiteDistance = 6f;

        // The leap of the entrance begins this far from the car and ends where the boss stops.
        private const float LeapFrom = 58f;
        private const float LeapHeight = 7f;

        [SerializeField, Tooltip("The shield of the armored kind; Iron Jaw carries it too")] private Transform shield;

        private readonly List<BossProjectile> _shots = new List<BossProjectile>(8);
        private readonly List<Enemy> _brood = new List<Enemy>(8);

        private IPoolService _pools;
        private Car _car;
        private BossRun _boss;
        private RunModifiers _run;
        private IAnalytics _analytics;
        private ISoundService _sound;
        private IVibrationService _vibration;

        private BossProfile _profile;
        private SlamZone _zone;
        private int _phase;
        private float _roar;
        private float _age;
        private bool _enraged;
        private bool _holding;
        private bool _shielded;
        private float _sway;

        // An attack lasts from its wind-up until the last thing it sent out is gone.
        private BossAttack _attack;
        private bool _attacking;
        private bool _telegraph;
        private float _telegraphTime;
        private float _windUp = 1f;
        private float _cooldown;
        private float _absorbed;
        private bool _missed;
        private int _turn;
        private int _shotsLeft;
        private int _shotCount;
        private float _shotTimer;
        private float _guard;
        private bool _charging;
        private bool _retreating;

        private float _stun;
        private bool _open;
        private int _spot;
        private float _spotTimer;

        public override EnemyBehavior Behavior => EnemyBehavior.Boss;
        public override bool HurtsOnTouch => false;
        public override bool Persistent => true;
        public override bool IgnoresFrost => true;

        /// <summary>Where a barrel shot back at it lands.</summary>
        public Vector3 Chest => transform.position + Vector3.up * (2f * Owner.Size);

        // What the boss does with its own body: only this can be stopped by hitting the weak spot.
        private bool UsesBody => _attack == BossAttack.Slam || _attack == BossAttack.Charge;

        private bool FirstOfTheGame => _run.Level <= BossConstants.EveryLevels;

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
            _phase = 0;
            _roar = 0f;
            _age = 0f;
            _enraged = false;
            _holding = false;
            _sway = 0f;
            _attacking = false;
            _telegraph = false;
            _turn = 0;
            _spot = 0;
            _stun = 0f;
            _open = false;
            _cooldown = BossConstants.FirstAttackDelay;
            Settle();
            _profile = _boss.Profile;
            _shielded = _profile.Shielded;
            shield.gameObject.SetActive(_shielded);
            MoveWeakSpot();
            _boss.Appear(this);
            Track("boss_start");
        }

        public override void End()
        {
            EndAttack();
            ClearShots();
            shield.gameObject.SetActive(false);
            Owner.WeakSpot.Hide();
            _boss.Forget(this);
            base.End();
        }

        public override bool Holds(float sqrDistance)
        {
            if (!_holding && sqrDistance <= BossConstants.HoldDistance * BossConstants.HoldDistance)
            {
                _holding = true;
                Owner.Lift(0f);
                Blast(transform.position);
                _boss.ReportLanding();
            }

            return _holding;
        }

        public override void Tick()
        {
            if (!_car.TargetAlive)
            {
                EndAttack();
                Settle();
                return;
            }

            _age += Time.deltaTime;
            if (!_enraged && _age >= BossConstants.EnrageSeconds)
            {
                _enraged = true;
                _boss.ReportEnrage();
            }

            if (!_holding) Leap();

            if (_roar > 0f)
            {
                Roar();
                return;
            }

            if (_stun > 0f)
            {
                _stun -= Time.deltaTime;
                if (_stun <= 0f) CloseUp();
                return;
            }

            if (_telegraph)
            {
                _telegraphTime += Time.deltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(_telegraphTime * 18f);
                Tint(Color.Lerp(PhaseLooks[_phase], Warning, 0.35f + 0.65f * pulse));
                if (_attack == BossAttack.Slam) Jump(_telegraphTime / _windUp);
                if (_telegraphTime >= _windUp) Strike();
                return;
            }

            if (_guard <= 0f && !_charging)
            {
                _spotTimer -= Time.deltaTime;
                if (_spotTimer <= 0f) MoveWeakSpot();
            }

            if (_shotsLeft > 0)
            {
                _shotTimer -= Time.deltaTime;
                if (_shotTimer <= 0f) Shoot();
                return;
            }

            if (_attacking)
            {
                if (_attack == BossAttack.Summon) WatchBrood();
                else if (!_charging && _shots.Count == 0) Answered();
                return;
            }

            if (!_holding || _retreating) return;

            _cooldown -= Time.deltaTime * (_enraged ? 2f : 1f);
            if (_cooldown <= 0f) WindUp();
        }

        public override int Absorb(int damage, bool piercing, bool weak)
        {
            float share = 1f;
            if (!_holding) share = BossConstants.EntryDamageShare;
            else if (_open) share = BossConstants.OpenDamage;
            else if (weak) _absorbed += damage;
            else if (_guard > 0f) share = BossConstants.GuardDamage;
            else if (_shielded)
            {
                share = BossConstants.ShieldDamage;
                _sound.Play(SoundId.ShieldHit);
            }
            else share = BossConstants.BodyDamage;

            return Mathf.Max(1, Mathf.RoundToInt(damage * share));
        }

        public override int Limit(int damage) =>
            _roar > 0f ? 0 : BossPhases.Limit(damage, Owner.Health, Owner.HealthMax, _phase);

        public override void Damaged(int damage)
        {
            _boss.ReportHealth(Mathf.Clamp01((float)Owner.Health / Owner.HealthMax));
            if (BossPhases.IsOver(Owner.Health, Owner.HealthMax, _phase))
            {
                NextPhase();
                return;
            }

            if (!_attacking || !UsesBody) return;

            _boss.StaggerProgress = Mathf.Clamp01(_absorbed / (BossConstants.BreakShare * Owner.HealthMax));
            if (_boss.StaggerProgress >= 1f) Open();
        }

        public override void Killed()
        {
            EndAttack();
            ClearShots();
            Blast(Chest);
            Track("boss_killed", ("time_to_kill", Mathf.RoundToInt(_age)));
            _boss.FallPoint = Chest;
            _boss.ReportDefeat();
        }

        /// <summary>The car came back to life: the phase stays, but nothing of the old attack is left and none comes right away.</summary>
        public void Revive()
        {
            EndAttack();
            ClearShots();
            Settle();
            // A charge may have been cut off right at the car; Drives ends the retreat at once when the boss is far enough.
            _retreating = true;
            _open = false;
            _stun = BossConstants.ReviveStunSeconds;
            Tint(Stunned);
        }

        /// <summary>A projectile was shot down; a barrel comes back and hits the boss itself.</summary>
        public void ShotDown(BossProjectile shot, bool returned)
        {
            _shots.Remove(shot);
            if (!returned) return;

            int phase = _phase;
            Owner.TakeDamage(Mathf.RoundToInt(Owner.HealthMax * BossConstants.ReturnShare));
            // The hit may have killed it or brought the next phase.
            if (Owner.Health > 0 && phase == _phase && _roar <= 0f) Open();
        }

        /// <summary>A projectile got through to the car.</summary>
        public void Landed(BossProjectile shot, int damage)
        {
            _shots.Remove(shot);
            _missed = true;
            HitCar(damage);
        }

        // Up to the car and back after a charge; otherwise in from the horizon and then from side to side.
        public override bool Drives(Vector3 toCar, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            toCar.y = 0f;
            bool far = toCar.sqrMagnitude >= BossConstants.HoldDistance * BossConstants.HoldDistance;
            if (_retreating)
            {
                if (!far)
                {
                    velocity = -toCar.normalized * BossConstants.RetreatSpeed;
                    return true;
                }

                _retreating = false;
            }

            if (_stun > 0f || _roar > 0f) return false;

            if (_charging)
            {
                if (toCar.sqrMagnitude > BossConstants.ChargeReach * BossConstants.ChargeReach)
                {
                    velocity = toCar.normalized * BossConstants.ChargeSpeed;
                    return true;
                }

                EndAttack();
                _retreating = true;
                HitCar(ArmorDamage(BossConstants.ChargeArmorShare));
                return false;
            }

            if (!_holding)
            {
                velocity = toCar.normalized * BossConstants.EntrySpeed;
                return far;
            }

            if (_telegraph) return false;

            float speed = BossConstants.StrafeSpeeds[_phase];
            _sway += Time.deltaTime * speed / BossConstants.StrafeReach;
            float gap = Mathf.Sin(_sway) * BossConstants.StrafeReach + toCar.x;
            // Back to its distance too: the crowd behind pushes it at the car.
            float push = (BossConstants.HoldDistance + toCar.z) * 4f;
            velocity = new Vector3(Mathf.Clamp(gap * 4f, -speed, speed), 0f, Mathf.Clamp(push, -speed, speed));
            return true;
        }

        private void NextPhase()
        {
            _phase++;
            _turn = 0;
            EndAttack();
            ClearShots();
            Settle();
            _stun = 0f;
            _open = false;
            _cooldown = BossConstants.FirstAttackDelay;
            _roar = BossConstants.RoarSeconds;
            if (_shielded && _phase == BossPhases.Count - 1)
            {
                _shielded = false;
                shield.gameObject.SetActive(false);
                _pools.Spawn<PooledFx>(PoolKeys.ShieldFx, shield.position, Quaternion.identity);
            }

            _boss.ReportPhase(_phase);
            Track("boss_phase", ("phase", _phase + 1));
        }

        // A stamp with the new look; the ground shakes when it comes down.
        private void Roar()
        {
            _roar -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(_roar / BossConstants.RoarSeconds);
            Tint(Color.Lerp(PhaseLooks[_phase], Warning, Mathf.PingPong(t * 6f, 1f)));
            if (_holding) Owner.Lift(BossConstants.JumpHeight * 0.6f * Mathf.Sin(t * Mathf.PI));
            if (_roar > 0f) return;

            Blast(transform.position);
            CloseUp();
        }

        // The answer to an attack: it stands still, hurts more, and the target sits on its chest.
        private void Open()
        {
            EndAttack();
            Settle();
            _stun = BossConstants.OpenSeconds;
            _open = true;
            Owner.WeakSpot.Show(OpenPoint, Owner.Size);
            Tint(Stunned);
            _boss.ReportStagger();
            Track("boss_countered", ("attack", _attack.ToString().ToLowerInvariant()), ("phase", _phase + 1));
        }

        // Back to the fight; the pause may have begun in the middle of a charge.
        private void CloseUp()
        {
            _open = false;
            _retreating = _holding;
            MoveWeakSpot();
            Tint(PhaseLooks[_phase]);
        }

        // Forgets the rest of an attack that has already begun.
        private void Settle()
        {
            _shotsLeft = 0;
            _charging = false;
            _retreating = false;
            _guard = 0f;
            _brood.Clear();
        }

        private void MoveWeakSpot()
        {
            _spotTimer = BossConstants.WeakSpotSeconds;
            Owner.WeakSpot.Show(_profile.WeakPoints[_spot++ % _profile.WeakPoints.Length], Owner.Size);
        }

        private void WindUp()
        {
            _attack = _profile.Attack(_phase, _turn++);
            _attacking = true;
            _telegraph = true;
            _telegraphTime = 0f;
            _absorbed = 0f;
            _missed = false;
            _windUp = UsesBody ? BossConstants.SlamSeconds : BossConstants.WindUpSeconds;
            _boss.StaggerProgress = 0f;
            _boss.Attack = _attack;
            // The disc means "the ground under you", and the spinning target "hit here to stop it".
            if (UsesBody)
            {
                Owner.WeakSpot.Alert = true;
                _zone = _pools.Spawn<SlamZone>(PoolKeys.SlamZone, _car.TargetPosition.position, Quaternion.identity);
                _zone.Show(_car.TargetPosition.position, BossConstants.SlamZoneRadius, _windUp);
            }

            _boss.ReportSlamStart(_windUp);
        }

        // Stands, goes up and comes down at the very end of the wind-up.
        private void Jump(float share) =>
            Owner.Lift(BossConstants.JumpHeight * Mathf.Sin(Mathf.InverseLerp(0.45f, 1f, share) * Mathf.PI));

        private void Leap()
        {
            float left = transform.position.z - _car.TargetPosition.position.z;
            Owner.Lift(LeapHeight * Mathf.Sin(Mathf.InverseLerp(LeapFrom, BossConstants.HoldDistance, left) * Mathf.PI));
        }

        private void Strike()
        {
            StopWindUp();
            switch (_attack)
            {
                case BossAttack.Slam:
                    EndAttack();
                    HitCar(ArmorDamage(BossConstants.SlamArmorShare));
                    break;
                case BossAttack.Throw:
                case BossAttack.Volley:
                    var shots = _attack == BossAttack.Throw ? BossConstants.ThrowShots : BossConstants.VolleyShots;
                    _shotCount = Mathf.Max(1, shots[_phase] - (FirstOfTheGame ? 1 : 0));
                    _shotsLeft = _shotCount;
                    _shotTimer = 0f;
                    if (_attack == BossAttack.Volley) Guard();
                    break;
                case BossAttack.Summon:
                    Summon();
                    break;
                case BossAttack.Charge:
                    _charging = true;
                    Owner.WeakSpot.Alert = true;
                    break;
            }
        }

        // One after another in a fan, so the player sweeps across the road; a lone one goes left and right by turns.
        // Never down the middle, where the fire into the body would meet it.
        private void Shoot()
        {
            bool barrel = _attack == BossAttack.Throw;
            float fan = _shotCount > 1
                ? Mathf.Lerp(-1f, 1f, (float)(_shotsLeft - 1) / (_shotCount - 1))
                : _turn % 2 == 0 ? 1f : -1f;
            fan = Mathf.Sign(fan) * Mathf.Lerp(BossConstants.FanInner, 1f, Mathf.Abs(fan));
            float middle = (transform.position.x + _car.TargetPosition.position.x) * 0.5f;
            float side = Mathf.Clamp(fan * (barrel ? BossConstants.ThrowSide : BossConstants.VolleySide),
                -BossConstants.ShotReach - middle, BossConstants.ShotReach - middle);
            _shotsLeft--;
            _shotTimer = barrel ? BossConstants.ThrowGap : BossConstants.VolleyGap;

            Vector3 mouth = transform.position + Vector3.up * (3.2f * Owner.Size) + Vector3.back * Owner.Size;
            var shot = _pools.Spawn<BossProjectile>(barrel ? PoolKeys.ThrownBarrel : PoolKeys.BossSpit, mouth, Quaternion.identity);
            _shots.Add(shot);
            if (barrel)
                shot.Launch(this, side, BossConstants.ThrowFlight,
                    ArmorDamage(BossConstants.ThrowArmorShare), Owner.HealthMax * BossConstants.ThrowHealthShare);
            else
                shot.Launch(this, side, BossConstants.VolleyFlight,
                    ArmorDamage(BossConstants.VolleyArmorShare), Owner.HealthMax * BossConstants.VolleyHealthShare);
        }

        // Everything it threw is gone. A volley shot down to the last lump chokes the boss; a barrel has already answered.
        private void Answered()
        {
            if (_attack != BossAttack.Volley) EndAttack();
            else if (_missed) Unguard();
            else Open();
        }

        // Green: the body takes almost nothing until everything the boss has sent out is dealt with.
        private void Guard()
        {
            _guard = BossConstants.GuardSeconds;
            Owner.WeakSpot.Hide();
            Tint(Guarded);
        }

        private void Unguard()
        {
            EndAttack();
            Settle();
            CloseUp();
        }

        private void Summon()
        {
            Guard();
            Vector3 center = transform.position;
            center.x = _car.TargetPosition.position.x;
            for (int i = 0; i < BossConstants.SummonCount; i++)
            {
                float lane = i - (BossConstants.SummonCount - 1) * 0.5f;
                var helper = Owner.Call(_profile.Helpers, center + new Vector3(lane * 4f, 0f, -3f));
                if (helper != null) _brood.Add(helper);
            }
        }

        // shortcut: a helper killed and taken from the pool again within the same frame still counts; GuardSeconds ends it.
        private void WatchBrood()
        {
            _guard -= Time.deltaTime;
            for (int i = _brood.Count - 1; i >= 0; i--)
            {
                var helper = _brood[i];
                if (helper.gameObject.activeSelf) continue;

                Vector3 toCar = helper.transform.position - _car.TargetPosition.position;
                if (toCar.sqrMagnitude < BiteDistance * BiteDistance) _missed = true;
                _brood.RemoveAt(i);
            }

            if (_brood.Count > 0 && _guard > 0f) return;

            if (_brood.Count == 0 && !_missed) Open();
            else Unguard();
        }

        private int ArmorDamage(float share) =>
            Mathf.RoundToInt(_car.MaxHealth * share * _run.BossDamage * Mathf.Min(_run.EnemyDamage, BossConstants.SlamDamageCap));

        private void HitCar(int damage)
        {
            if (_car.Invulnerable || !_car.TargetAlive) return;

            if (UsesBody) _boss.ReportHit();
            _car.TakeDamage(damage);
            _sound.Play(SoundId.Explosion);
            _vibration.Play(VibrationId.Heavy);
            Track("boss_slam", ("damage", damage), ("attack", _attack.ToString().ToLowerInvariant()));
        }

        private void ClearShots()
        {
            for (int i = _shots.Count - 1; i >= 0; i--) _shots[i].Burst();
            _shots.Clear();
        }

        private void EndAttack()
        {
            StopWindUp();
            if (!_attacking) return;

            _attacking = false;
            _charging = false;
            Owner.WeakSpot.Alert = false;
            _cooldown = BossConstants.Pauses[_phase] + (FirstOfTheGame ? BossConstants.TutorialPause : 0f);
            _boss.ReportSlamEnd();
        }

        private void StopWindUp()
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
            Tint(PhaseLooks[_phase]);
        }

        private void Blast(Vector3 place) => _pools.Spawn<PooledFx>(PoolKeys.BlastFx, place, Quaternion.identity);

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
