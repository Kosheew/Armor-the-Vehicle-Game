using ArmorRush.Gameplay;
using TMPro;
using UnityEngine;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>"RAMPAGE! x10" that slams in beside the car when a kill streak reaches a milestone, on its own canvas.</summary>
    public class StreakView : MonoBehaviour
    {
        private const float SlamSeconds = 0.14f;
        private const float SettleSeconds = 0.18f;
        private const float HoldUntil = 1f;
        private const float LifeTime = 1.25f;
        private const float StartScale = 1.35f;

        private static readonly string[] Ranks = { "NICE!", "RAMPAGE!", "UNSTOPPABLE!", "CARNAGE!", "LEGEND!" };

        private static readonly Color[] Colors =
        {
            new Color(1f, 1f, 1f), new Color(1f, 0.85f, 0.29f), new Color(1f, 0.6f, 0.12f), new Color(1f, 0.32f, 0.2f),
            new Color(1f, 0.35f, 0.9f)
        };

        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;

        private KillStreak _streak;
        private float _age = LifeTime;

        [Inject]
        public void Construct(KillStreak streak)
        {
            _streak = streak;
            _streak.MilestoneReached += Show;
        }

        private void Awake() => group.alpha = 0f;

        private void OnDestroy()
        {
            if (_streak != null) _streak.MilestoneReached -= Show;
        }

        private void Show(int rank, int kills)
        {
            title.SetText($"{Ranks[rank]}\n<size=200%>x{kills}</size>");
            title.color = Colors[rank];
            panel.localRotation = Quaternion.Euler(0f, 0f, rank % 2 == 0 ? -4f : 4f);
            _age = 0f;
        }

        private void Update()
        {
            if (_age >= LifeTime) return;

            _age += Time.deltaTime;
            group.alpha = Mathf.Min(_age / SlamSeconds, Mathf.InverseLerp(LifeTime, HoldUntil, _age));
            panel.localScale = Vector3.one * ScaleAt(_age);
        }

        // Falls from above, dents under its own weight and leaves slightly smaller.
        private static float ScaleAt(float age)
        {
            if (age < SlamSeconds)
            {
                float fall = age / SlamSeconds;
                return Mathf.Lerp(StartScale, 1f, fall * fall);
            }

            float settle = Mathf.Clamp01((age - SlamSeconds) / SettleSeconds);
            float leave = Mathf.InverseLerp(HoldUntil, LifeTime, age);
            return 1f - 0.12f * Mathf.Sin(settle * Mathf.PI) - 0.15f * leave;
        }
    }
}
