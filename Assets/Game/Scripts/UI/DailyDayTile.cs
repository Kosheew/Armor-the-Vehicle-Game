using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One day of the daily gift strip: its reward, and checked, today or plain.</summary>
    public class DailyDayTile : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite currentSprite;
        [SerializeField] private Sprite claimedSprite;
        [SerializeField] private GameObject check;
        [SerializeField] private TMP_Text valueText;
        [SerializeField, Tooltip("How the reward is written")] private string format = "{0}";

        public void Show(int reward, DailyDayState state)
        {
            valueText.text = string.Format(format, UIText.Number(reward));
            background.sprite = state == DailyDayState.Current ? currentSprite
                : state == DailyDayState.Claimed ? claimedSprite
                : idleSprite;
            check.SetActive(state == DailyDayState.Claimed);
        }
    }
}
