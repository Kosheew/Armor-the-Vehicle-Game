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
        [Tooltip("Place, name, points")]
        [SerializeField] private Material[] otherStyles;
        [SerializeField] private Material[] playerStyles;
        [SerializeField] private Color otherPlace = new Color32(0x7a, 0x3e, 0x00, 0xff);
        [SerializeField] private Color otherText = new Color32(0x1c, 0x24, 0x40, 0xff);

        public void Show(int place, string playerName, int points, bool isPlayer, Sprite face)
        {
            avatar.sprite = face;
            nameText.text = playerName;
            if (plate == null) return;

            plate.sprite = isPlayer ? player : other;
            placeText.text = place.ToString();
            pointsText.text = UIText.Number(points);

            var styles = isPlayer ? playerStyles : otherStyles;
            placeText.fontSharedMaterial = styles[0];
            nameText.fontSharedMaterial = styles[1];
            pointsText.fontSharedMaterial = styles[2];
            placeText.color = isPlayer ? Color.white : otherPlace;
            nameText.color = pointsText.color = isPlayer ? Color.white : otherText;
        }
    }
}
