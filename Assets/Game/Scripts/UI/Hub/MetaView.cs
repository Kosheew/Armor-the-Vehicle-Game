using ArmorRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace ArmorRush.UI
{
    /// <summary>A screen or popup of the hub. MetaUI opens it, keeps it fresh and closes it.</summary>
    public abstract class MetaView : UIView
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Button plusButton;

        private ProgressService _progress;

        protected MetaUI Hub { get; private set; }

        [Inject]
        public void ConstructView(ProgressService progress) => _progress = progress;

        public void Bind(MetaUI hub)
        {
            Hub = hub;
            if (closeButton != null) closeButton.onClick.AddListener(() => hub.Back());
            if (plusButton != null) plusButton.onClick.AddListener(hub.OpenShop);
            OnBind();
        }

        /// <summary>True while something on the view may not be cut off: Back waits and the numbers do not change yet.</summary>
        public virtual bool HoldsBack => false;

        public void Refresh()
        {
            if (HoldsBack) return;
            if (coinsText != null) coinsText.text = UIText.Number(_progress.Coins);
            OnRefresh();
        }

        /// <summary>Called once a second while the view is on top.</summary>
        public virtual void Tick()
        {
        }

        protected virtual void OnBind()
        {
        }

        protected abstract void OnRefresh();
    }
}
