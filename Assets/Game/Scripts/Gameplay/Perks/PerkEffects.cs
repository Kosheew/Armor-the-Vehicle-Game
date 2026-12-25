using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// How one stack of a perk changes <see cref="RunModifiers"/>. Multipliers compound per stack
    /// (3 x Rapid Fire = 1.2^3), additive stats simply add up.
    /// </summary>
    public static class PerkEffects
    {
        public static void ApplyStack(RunModifiers run, PerkConfig perk)
        {
            float value = perk.ValuePerStack;

            switch (perk.Stat)
            {
                case PerkStat.FireRate: run.FireRate *= value; break;
                case PerkStat.Damage: run.Damage *= value; break;
                case PerkStat.CarHealth: run.CarHealth *= value; break;
                case PerkStat.EnemySpeed: run.EnemySpeed *= value; break;
                case PerkStat.BlastRadius: run.BlastRadius *= value; break;
                case PerkStat.SpinUp: run.SpinUp += value; break;
                case PerkStat.PointBlank: run.PointBlank += value; break;
                case PerkStat.Ricochet: run.Ricochet += Mathf.RoundToInt(value); break;
                case PerkStat.ExtraPellets: run.ExtraPellets += Mathf.RoundToInt(value); break;
                case PerkStat.Cluster: run.Cluster += Mathf.RoundToInt(value); break;
                case PerkStat.RegenPerSecond: run.RegenPerSecond += value; break;
                case PerkStat.BurnDps: run.BurnDps += value; break;
                case PerkStat.Pierce: run.Pierce += Mathf.RoundToInt(value); break;
                case PerkStat.ExtraBullets: run.ExtraBullets += Mathf.RoundToInt(value); break;
                case PerkStat.CritChance: run.CritChance = Mathf.Min(1f, run.CritChance + value); break;
                case PerkStat.SplashChance: run.SplashChance = Mathf.Min(1f, run.SplashChance + value); break;
                default: Debug.LogError($"[Perks] {perk.Id}: stat {perk.Stat} has no effect"); break;
            }
        }
    }
}
