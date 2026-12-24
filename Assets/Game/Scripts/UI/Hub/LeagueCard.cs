using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>One player of the league: a place on the podium or a row of the table.</summary>
    public class LeagueCard : MonoBehaviour
    {
        [SerializeField] private Image avatar;
        [SerializeField] private TMP_Text nameText;
        [Header("Rows only")]
        [SerializeField] private Image plate;
        [SerializeField] private TMP_Text placeText;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private Sprite other;
        [SerializeField] private Sprite player;

        public void Show(int place, string playerName, int points, bool isPlayer, Sprite face)
        {
            avatar.sprite = face;
            nameText.text = playerName;
            if (plate == null) return;

            plate.sprite = isPlayer ? player : other;
            placeText.text = place.ToString();
            pointsText.text = UIText.Number(points);
        }
    }
}
