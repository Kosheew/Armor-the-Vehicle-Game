using System;
using ArmorRush.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One weapon, car, paint or trail in the row of the loadout screen.</summary>
    public class LookTile : MonoBehaviour
    {
        private static readonly Color Dimmed = new Color(0.45f, 0.45f, 0.5f, 1f);

        [SerializeField] private Image frame;
        [SerializeField] private Image picture;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject checkIcon;
        [SerializeField] private Button button;
        [SerializeField] private Sprite idleFrame;
        [SerializeField] private Sprite selectedFrame;

        private LoadoutItem _item;

        public void Bind(Action<LoadoutItem> tapped) => button.onClick.AddListener(() => tapped(_item));

        /// <summary>Without a sprite the tile is a colour swatch.</summary>
        public void Show(LoadoutItem item, Sprite sprite, Color color, bool selected, bool chosen, bool locked)
        {
            _item = item;
            gameObject.SetActive(true);
            picture.sprite = sprite;
            picture.color = locked ? color * Dimmed : color;
            frame.sprite = selected ? selectedFrame : idleFrame;
            lockIcon.SetActive(locked);
            checkIcon.SetActive(chosen);
        }
    }
}
