using System;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>How the turret shoots. The multipliers are over the machine gun.</summary>
    [Serializable]
    public class WeaponItem : LoadoutItem
    {
        public WeaponKind kind = WeaponKind.MachineGun;
        [Tooltip("Pool key of what flies out of the barrel")]
        public string bullet = PoolKeys.Bullet;
        public SoundId sound = SoundId.Shot;
        public float cooldown = 1f;
        public float damage = 1f;
        public float speed = 1f;
        [Min(1)] public int pellets = 1;
        [Tooltip("Whole angle the pellets are spread over, degrees")]
        public float spread;
        [Tooltip("Metres; 0 = as far as the bullet settings let it")]
        public float range;
        [Tooltip("Every hit hurts everybody this near, 0 = nobody")]
        public float blastRadius;
        [Tooltip("How many machine gun hits one hit is worth on gates, barrels and fires")]
        [Min(1)] public int hits = 1;
        [Tooltip("Kick of the barrel and of the camera, 1 = machine gun")]
        public float kick = 1f;
    }
}
