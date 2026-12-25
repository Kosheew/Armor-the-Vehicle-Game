using System.Collections;
using ArmorRush.Meta;
using ArmorRush.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArmorRush.UI
{
    /// <summary>
    /// The one show for every big reward: it waits, tenses, bursts, gives the card and asks to claim. The reward is saved
    /// before anything moves, so a closed game never loses it. A tap jumps to the end.
    /// </summary>
    public class RewardSequence : UIView
    {
        private const float IdleHold = 0.35f;
        private const float TensionTime = 0.75f;
        private const float BurstTime = 0.5f;
        private const float CardTime = 0.4f;
        private const float CountTime = 0.6f;
        private const float CoinStep = 0.08f;

        [SerializeField] private TMP_Text title;
        [Tooltip("One per RewardKind, in its order")]
        [SerializeField] private RewardProp[] props;
        [SerializeField] private WheelDial wheelDial;

        [Header("Light")]
        [SerializeField] private RectTransform rays;
        [SerializeField] private CanvasGroup raysGroup;
        [SerializeField] private RectTransform glow;
        [SerializeField] private CanvasGroup flash;
        [SerializeField] private CanvasGroup sparkles;
        [SerializeField] private RewardBurst burst;

        [Header("Stars of a win")]
        [SerializeField] private RectTransform starsRoot;
        [SerializeField] private CanvasGroup[] stars;

        [Header("Card")]
        [SerializeField] private RectTransform card;
        [SerializeField] private Image icon;
        [SerializeField] private Sprite coinsIcon;
        [SerializeField] private Sprite chestIcon;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private TMP_Text captionText;

        [Header("Buttons")]
        [SerializeField] private Button tapArea;
        [SerializeField] private Button openButton;
        [SerializeField] private TMP_Text openText;
        [SerializeField] private Button upperButton;
        [SerializeField] private TMP_Text upperText;
        [SerializeField] private Button claimButton;

        [Header("Places")]
        [SerializeField] private float raysDrop = -450f;
        [SerializeField] private float starsDrop = 591f;

        private enum Stage
        {
            Idle,
            Moving,
            Claim
        }

        private ISoundService _sound;
        private IVibrationService _vibration;
        private RewardShow _show;
        private RewardProp _prop;
        private Coroutine _routine, _count;
        private Stage _stage;
        private Vector2 _starsHome;

        public void Bind(ISoundService sound, IVibrationService vibration)
        {
            _sound = sound;
            _vibration = vibration;
            _starsHome = starsRoot.anchoredPosition;
            tapArea.onClick.AddListener(Tap);
            openButton.onClick.AddListener(Open);
            upperButton.onClick.AddListener(() => _show?.UpperTap?.Invoke());
            claimButton.onClick.AddListener(Close);
        }

        public void Play(RewardShow show)
        {
            _show = show;
            _stage = Stage.Idle;
            if (_routine != null) StopCoroutine(_routine);
            if (_count != null) StopCoroutine(_count);
            for (int i = 0; i < props.Length; i++) props[i].gameObject.SetActive(i == (int)show.Kind);
            _prop = props[(int)show.Kind];
            title.text = show.Title;
            openText.text = show.Kind == RewardKind.Gift ? "TAP TO OPEN" : "OPEN";
            upperText.text = show.Upper;

            burst.Hide();
            card.gameObject.SetActive(false);
            upperButton.gameObject.SetActive(false);
            claimButton.gameObject.SetActive(false);
            openButton.gameObject.SetActive(!show.AutoOpen);
            flash.alpha = 0f;
            starsRoot.gameObject.SetActive(show.Kind == RewardKind.Win);
            starsRoot.anchoredPosition = _starsHome;
            Tense(0f);

            Show();
            if (show.AutoOpen) _routine = StartCoroutine(Run(show.Kind == RewardKind.Wheel));
        }

        /// <summary>The wheel in the show stands as it stopped on its own screen.</summary>
        public void SetWheel(WheelSegment[] segments, int index)
        {
            wheelDial.Fill(segments);
            wheelDial.Stop(index);
        }

        /// <summary>The amount changed after a watched ad.</summary>
        public void SetReward(Reward reward)
        {
            if (_show == null) return;

            int from = _show.Reward.coins;
            _show.Reward = reward;
            _show.UpperReady = null;
            upperButton.gameObject.SetActive(false);
            if (_stage != Stage.Claim) return;

            if (_count != null) StopCoroutine(_count);
            _count = StartCoroutine(Count(from));
        }

        /// <summary>Android Back. A chest that was not opened yet stays for later.</summary>
        public void Skip()
        {
            if (_stage == Stage.Idle && _show.Open != null || _stage == Stage.Claim) Close();
            else Tap();
        }

        private void Tap()
        {
            if (_stage == Stage.Moving) Finish();
            else if (_stage == Stage.Idle && !_show.AutoOpen) Open();
        }

        private void Open()
        {
            if (_stage != Stage.Idle) return;

            if (_show.Open != null) _show.Reward = _show.Open();
            openButton.gameObject.SetActive(false);
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Run(false));
        }

        private void Close()
        {
            var show = _show;
            _show = null;
            Hide();
            show?.Closed?.Invoke();
        }

        /// <summary>The wheel has already turned on its own screen, so its show starts with the burst.</summary>
        private IEnumerator Run(bool burstAtOnce)
        {
            _stage = Stage.Moving;
            if (!burstAtOnce)
            {
                if (_show.AutoOpen) yield return new WaitForSecondsRealtime(IdleHold);
                _sound.Play(SoundId.Whoosh);
                _vibration.Play(VibrationId.Light);
                for (float t = 0f; t < TensionTime; t += Time.unscaledDeltaTime)
                {
                    Tense(t / TensionTime);
                    yield return null;
                }
            }

            _sound.Play(SoundId.NewPart);
            _vibration.Play(VibrationId.Success);
            for (float t = 0f; t < BurstTime; t += Time.unscaledDeltaTime)
            {
                Burst(t / BurstTime);
                yield return null;
            }
            Burst(1f);

            FillCard(0);
            for (float t = 0f; t < CardTime; t += Time.unscaledDeltaTime)
            {
                ShowCard(t / CardTime);
                yield return null;
            }
            ShowCard(1f);
            ShowClaim();
            _count = StartCoroutine(Count(0));
        }

        private void Finish()
        {
            StopCoroutine(_routine);
            Burst(1f);
            ShowCard(1f);
            FillCard(_show.Reward.coins);
            ShowClaim();
        }

        private void ShowClaim()
        {
            _stage = Stage.Claim;
            upperButton.gameObject.SetActive(_show.UpperReady != null && _show.UpperReady());
            claimButton.gameObject.SetActive(true);
        }

        private void Tense(float t)
        {
            _prop.Tense(t);
            Light(_prop.Home, 0.1f * t, Mathf.Lerp(500f, 900f, t));
            sparkles.alpha = t;
            for (int i = 0; i < stars.Length; i++)
            {
                float k = Mathf.Clamp01(t * 2.5f - i * 0.6f);
                stars[i].alpha = k * (i < _show.Stars ? 1f : 0.3f);
                stars[i].transform.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, k);
            }
        }

        private void Burst(float t)
        {
            _prop.Burst(t);
            sparkles.alpha = 0f;
            flash.transform.localPosition = _prop.transform.localPosition;
            flash.alpha = 1f - t * t;
            Light(_prop.Home, Mathf.Lerp(0.1f, 0.82f, t * 4f), Mathf.Lerp(900f, 1500f, t * 3f));
            burst.Fly(_prop.Home, t);
            for (int i = 0; i < stars.Length; i++) stars[i].alpha = i < _show.Stars ? 1f : 0.3f;
        }

        private void ShowCard(float t)
        {
            float k = 1f - (1f - t) * (1f - t);
            card.gameObject.SetActive(true);
            card.localScale = Vector3.one * OutBack(t);
            _prop.Place(k);
            Light(_prop.Home + new Vector2(0f, -raysDrop * k), Mathf.Lerp(0.82f, 0.41f, t), Mathf.Lerp(1500f, 900f, t));
            glow.anchoredPosition = _prop.Home;
            flash.alpha = 0f;
            burst.Settle(t);
            starsRoot.anchoredPosition = _starsHome + new Vector2(0f, -starsDrop * k);
        }

        // Rays of 25, 90 and 60 % in Figma are 10, 82 and 41 % here: the linear colour space makes bright light stronger.
        private void Light(Vector2 centre, float raysAlpha, float glowSize)
        {
            rays.anchoredPosition = centre;
            raysGroup.alpha = raysAlpha;
            glow.anchoredPosition = centre;
            glow.sizeDelta = new Vector2(glowSize, glowSize);
        }

        private void FillCard(int coins)
        {
            var reward = _show.Reward;
            bool chest = reward.coins <= 0;
            icon.sprite = chest ? chestIcon : coinsIcon;
            amountText.text = chest ? $"x{reward.chests}" : $"+{UIText.Number(coins)}";
            captionText.text = !string.IsNullOrEmpty(_show.Caption) ? _show.Caption : chest ? "Chest" : "Coins";
        }

        private IEnumerator Count(int from)
        {
            float nextCoin = 0f;
            for (float t = 0f; t < CountTime; t += Time.unscaledDeltaTime)
            {
                FillCard(Mathf.RoundToInt(Mathf.Lerp(from, _show.Reward.coins, t / CountTime)));
                if (t >= nextCoin)
                {
                    nextCoin = t + CoinStep;
                    _sound.Play(SoundId.Coin, 1f + 0.35f * t / CountTime);
                }
                yield return null;
            }
            FillCard(_show.Reward.coins);
            _vibration.Play(VibrationId.Coin);
        }
    }
}
