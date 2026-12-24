using ArmorRush.Gameplay;
using ArmorRush.Services;

namespace ArmorRush.Meta
{
    /// <summary>What is owned and what is put on: the weapon, the car, its paint and the bullet trail.</summary>
    public class LoadoutService
    {
        private readonly SaveService _save;
        private readonly ProgressService _progress;

        public LoadoutService(SaveService save, ProgressService progress, LoadoutConfig config)
        {
            _save = save;
            _progress = progress;
            Config = config;
        }

        public LoadoutConfig Config { get; }

        public WeaponItem Weapon => (WeaponItem)Current(LoadoutKind.Weapon);
        public CarItem Car => (CarItem)Current(LoadoutKind.Car);
        public PaintItem Paint => (PaintItem)Current(LoadoutKind.Paint);
        public TrailItem Trail => (TrailItem)Current(LoadoutKind.Trail);

        /// <summary>The chosen item; an unknown id (a save of a newer build) falls back to the free one.</summary>
        public LoadoutItem Current(LoadoutKind kind)
        {
            var items = Config.Items(kind);
            string id = ChosenId(kind);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].id == id) return items[i];
            }

            return items[0];
        }

        public bool IsOwned(LoadoutKind kind, LoadoutItem item) =>
            item == Config.Items(kind)[0] || _save.Data.ownedItems.Contains(item.id);

        public bool IsUnlocked(LoadoutItem item) => _progress.Level >= item.unlockLevel;

        /// <summary>A weapon or a car waits that the player can pay for; the looks do not call for attention.</summary>
        public bool CanBuyGear => CanBuyAny(LoadoutKind.Weapon) || CanBuyAny(LoadoutKind.Car);

        private bool CanBuyAny(LoadoutKind kind)
        {
            var items = Config.Items(kind);
            for (int i = 0; i < items.Count; i++)
            {
                if (!IsOwned(kind, items[i]) && IsUnlocked(items[i]) && _progress.Coins >= items[i].cost) return true;
            }

            return false;
        }

        /// <summary>Pays, owns and puts it on. False when it is locked, owned already or too expensive.</summary>
        public bool TryBuy(LoadoutKind kind, LoadoutItem item)
        {
            if (IsOwned(kind, item) || !IsUnlocked(item) || _progress.Coins < item.cost) return false;

            // Owned before the coins go: the spend saves both at once.
            _save.Data.ownedItems.Add(item.id);
            Put(kind, item);
            return _progress.TrySpend(item.cost);
        }

        /// <summary>Gives an item for free, for example as a prize. False when it is owned already.</summary>
        public bool Grant(LoadoutKind kind, LoadoutItem item)
        {
            if (IsOwned(kind, item)) return false;

            _save.Data.ownedItems.Add(item.id);
            _save.Save();
            return true;
        }

        public bool TryChoose(LoadoutKind kind, LoadoutItem item)
        {
            if (!IsOwned(kind, item)) return false;

            Put(kind, item);
            _save.Save();
            return true;
        }

        /// <summary>The modifiers of a run on this level: upgrades of the chosen car, its passives and the weapon.</summary>
        public RunModifiers BuildModifiers(int level)
        {
            var run = _progress.BuildModifiers(level);
            var car = Car;
            run.CarHealth *= car.armor;
            run.Damage *= car.damage;
            run.FireRate *= car.fireRate;
            run.BossDamage = car.bossDamage;
            run.Weapon = Weapon;
            run.Trail = Trail;
            return run;
        }

        private string ChosenId(LoadoutKind kind)
        {
            switch (kind)
            {
                case LoadoutKind.Weapon: return _save.Data.weapon;
                case LoadoutKind.Car: return _save.Data.car;
                case LoadoutKind.Paint: return _save.Data.paint;
                default: return _save.Data.trail;
            }
        }

        private void Put(LoadoutKind kind, LoadoutItem item)
        {
            switch (kind)
            {
                case LoadoutKind.Weapon: _save.Data.weapon = item.id; break;
                case LoadoutKind.Car: PutCar(item); break;
                case LoadoutKind.Paint: _save.Data.paint = item.id; break;
                default: _save.Data.trail = item.id; break;
            }
        }

        // The first car keeps its levels in the old fields of the save; the others get an entry of their own.
        private void PutCar(LoadoutItem item)
        {
            _save.Data.car = item.id;
            if (item == Config.cars[0] || _save.Data.FindCar(item.id) != null) return;

            _save.Data.cars.Add(new CarUpgrades { id = item.id });
        }
    }
}
