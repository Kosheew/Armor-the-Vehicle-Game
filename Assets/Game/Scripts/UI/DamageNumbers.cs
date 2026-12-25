using TMPro;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>
    /// Floating "-20" over hit enemies, from a fixed ring of labels. Hits that land on one target together are one number.
    /// </summary>
    public class DamageNumbers : MonoBehaviour
    {
        private const float LifeTime = 0.6f;
        private const float Rise = 130f;
        private const float JoinSeconds = 0.25f;
        private const float JoinDistance = 3f;
        private const float PopSeconds = 0.12f;
        private const float PopSize = 0.3f;
        // From the top of the safe area to under the safe zone bar, in canvas units.
        private const float HudHeight = 650f;

        private const float Height = 3.5f;
        private const float Side = 95f;
        // Half of the widest number: at the edge of the road it stays whole on the screen.
        private const float Edge = 120f;

        [SerializeField] private TMP_Text[] labels;

        private float[] _age;
        private float[] _pop;
        private int[] _sum;
        private Vector3[] _target;
        private Camera _camera;
        private int _next;

        private void Awake()
        {
            _age = new float[labels.Length];
            _pop = new float[labels.Length];
            _sum = new int[labels.Length];
            _target = new Vector3[labels.Length];
            _camera = Camera.main;
            for (int i = 0; i < labels.Length; i++) labels[i].gameObject.SetActive(false);
        }

        public void Show(Vector3 position, int damage)
        {
            if (_age == null) return;

            int i = Fresh(position);
            if (i < 0)
            {
                i = _next;
                _next = (_next + 1) % labels.Length;
                ClearSide(i, position);
                _age[i] = 0f;
                _sum[i] = 0;
                labels[i].gameObject.SetActive(true);
            }

            // The number goes along with a moving target, so its next hits still join.
            _target[i] = position;
            _sum[i] += damage;
            _pop[i] = PopSeconds;
            labels[i].SetText("-{0}", _sum[i]);
            Place(i);
        }

        /// <summary>Whether a hit adds to a number that is already up instead of making its own.</summary>
        public static bool Joins(Vector3 hit, Vector3 shown, float age) =>
            age < JoinSeconds && (hit - shown).sqrMagnitude < JoinDistance * JoinDistance;

        // The last number on the same side of the same target gives its place to the new one.
        private void ClearSide(int next, Vector3 position)
        {
            for (int i = next % 2; i < labels.Length; i += 2)
            {
                if (labels[i].gameObject.activeSelf && Joins(position, _target[i], 0f)) labels[i].gameObject.SetActive(false);
            }
        }

        private int Fresh(Vector3 position)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i].gameObject.activeSelf && Joins(position, _target[i], _age[i])) return i;
            }

            return -1;
        }

        private void LateUpdate()
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (!labels[i].gameObject.activeSelf) continue;

                _age[i] += Time.deltaTime;
                _pop[i] = Mathf.Max(0f, _pop[i] - Time.deltaTime);
                if (_age[i] >= LifeTime) labels[i].gameObject.SetActive(false);
                else Place(i);
            }
        }

        private void Place(int i)
        {
            float t = _age[i] / LifeTime;
            var canvas = labels[i].canvas;
            float unit = canvas != null ? canvas.scaleFactor : 1f;
            float ceiling = Screen.safeArea.yMax - HudHeight * unit;
            Vector3 feet = _camera.WorldToScreenPoint(_target[i]);
            // A target behind the timer and the coins shows no number; a tall one below them keeps it under the HUD.
            if (feet.z < 0f || feet.y > ceiling)
            {
                labels[i].alpha = 0f;
                return;
            }

            Vector3 screen = _camera.WorldToScreenPoint(_target[i] + Vector3.up * Height);
            // Left and right in turn: the next number of a boss under fire does not cover the one still rising.
            float side = (i % 2 == 0 ? -Side : Side) * unit;
            float x = Mathf.Clamp(screen.x + side, Edge * unit, Screen.width - Edge * unit);
            labels[i].transform.position = new Vector3(x, Mathf.Min(screen.y + Rise * t * unit, ceiling), 0f);
            labels[i].transform.localScale = Vector3.one * (1f + PopSize * _pop[i] / PopSeconds);
            // Solid for most of its life: a half faded number on a tracer cannot be read.
            labels[i].alpha = 1f - t * t * t * t;
        }
    }
}
