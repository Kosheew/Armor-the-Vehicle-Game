using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>An entry of the menu: a picture with a name or a timer, a badge, and a locked look until its level.</summary>
    public class HubButton : MonoBehaviour
    {
        private static readonly Color LockedTint = new Color(0.42f, 0.42f, 0.5f, 1f);

        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private Image icon;
        [SerializeField] private GameObject lockIcon;

        private Action _tap;
        private Action<int> _lockedTap;
        private string _name;
        private int _lockedUntil;

        /// <summary>The locked tap gets the level that opens the entry.</summary>
        public void Bind(Action tap, Action<int> lockedTap)
        {
            _tap = tap;
            _lockedTap = lockedTap;
            _name = label.text;
            button.onClick.AddListener(Tap);
        }

        public void SetShown(bool shown) => gameObject.SetActive(shown);

        /// <summary>Locked until the level is reached; the ready count goes to the badge.</summary>
        public void Show(int level, int unlockLevel, int ready)
        {
            _lockedUntil = level >= unlockLevel ? 0 : unlockLevel;
            bool locked = _lockedUntil > 0;
            icon.color = locked ? LockedTint : Color.white;
            lockIcon.SetActive(locked);
            label.text = locked ? $"LEVEL {unlockLevel}" : _name;
            ShowBadge(locked || ready <= 0 ? null : ready.ToString());
        }

        /// <summary>Null hides the badge.</summary>
        public void ShowBadge(string text)
        {
            if (badge == null) return;

            badge.SetActive(text != null);
            if (text != null) badgeText.text = text;
        }

        public void ShowLabel(string text) => label.text = text;

        private void Tap()
        {
            if (_lockedUntil > 0) _lockedTap(_lockedUntil);
            else _tap();
        }
    }
}
