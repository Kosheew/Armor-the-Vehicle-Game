using ArmorRush.Services;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>Slow and tough; when shot dead, small ones jump out of it.</summary>
    public class SwarmMotherBehaviour : EnemyAbility
    {
        private const string Child = "Swarmling";
        private const int Children = 4;

        private ISoundService _sound;

        public override EnemyBehavior Behavior => EnemyBehavior.SwarmMother;

        [Inject]
        public void Construct(ISoundService sound) => _sound = sound;

        public override void Killed()
        {
            _sound.Play(SoundId.SwarmBurst);
            Vector3 center = transform.position;
            for (int i = 0; i < Children; i++)
            {
                float side = i - (Children - 1) * 0.5f;
                Owner.Call(Child, center + new Vector3(side * 1.6f, 0f, i % 2 * 2f));
            }
        }
    }
}
