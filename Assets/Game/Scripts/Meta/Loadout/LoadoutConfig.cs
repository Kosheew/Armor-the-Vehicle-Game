using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArmorRush.Meta
{
    /// <summary>Weapons, cars, paints and trails. The first of every kind is free and is put on from the start.</summary>
    [CreateAssetMenu(fileName = "LoadoutConfig", menuName = "Settings/LoadoutConfig")]
    public class LoadoutConfig : ScriptableObject
    {
        public WeaponItem[] weapons = Array.Empty<WeaponItem>();
        public CarItem[] cars = Array.Empty<CarItem>();
        public PaintItem[] paints = Array.Empty<PaintItem>();
        public TrailItem[] trails = Array.Empty<TrailItem>();

        public IReadOnlyList<LoadoutItem> Items(LoadoutKind kind)
        {
            switch (kind)
            {
                case LoadoutKind.Weapon: return weapons;
                case LoadoutKind.Car: return cars;
                case LoadoutKind.Paint: return paints;
                default: return trails;
            }
        }
    }
}
