using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// Carries a shield in front: bullets are lost on it until it breaks. Piercing rounds go through it, and blasts
    /// (which hurt the body directly) go around it.
    /// </summary>
    public class ArmoredBehaviour : EnemyAbility
    {
        private const float ShieldShare = 0.6f;
        private const float PunchFade = 8f;

        [SerializeField] private Transform shield;

        private IPoolService _pools;
        private ISoundService _sound;
        private Vector3 _scale;
        private float _left;
        private float _punch;

        public override EnemyBehavior Behavior => EnemyBehavior.Armored;

        [Inject]
        public void Construct(IPoolService pools, ISoundService sound)
        {
            _pools = pools;
            _sound = sound;
            _scale = shield.localScale;
            shield.gameObject.SetActive(false);
        }

        public override void Begin()
        {
            _left = 1f;
            _punch = 0f;
            shield.localScale = _scale;
            shield.gameObject.SetActive(true);
        }

        public override void End()
        {
            shield.gameObject.SetActive(false);
            base.End();
        }

        public override void Tick()
        {
            if (_punch <= 0f) return;

            _punch = Mathf.Max(0f, _punch - Time.deltaTime * PunchFade);
            shield.localScale = _scale * (1f + 0.18f * _punch);
        }

        // The shield is kept as a share, because the health of the level is set only after Begin.
        public override int Absorb(int damage, bool piercing, bool weak)
        {
            if (piercing || _left <= 0f) return damage;

            _left -= damage / (Owner.HealthMax * ShieldShare);
            _punch = 1f;
            _sound.Play(SoundId.ShieldHit);
            if (_left <= 0f)
            {
                _pools.Spawn<PooledFx>(PoolKeys.ShieldFx, shield.position, Quaternion.identity);
                shield.gameObject.SetActive(false);
            }

            return 0;
        }
    }
}
