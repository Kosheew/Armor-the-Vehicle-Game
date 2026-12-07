using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One day of the daily gift strip: its reward, and checked, highlighted or plain.</summary>
    public class DailyDayTile : MonoBehaviour
    {
        private static readonly Color ClaimedTint = new Color(0.55f, 0.58f, 0.66f, 1f);

        [SerializeField] private Image background;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite currentSprite;
        [SerializeField] private GameObject highlight;
        [SerializeField] private GameObject check;
        [SerializeField] private TMP_Text valueText;

        public void Show(int reward, DailyDayState state)
        {
            valueText.text = UIText.Number(reward);
            background.sprite = state == DailyDayState.Current ? currentSprite : idleSprite;
            background.color = state == DailyDayState.Claimed ? ClaimedTint : Color.white;
            highlight.SetActive(state == DailyDayState.Current);
            check.SetActive(state == DailyDayState.Claimed);
            transform.localScale = state == DailyDayState.Current ? Vector3.one * 1.05f : Vector3.one;
        }
    }
}
