using System.Collections.Generic;
using UnityEngine;

namespace ArmorRush.Services
{
    /// <summary>
    /// GameObject pools described by PoolsConfiguration. Spawn and Despawn do not allocate once a pool is warm
    /// (no Zenject MemoryPool: its asserts allocate on every despawn).
    /// </summary>
    public interface IPoolService
    {
        bool HasPool(string key);

        /// <summary>An active instance; <see cref="IPooledObject.OnSpawned"/> has been called on it.</summary>
        T Spawn<T>(string key, Vector3 position, Quaternion rotation) where T : Component;

        /// <summary>Back to its pool. Something that never came from a pool is destroyed.</summary>
        void Despawn(Component instance);

        /// <summary>Live list owned by the pool: walk it backwards when despawning from it.</summary>
        IReadOnlyList<Component> GetActive(string key);

        void CreatePool(string key, Component prefab, int initialSize);
    }

    /// <summary>Optional on any component of a pooled prefab: reset state on spawn, let go of things on despawn.</summary>
    public interface IPooledObject
    {
        void OnSpawned();
        void OnDespawned();
    }

    /// <summary>Pool keys used in code; each equals a PoolEntry name in PoolsConfiguration.</summary>
    public static class PoolKeys
    {
        public const string Enemy = "Enemy";
        public const string Bullet = "Bullet";
        public const string Pellet = "Pellet";
        public const string Rocket = "Rocket";
        public const string HitFx = "HitFx";
        public const string DeathFx = "DeathFx";
        public const string MuzzleFx = "MuzzleFx";
        public const string BlastFx = "BlastFx";
        public const string SpitProjectile = "SpitProjectile";
        public const string SlamZone = "SlamZone";
        public const string ThrownBarrel = "ThrownBarrel";
        public const string BossSpit = "BossSpit";
        public const string LootFx = "LootFx";
        public const string ShieldFx = "ShieldFx";
        public const string RoadBarrel = "RoadBarrel";
        public const string RoadFire = "RoadFire";
        public const string SteamFx = "SteamFx";
        public const string PerkGate = "PerkGate";
        public const string Corpse = "Corpse";
    }
}
