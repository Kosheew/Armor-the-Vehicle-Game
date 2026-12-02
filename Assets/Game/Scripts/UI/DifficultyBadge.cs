using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The HARD / SUPER HARD pill over a level button.</summary>
    public class DifficultyBadge : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Sprite hard;
        [SerializeField] private Sprite superHard;

        public void Show(LevelDifficulty difficulty)
        {
            gameObject.SetActive(difficulty != LevelDifficulty.Normal);
            background.sprite = difficulty == LevelDifficulty.SuperHard ? superHard : hard;
            label.text = difficulty == LevelDifficulty.SuperHard ? "SUPER HARD" : "HARD";
        }
    }
}
