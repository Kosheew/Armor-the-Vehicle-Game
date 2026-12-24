using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One day of the daily gift strip: its reward, and checked, highlighted or plain.</summary>
    public class DailyDayTile : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite currentSprite;
        [SerializeField] private Sprite claimedSprite;
        [SerializeField] private GameObject highlight;
        [SerializeField] private GameObject check;
        [SerializeField] private TMP_Text valueText;

        public void Show(int reward, DailyDayState state)
        {
            valueText.text = UIText.Number(reward);
            background.sprite = state == DailyDayState.Current ? currentSprite
                : state == DailyDayState.Claimed ? claimedSprite
                : idleSprite;
            highlight.SetActive(state == DailyDayState.Current);
            check.SetActive(state == DailyDayState.Claimed);
            transform.localScale = state == DailyDayState.Current ? Vector3.one * 1.05f : Vector3.one;
        }
    }
}
