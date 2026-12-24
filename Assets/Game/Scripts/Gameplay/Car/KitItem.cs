using System;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>The parts that show while the item with this id is put on.</summary>
    [Serializable]
    public class KitItem
    {
        public string id;
        public GameObject root;
    }
}
