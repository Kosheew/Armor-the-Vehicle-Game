using TMPro;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>Floating "-20" over hit enemies, from a fixed ring of labels.</summary>
    public class DamageNumbers : MonoBehaviour
    {
        private const float LifeTime = 0.6f;
        private const float Rise = 130f;

        [SerializeField] private TMP_Text[] labels;

        private float[] _age;
        private Vector3[] _world;
        private Camera _camera;
        private int _next;

        private void Awake()
        {
            _age = new float[labels.Length];
            _world = new Vector3[labels.Length];
            _camera = Camera.main;
            for (int i = 0; i < labels.Length; i++) labels[i].gameObject.SetActive(false);
        }

        public void Show(Vector3 position, int damage)
        {
            if (_age == null) return;

            int i = _next;
            _next = (_next + 1) % labels.Length;
            _age[i] = 0;
            // Side by side: fast fire into a boss would pile them into one unreadable spot.
            _world[i] = position + new Vector3((i * 2 % 5 - 2) * 0.7f, 3.5f, 0f);
            labels[i].text = $"-{damage}";
            labels[i].gameObject.SetActive(true);
            Place(i);
        }

        private void LateUpdate()
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (!labels[i].gameObject.activeSelf) continue;

                _age[i] += Time.deltaTime;
                if (_age[i] >= LifeTime) labels[i].gameObject.SetActive(false);
                else Place(i);
            }
        }

        private void Place(int i)
        {
            float t = _age[i] / LifeTime;
            Vector3 screen = _camera.WorldToScreenPoint(_world[i]);
            if (screen.z < 0)
            {
                labels[i].alpha = 0;
                return;
            }

            var canvas = labels[i].canvas;
            labels[i].transform.position = new Vector3(screen.x, screen.y + Rise * t * (canvas != null ? canvas.scaleFactor : 1f), 0);
            labels[i].alpha = 1f - t * t;
        }
    }
}
