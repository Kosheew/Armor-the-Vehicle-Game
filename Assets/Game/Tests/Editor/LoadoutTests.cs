using System;
using System.Collections.Generic;
using System.Linq;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using NUnit.Framework;
using UnityEditor;

namespace ArmorRush.Tests
{
    /// <summary>Buying and putting on weapons, cars and looks, with the shipped LoadoutConfig.</summary>
    [Category("ShippedData")]
    public class LoadoutTests
    {
        private MetaWorld _world;
        private LoadoutConfig _config;
        private LoadoutService _loadout;

        [SetUp]
        public void SetUp()
        {
            _config = AssetDatabase.LoadAssetAtPath<LoadoutConfig>("Assets/Game/Resources/Configs/LoadoutConfig.asset");
            _world = new MetaWorld(20);
            Load();
        }

        [TearDown]
        public void TearDown() => _world.Dispose();

        private void Load() => _loadout = new LoadoutService(_world.Save, _world.Progress, _config);

        [Test]
        public void NewPlayer_WearsTheFreeItems()
        {
            foreach (LoadoutKind kind in Enum.GetValues(typeof(LoadoutKind)))
            {
                var first = _config.Items(kind)[0];
                Assert.AreSame(first, _loadout.Current(kind));
                Assert.IsTrue(_loadout.IsOwned(kind, first));
                Assert.AreEqual(0, first.cost);
            }
        }

        [Test]
        public void Buy_TakesTheCoinsOnce_AndSurvivesARestart()
        {
            var shotgun = _config.weapons[1];
            _world.Progress.AddCoins(shotgun.cost + 10);
            int coins = _world.Progress.Coins;

            Assert.IsTrue(_loadout.CanBuyGear);
            Assert.IsTrue(_loadout.TryBuy(LoadoutKind.Weapon, shotgun));
            Assert.IsFalse(_loadout.TryBuy(LoadoutKind.Weapon, shotgun));
            Assert.AreEqual(coins - shotgun.cost, _world.Progress.Coins);

            _world.Restart();
            Load();
            Assert.AreSame(shotgun, _loadout.Weapon);
            Assert.AreEqual(coins - shotgun.cost, _world.Progress.Coins);
        }

        [Test]
        public void Buy_FailsWhenPoorOrLocked_AndChangesNothing()
        {
            var truck = _config.cars[2];
            Assert.IsFalse(_loadout.TryBuy(LoadoutKind.Car, truck), "no coins");

            _world.Save.Data.level = truck.unlockLevel - 1;
            _world.Progress.AddCoins(truck.cost);
            Assert.IsFalse(_loadout.TryBuy(LoadoutKind.Car, truck), "locked");
            Assert.AreSame(_config.cars[0], _loadout.Car);
            Assert.IsFalse(_loadout.IsOwned(LoadoutKind.Car, truck));
        }

        [Test]
        public void Choose_OnlyWhatIsOwned()
        {
            var paint = _config.paints[3];
            Assert.IsFalse(_loadout.TryChoose(LoadoutKind.Paint, paint));
            Assert.IsTrue(_loadout.Grant(LoadoutKind.Paint, paint));
            Assert.IsFalse(_loadout.Grant(LoadoutKind.Paint, paint));
            Assert.IsTrue(_loadout.TryChoose(LoadoutKind.Paint, paint));
            Assert.AreSame(paint, _loadout.Paint);
        }

        [Test]
        public void EveryCar_KeepsItsOwnUpgrades_ButSharesTheCoinBonus()
        {
            var progress = _world.Progress;
            progress.AddCoins(100_000);
            progress.TryUpgrade(UpgradeType.Damage);
            progress.TryUpgrade(UpgradeType.CoinBonus);
            int firstCost = progress.GetUpgradeCost(UpgradeType.Armor);

            Assert.IsTrue(_loadout.TryBuy(LoadoutKind.Car, _config.cars[1]));
            Assert.AreEqual(0, progress.GetUpgradeLevel(UpgradeType.Damage));
            Assert.AreEqual(1, progress.GetUpgradeLevel(UpgradeType.CoinBonus));
            Assert.AreEqual(firstCost * 1.5f, progress.GetUpgradeCost(UpgradeType.Armor), 1f);
            progress.TryUpgrade(UpgradeType.Armor);

            _loadout.TryChoose(LoadoutKind.Car, _config.cars[0]);
            Assert.AreEqual(1, progress.GetUpgradeLevel(UpgradeType.Damage));
            Assert.AreEqual(0, progress.GetUpgradeLevel(UpgradeType.Armor));
        }

        [Test]
        public void Modifiers_CarryTheCarAndTheWeapon()
        {
            _world.Progress.AddCoins(100_000);
            _loadout.TryBuy(LoadoutKind.Car, _config.cars[2]);
            _loadout.TryBuy(LoadoutKind.Weapon, _config.weapons[2]);
            var plain = _world.Progress.BuildModifiers(20);
            var run = _loadout.BuildModifiers(20);

            Assert.AreEqual(plain.CarHealth * _config.cars[2].armor, run.CarHealth, 0.001f);
            Assert.AreEqual(plain.Damage * _config.cars[2].damage, run.Damage, 0.001f);
            Assert.AreEqual(WeaponKind.Rocket, run.Weapon.kind);
        }

        [Test]
        public void ShippedItems_HaveUniqueIdsAndPictures()
        {
            var all = new List<LoadoutItem>();
            foreach (LoadoutKind kind in Enum.GetValues(typeof(LoadoutKind))) all.AddRange(_config.Items(kind));

            Assert.AreEqual(all.Count, all.Select(item => item.id).Distinct().Count());
            foreach (var item in _config.weapons.Cast<LoadoutItem>().Concat(_config.cars)) Assert.IsNotNull(item.icon, item.id);
        }

        [Test]
        public void WeaponPerk_IsOfferedOnlyWithItsWeapon()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PerkCatalog>("Assets/Game/Resources/Configs/PerkCatalog.asset");
            foreach (var weapon in _config.weapons)
            {
                var run = new RunModifiers { Level = 40, Weapon = weapon };
                var perks = new PerkService(catalog, run, new FakeMaxHealth());
                perks.StartRun();
                for (int i = 0; i < 200; i++)
                {
                    foreach (var perk in perks.Offer(3))
                    {
                        Assert.That(perk.Weapon, Is.EqualTo(WeaponKind.Any).Or.EqualTo(weapon.kind), perk.name);
                    }
                }
            }
        }
    }
}
