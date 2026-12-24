using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>Stands far behind and screams: every zombie around it runs faster until it is shot.</summary>
    public class ScreamerBehaviour : EnemyAbility
    {
        private const float HoldDistance = 36f;
        private const float Radius = 26f;
        private const float RushFactor = 1.3f;
        private const float Interval = 0.6f;

        private static readonly Color Scream = new Color(1f, 0.45f, 1f, 1f);

        private IPoolService _pools;
        private ISoundService _sound;
        private float _timer;
        private bool _holding;

        public override EnemyBehavior Behavior => EnemyBehavior.Screamer;

        [Inject]
        public void Construct(IPoolService pools, ISoundService sound)
        {
            _pools = pools;
            _sound = sound;
        }

        public override void Begin()
        {
            _timer = 0f;
            _holding = false;
        }

        public override bool Holds(float sqrDistance)
        {
            if (!_holding && sqrDistance <= HoldDistance * HoldDistance) _holding = true;
            return _holding;
        }

        public override void Tick()
        {
            _timer -= Time.deltaTime;
            Tint(Color.Lerp(Scream, Color.white, Mathf.Clamp01(1f - _timer / Interval)));
            if (_timer > 0f) return;

            _timer = Interval;
            // The interval of the sound itself keeps it from repeating with every pulse.
            if (_holding) _sound.Play(SoundId.Scream);
            var active = _pools.GetActive(PoolKeys.Enemy);
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = (Enemy)active[i];
                if (enemy == Owner || enemy.IsBoss) continue;
                if ((enemy.transform.position - transform.position).sqrMagnitude > Radius * Radius) continue;

                // A little longer than the interval, so the boost does not blink.
                enemy.Rush(RushFactor, Interval * 1.5f);
            }
        }
    }
}
