using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The special behaviour of one zombie kind, kept off <see cref="Enemy"/>. The enemy drives it: it picks the
    /// ability that matches its kind and forwards the few moments it cares about.
    /// </summary>
    public abstract class EnemyAbility : MonoBehaviour
    {
        protected Enemy Owner { get; private set; }

        public abstract EnemyBehavior Behavior { get; }

        public void Bind(Enemy owner)
        {
            Owner = owner;
        }

        /// <summary>The enemy has just turned into this kind.</summary>
        public virtual void Begin() { }

        /// <summary>The enemy turns into another kind.</summary>
        public virtual void End() => Tint(Color.white);

        public virtual void Tick() { }

        /// <summary>True when the zombie should stand still at this squared distance from the car.</summary>
        public virtual bool Holds(float sqrDistance) => false;

        /// <summary>True when the ability moves the zombie itself, with this velocity.</summary>
        public virtual bool Drives(Vector3 toCar, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            return false;
        }

        /// <summary>A bullet is about to hurt, maybe at the weak spot; returns the damage that gets through.</summary>
        public virtual int Absorb(int damage, bool piercing, bool weak) => damage;

        /// <summary>The last word on any damage, fire and blasts too: returns how much of it the zombie can lose now.</summary>
        public virtual int Limit(int damage) => damage;

        /// <summary>Shot dead.</summary>
        public virtual void Killed() { }

        /// <summary>Hurt but alive; the damage just taken.</summary>
        public virtual void Damaged(int damage) { }

        /// <summary>False for a zombie that must not hurt the car and vanish on contact.</summary>
        public virtual bool HurtsOnTouch => true;

        /// <summary>True for a zombie that must stay on the road however far it is from the car.</summary>
        public virtual bool Persistent => false;

        /// <summary>True for a zombie the frost perk does not slow.</summary>
        public virtual bool IgnoresFrost => false;

        /// <summary>Ran into the car; the contact damage has been dealt.</summary>
        public virtual void Touched() { }

        protected void Tint(Color color) => Owner.Tint(color);
    }
}
