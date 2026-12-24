using System.Linq;
using ArmorRush.Gameplay;
using NUnit.Framework;
using UnityEditor;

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
        public void EveryBoss_HasTwoAttacks_AndTheyTakeTurns()
        {
            foreach (var boss in BossRoster.All)
            {
                Assert.AreNotEqual(boss.Attack(0), boss.Attack(1), boss.Kind);
                Assert.AreEqual(boss.Attack(0), boss.Attack(2), boss.Kind);
            }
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

        [Test, Category("ShippedData")]
        public void EveryKind_HasItsOwnLookAndCorpse()
        {
            var skin = AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Game/Prefabs/Enemy.prefab").GetComponent<EnemySkin>();
            var serialized = new SerializedObject(skin);
            int kinds = Settings().KindCount;
            Assert.AreEqual(kinds, serialized.FindProperty("variants").arraySize);
            Assert.AreEqual(kinds, serialized.FindProperty("corpses").arraySize);
        }
    }
}
