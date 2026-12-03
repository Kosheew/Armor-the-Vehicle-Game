using System;
using System.Collections;
using ArmorRush.Services;
using UnityEngine;

namespace ArmorRush.UI
{
    /// <summary>The roll-up door between the road and the garage: slams shut, swaps the screens, rolls up.</summary>
    public class GarageDoor : MonoBehaviour
    {
        private const float CloseTime = 0.3f;
        private const float BounceTime = 0.14f;
        private const float HoldTime = 0.16f;
        private const float OpenTime = 0.45f;

        [SerializeField] private RectTransform door;

        public bool IsBusy { get; private set; }

        public void Run(ISoundService sound, IVibrationService vibration, Action whenShut)
        {
            if (IsBusy) return;

            IsBusy = true;
            gameObject.SetActive(true);
            StartCoroutine(Routine(sound, vibration, whenShut));
        }

        private IEnumerator Routine(ISoundService sound, IVibrationService vibration, Action whenShut)
        {
            float height = ((RectTransform)transform).rect.height + 80f;
            sound.Play(SoundId.DoorClose);
            yield return Move(CloseTime, t => height * (1f - t * t));
            vibration.Play(VibrationId.DoorSlam);
            yield return Move(BounceTime, t => Mathf.Sin(t * Mathf.PI) * 46f);

            try
            {
                whenShut();
            }
            catch (Exception exception)
            {
                // The door must open again whatever happened behind it.
                Debug.LogException(exception);
            }

            yield return new WaitForSecondsRealtime(HoldTime);
            sound.Play(SoundId.DoorOpen);
            yield return Move(OpenTime, t => height * t * t * (3f - 2f * t));

            IsBusy = false;
            gameObject.SetActive(false);
        }

        private IEnumerator Move(float duration, Func<float, float> y)
        {
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                door.anchoredPosition = new Vector2(0f, y(time / duration));
                yield return null;
            }

            door.anchoredPosition = new Vector2(0f, y(1f));
        }
    }
}
