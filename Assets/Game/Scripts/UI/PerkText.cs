using ArmorRush.Gameplay;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>What one stack of a perk does, in a few words for the choice cards.</summary>
    public static class PerkText
    {
        public static string Effect(PerkStat stat, float value)
        {
            switch (stat)
            {
                case PerkStat.FireRate: return $"+{Percent(value - 1f)}% fire rate";
                case PerkStat.Damage: return $"+{Percent(value - 1f)}% damage";
                case PerkStat.CarHealth: return $"+{Percent(value - 1f)}% armor";
                case PerkStat.EnemySpeed: return $"Zombies {Percent(1f - value)}% slower";
                case PerkStat.RegenPerSecond: return $"+{Percent(value)}% HP per sec";
                case PerkStat.CritChance: return $"+{Percent(value)}% crit";
                case PerkStat.SplashChance: return $"+{Percent(value)}% blast";
                case PerkStat.BurnDps: return $"+{Percent(value)}% burn";
                case PerkStat.Pierce: return $"+{Mathf.RoundToInt(value)} pierce";
                case PerkStat.ExtraBullets: return $"+{Mathf.RoundToInt(value)} bullet";
                case PerkStat.SpinUp: return $"Hold aim: +{Percent(value)}% rate";
                case PerkStat.Ricochet: return $"+{Mathf.RoundToInt(value)} jump";
                case PerkStat.PointBlank: return $"Up close: +{Percent(value)}%";
                case PerkStat.ExtraPellets: return $"+{Mathf.RoundToInt(value)} pellets";
                case PerkStat.BlastRadius: return $"+{Percent(value - 1f)}% blast size";
                case PerkStat.Cluster: return $"+{Mathf.RoundToInt(value)} splinters";
                default: return "";
            }
        }

        private static int Percent(float share) => Mathf.RoundToInt(share * 100f);
    }
}
