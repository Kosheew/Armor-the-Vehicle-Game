using System.Linq;
using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.Tests
{
    public class BossRosterTests
    {
        private static EnemySettings Settings() =>
            AssetDatabase.LoadAssetAtPath<EnemySettings>("Assets/Game/Configs/Gameplay/Enemy Settings.asset");

        [Test]
        public void ThreeBossLevelsInARow_HaveThreeDifferentBosses()
        {
            Assert.AreEqual(3, new[] { 5, 10, 15 }.Select(level => BossRoster.For(level).Kind).Distinct().Count());
            Assert.AreSame(BossRoster.For(5), BossRoster.For(20));
        }

        [Test]
        public void EveryBoss_OpensWithItsOwnAttack()
        {
            Assert.AreEqual(3, BossRoster.All.Select(boss => boss.Attack(0, 0)).Distinct().Count());
        }

        [Test]
        public void EveryBoss_GetsANewAttackAfterTheFirstPhase_AndAttacksTakeTurns()
        {
            foreach (var boss in BossRoster.All)
            {
                var first = Attacks(boss, 0);
                for (int phase = 1; phase < BossPhases.Count; phase++)
                {
                    var attacks = Attacks(boss, phase);
                    Assert.Greater(attacks.Except(first).Count(), 0, $"{boss.Kind}, phase {phase}");
                    CollectionAssert.IsSubsetOf(first, attacks, $"{boss.Kind}, phase {phase} keeps its main attack");
                }
            }
        }

        private static BossAttack[] Attacks(BossProfile boss, int phase) =>
            Enumerable.Range(0, 6).Select(turn => boss.Attack(phase, turn)).Distinct().ToArray();

        [Test]
        public void EveryBoss_HasAWeakSpotThatMoves()
        {
            foreach (var boss in BossRoster.All) Assert.Greater(boss.WeakPoints.Length, 1, boss.Kind);
        }

        [Test, Category("ShippedData")]
        public void EveryBossAndItsHelpers_AreInTheEnemySettings()
        {
            var settings = Settings();
            foreach (var boss in BossRoster.All)
            {
                int kind = settings.FindKind(boss.Kind);
                Assert.GreaterOrEqual(kind, 0, boss.Kind);
                Assert.AreEqual(EnemyBehavior.Boss, settings.GetKind(kind).behavior);
                Assert.GreaterOrEqual(settings.FindKind(boss.Helpers), 0, boss.Helpers);
            }
        }

        [Test]
        public void EveryProjectile_LeavesTheLineOfFireAtTheBoss()
        {
            float narrowest = BossConstants.FanInner * Mathf.Min(BossConstants.ThrowSide, BossConstants.VolleySide);
            Assert.Greater(narrowest, BossProjectile.ClearOfFire);
            // The boss at the edge of its walk: what goes to the same side is held back by the edge of the screen.
            Assert.Greater(BossConstants.ShotReach - BossConstants.StrafeReach * 0.5f, BossProjectile.ClearOfFire);
        }

        [Test, Category("ShippedData")]
        public void EveryKind_HasItsOwnLookAndCorpse()
        {
            var skin = AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Game/Prefabs/Enemy.prefab").GetComponent<EnemySkin>();
            var serialized = new SerializedObject(skin);
            var settings = Settings();
            var looks = serialized.FindProperty("variants");
            var corpses = serialized.FindProperty("corpses");
            Assert.AreEqual(settings.KindCount, looks.arraySize);
            Assert.AreEqual(settings.KindCount, corpses.arraySize);
            for (int i = 0; i < settings.KindCount; i++)
            {
                string look = settings.GetKind(i).name switch
                {
                    "Boss" => "Butcher",
                    "Boss Plague" => "PlagueQueen",
                    "Boss Iron" => "IronJaw",
                    var name => name
                };
                Assert.AreEqual(look, looks.GetArrayElementAtIndex(i).objectReferenceValue.name);
                Assert.AreEqual(look + "Corpse", corpses.GetArrayElementAtIndex(i).objectReferenceValue.name);
            }
        }
    }
}
