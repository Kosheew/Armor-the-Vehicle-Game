using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>The disc with eight prizes. The prizes go round with it and stay upright.</summary>
    public class WheelDial : MonoBehaviour
    {
        [SerializeField] private RectTransform disc;
        [Tooltip("How the picture stands when the first prize is at the pointer")]
        [SerializeField] private float discAngle = 22.5f;
        [SerializeField] private float radius;
        [SerializeField] private RectTransform[] prizes;
        [SerializeField] private Image[] icons;
        [SerializeField] private TMP_Text[] amounts;
        [SerializeField] private Sprite coins;
        [Tooltip("The colours of the chests, one per pair of segments")]
        [SerializeField] private Sprite[] chests;

        public float SegmentAngle => 360f / prizes.Length;

        public void Fill(WheelSegment[] segments)
        {
            for (int i = 0; i < prizes.Length; i++)
            {
                var reward = segments[i].reward;
                bool chest = reward.coins <= 0;
                icons[i].sprite = chest ? chests[i / 2 % chests.Length] : coins;
                amounts[i].text = chest ? $"x{reward.chests}" : reward.coins.ToString();
            }
        }

        /// <summary>The angle at which a segment stands under the pointer.</summary>
        public float AngleOf(int segment) => segment * SegmentAngle;

        public void Stop(int segment) => Turn(AngleOf(segment));

        public void Turn(float angle)
        {
            disc.localEulerAngles = new Vector3(0f, 0f, discAngle + angle);
            for (int i = 0; i < prizes.Length; i++)
            {
                float at = (90f + angle - i * SegmentAngle) * Mathf.Deg2Rad;
                prizes[i].anchoredPosition = new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * radius;
            }
        }
    }
}
