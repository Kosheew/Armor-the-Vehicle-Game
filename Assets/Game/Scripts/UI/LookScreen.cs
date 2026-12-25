using System;
using ArmorRush.Gameplay;
using ArmorRush.Meta;
using ArmorRush.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>Weapons, cars, paints and trails. A tapped item is tried on the real car above the panel.</summary>
    public class LookScreen : UIView
    {
        private static readonly Color TooExpensive = new Color(1f, 0.353f, 0.412f, 1f);

        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] tabs;
        [SerializeField] private Sprite tabIdle;
        [SerializeField] private Sprite tabActive;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private LookTile[] tiles;
        [SerializeField] private Sprite swatch;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private GameObject actionCoin;
        [SerializeField] private Sprite lockedSprite;
        [SerializeField] private Sprite chosenSprite;
        [SerializeField] private Material lockedStyle;
        [SerializeField] private Material chosenStyle;

        private LoadoutService _loadout;
        private ProgressService _progress;
        private CarKit _kit;
        private ISoundService _sound;
        private IVibrationService _vibration;
        private Material _actionStyle;
        private LoadoutKind _kind;
        private LoadoutItem _selected;

        /// <summary>Something else is put on than when the screen was opened.</summary>
        public bool Changed { get; private set; }

        public void Bind(LoadoutService loadout, ProgressService progress, CarKit kit, ISoundService sound,
            IVibrationService vibration, Action close)
        {
            _loadout = loadout;
            _progress = progress;
            _kit = kit;
            _sound = sound;
            _vibration = vibration;
            _actionStyle = actionText.fontSharedMaterial;
            closeButton.onClick.AddListener(() => close());
            actionButton.onClick.AddListener(Act);
            foreach (var tile in tiles) tile.Bind(Select);
            for (int i = 0; i < tabs.Length; i++)
            {
                var kind = (LoadoutKind)i;
                tabs[i].onClick.AddListener(() => ShowKind(kind));
            }
        }

        public void Open()
        {
            Changed = false;
            Show();
            ShowKind(LoadoutKind.Weapon);
        }

        private void ShowKind(LoadoutKind kind)
        {
            _kind = kind;
            for (int i = 0; i < tabs.Length; i++) tabs[i].image.sprite = i == (int)kind ? tabActive : tabIdle;

            Select(_loadout.Current(kind));

            var items = _loadout.Config.Items(kind);
            int index = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == _selected) index = i;
            }

            // The new row has to get its width before it can be scrolled.
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement();
            scroll.horizontalNormalizedPosition = items.Count > 1 ? index / (items.Count - 1f) : 0f;
        }

        private void Select(LoadoutItem item)
        {
            _selected = item;
            string weapon = _kind == LoadoutKind.Weapon ? item.id : _loadout.Weapon.id;
            string car = _kind == LoadoutKind.Car ? item.id : _loadout.Car.id;
            var paint = _kind == LoadoutKind.Paint ? ((PaintItem)item).material : _loadout.Paint.material;
            _kit.TryOn(weapon, car, paint);
            Refresh();
        }

        private void Act()
        {
            if (_loadout.IsOwned(_kind, _selected))
            {
                if (!_loadout.TryChoose(_kind, _selected)) return;

                _sound.Play(SoundId.Click);
            }
            else
            {
                if (!_loadout.TryBuy(_kind, _selected))
                {
                    _sound.Play(SoundId.Denied);
                    return;
                }

                _sound.Play(SoundId.NewPart);
                _vibration.Play(VibrationId.Upgrade);
            }

            Changed = true;
            Refresh();
        }

        private void Refresh()
        {
            coinsText.text = UIText.Number(_progress.Coins);

            var current = _loadout.Current(_kind);
            var items = _loadout.Config.Items(_kind);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (i >= items.Count)
                {
                    tiles[i].gameObject.SetActive(false);
                    continue;
                }

                var item = items[i];
                tiles[i].Show(item, item.icon != null ? item.icon : swatch, ColorOf(item), item == _selected,
                    item == current, !_loadout.IsOwned(_kind, item) && !_loadout.IsUnlocked(item));
            }

            nameText.text = _selected.title;
            infoText.text = _selected.text;
            RefreshAction(_selected == current);
        }

        private void RefreshAction(bool chosen)
        {
            bool owned = _loadout.IsOwned(_kind, _selected);
            bool unlocked = owned || _loadout.IsUnlocked(_selected);
            bool affordable = owned || _progress.Coins >= _selected.cost;

            actionText.text = chosen ? "CHOSEN" : owned ? "PUT ON" : !unlocked ? $"LEVEL {_selected.unlockLevel}" :
                UIText.Number(_selected.cost);
            actionText.color = unlocked && !affordable ? TooExpensive : Color.white;
            actionText.fontSharedMaterial = chosen ? chosenStyle : unlocked && affordable ? _actionStyle : lockedStyle;
            actionCoin.SetActive(!owned && unlocked);
            actionButton.interactable = !chosen && unlocked && affordable;
            actionButton.spriteState = new SpriteState { disabledSprite = chosen ? chosenSprite : lockedSprite };
        }

        private static Color ColorOf(LoadoutItem item)
        {
            if (item.icon != null) return Color.white;
            if (item is PaintItem paint) return paint.color;
            return item is TrailItem trail ? trail.tail : Color.white;
        }
    }
}
