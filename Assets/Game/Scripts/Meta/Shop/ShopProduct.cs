using System;

namespace ArmorRush.Meta
{
    [Serializable]
    public class ShopProduct
    {
        /// <summary>The id in the store.</summary>
        public string id;
        public ShopProductKind kind;
        // shortcut: a fixed dollar label, take the localized price from the store once a real IStore is bound.
        public string price;
        public string title;
        public string ribbon;
        public Reward reward;
    }
}
