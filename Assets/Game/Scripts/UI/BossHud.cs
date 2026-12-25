using ArmorRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>
    /// The boss part of the HUD: the health bar, the banner, the red edge and the stagger meter during a slam.
    /// Everything moves on unscaled time and nothing is allocated while it runs.
    /// </summary>
    public class BossHud : MonoBehaviour
    {
        private static readonly Color Calm = Color.white;
        private static readonly Color Stunned = new Color(0.56f, 0.85f, 1f, 1f);
        private const float BarGrowTime = 0.35f;
        private const float GhostSpeed = 0.35f;
        private const float BannerTime = 1.6f;
        private const float BannerPop = 0.2f;
        private const float BannerSize = 0.75f;
        private const float EdgeAlpha = 0.4f;

        [SerializeField] private RectTransform barRoot;
        [SerializeField] private ProgressBar health;
        [SerializeField] private Image healthFill;
        [SerializeField] private ProgressBar ghost;
        [SerializeField] private CanvasGroup bannerRoot;
        [SerializeField] private TMP_Text bannerText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image vignette;
        [SerializeField] private ProgressBar meter;
        [SerializeField, Tooltip("The time plaque and the safe zone bar: there is no clock on a boss level")]
        private GameObject[] hiddenOnBoss;

        private BossRun _boss;
        private float _target = 1f;
        private float _shown = 1f;
        private float _ghost = 1f;
        private float _grow = 1f;
        private float _banner = BannerTime;
        private float _stun;
        private float _alarm;
        private bool _slam;
        private bool _bar;

        [Inject]
        public void Construct(BossRun boss)
        {
            _boss = boss;
            foreach (var item in hiddenOnBoss) item.SetActive(!boss.IsBossLevel);

            boss.Appeared += OnAppeared;
            boss.HealthChanged += OnHealth;
            boss.SlamStarted += OnSlamStarted;
            boss.SlamEnded += OnSlamEnded;
            boss.Staggered += OnStaggered;
            boss.Enraged += OnEnraged;
            boss.Fell += OnFell;
            HideAll();
        }

        private void OnDestroy()
        {
            if (_boss == null) return;

            _boss.Appeared -= OnAppeared;
            _boss.HealthChanged -= OnHealth;
            _boss.SlamStarted -= OnSlamStarted;
            _boss.SlamEnded -= OnSlamEnded;
            _boss.Staggered -= OnStaggered;
            _boss.Enraged -= OnEnraged;
            _boss.Fell -= OnFell;
        }

        private void HideAll()
        {
            barRoot.gameObject.SetActive(false);
            meter.gameObject.SetActive(false);
            vignette.gameObject.SetActive(false);
            bannerRoot.gameObject.SetActive(false);
        }

        private void OnAppeared()
        {
            _bar = true;
            _target = _shown = _ghost = 1f;
            _grow = 0f;
            barRoot.gameObject.SetActive(true);
            _alarm = BannerTime;
            nameText.text = _boss.Profile.Title;
            Banner("BOSS!");
        }

        private void OnHealth(float share) => _target = share;

        private void OnSlamStarted(float seconds)
        {
            _slam = true;
            meter.gameObject.SetActive(true);
        }

        private void OnSlamEnded(bool landed)
        {
            _slam = false;
            meter.gameObject.SetActive(false);
        }

        private void OnStaggered()
        {
            _stun = BossConstants.StaggerSeconds;
            Banner("STAGGERED!");
        }

        private void OnEnraged() => Banner("ENRAGED!");

        private void OnFell()
        {
            _bar = false;
            barRoot.gameObject.SetActive(false);
            OnSlamEnded(false);
            Banner("BOSS DOWN!");
        }

        private void Banner(string text)
        {
            bannerText.text = text;
            bannerRoot.gameObject.SetActive(true);
            _banner = 0f;
        }

        // The red edge: steady while the boss comes in, pulsing while a slam can be stopped.
        private void UpdateEdge(float dt)
        {
            if (_alarm > 0f) _alarm -= dt;
            bool red = _slam || _alarm > 0f;
            if (vignette.gameObject.activeSelf != red) vignette.gameObject.SetActive(red);
            if (!red) return;

            var color = vignette.color;
            color.a = _slam ? 0.35f + 0.15f * Mathf.Sin(Time.unscaledTime * 14f) : EdgeAlpha;
            vignette.color = color;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_bar)
            {
                _grow = Mathf.Min(1f, _grow + dt / BarGrowTime);
                barRoot.localScale = new Vector3(1f, _grow, 1f);
                _shown = Mathf.MoveTowards(_shown, _target, dt * 2f);
                _ghost = _ghost > _shown ? Mathf.MoveTowards(_ghost, _shown, dt * GhostSpeed) : _shown;
                health.Show(_shown);
                ghost.Show(_ghost);

                if (_stun > 0f) _stun -= dt;
                healthFill.color = _stun > 0f ? Stunned : Calm;
            }

            if (_slam) meter.Show(_boss.StaggerProgress);
            UpdateEdge(dt);

            if (_banner < BannerTime)
            {
                _banner += dt;
                float pop = Mathf.Clamp01(_banner / BannerPop);
                bannerRoot.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, BannerSize, pop);
                bannerRoot.alpha = Mathf.Clamp01((BannerTime - _banner) / 0.4f);
                if (_banner >= BannerTime) bannerRoot.gameObject.SetActive(false);
            }
        }
    }
}
