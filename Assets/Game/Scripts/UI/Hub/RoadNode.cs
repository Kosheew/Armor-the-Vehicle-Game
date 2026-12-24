using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One level on the road map: passed with its stars, the current one or still locked.</summary>
    public class RoadNode : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image plate;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private GameObject starsRow;
        [SerializeField] private Image[] stars;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private RectTransform carSpot;
        [SerializeField] private Sprite passed;
        [SerializeField] private Sprite current;
        [SerializeField] private Sprite locked;

        private static readonly Color Unearned = new Color(1f, 1f, 1f, 0.3f);

        /// <summary>Where the car stands when this level is the next one.</summary>
        public RectTransform CarSpot => carSpot;

        public void Bind(Action tap) => button.onClick.AddListener(() => tap());

        public void Show(int level, int currentLevel, int earned)
        {
            bool done = level < currentLevel;
            bool closed = level > currentLevel;
            levelText.text = level.ToString();
            plate.sprite = done ? passed : closed ? locked : current;
            starsRow.SetActive(done);
            for (int i = 0; i < stars.Length; i++) stars[i].color = i < earned ? Color.white : Unearned;
            // A boss keeps his skull instead of a lock.
            if (lockIcon != null) lockIcon.SetActive(closed);
        }
    }
}
