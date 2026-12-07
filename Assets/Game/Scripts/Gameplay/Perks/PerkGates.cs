using System;
using System.Collections.Generic;
using System.Threading;
using ArmorRush.Meta;
using ArmorRush.Services;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The perk choice moments of a run. Each <see cref="GateWindow"/> of the level opens when its time comes and the
    /// previous one is closed: the offered perks stand on the road as gates, the first gate shot to pieces gives its
    /// perk and the others go away. When the time runs out the most damaged gate breaks by itself.
    /// Driven by <see cref="ArmorRush.Flow.GameController"/> only while the run is being played.
    /// </summary>
    public class PerkGates : IDisposable
    {
        private const float AdTimeoutSeconds = 30f;

        private static readonly Color CommonTint = new Color(0.45f, 0.55f, 0.72f, 1f);
        private static readonly Color UncommonTint = new Color(0.25f, 0.72f, 0.38f, 1f);
        private static readonly Color RareTint = new Color(0.69f, 0.36f, 1f, 1f);

        private readonly IPoolService _pools;
        private readonly PerkService _perks;
        private readonly ITargetHandler _target;
        private readonly RunModifiers _run;
        private readonly TimerModel _timer;
        private readonly IRewardedAds _ads;
        private readonly IAnalytics _analytics;
        private readonly ProgressService _progress;
        private readonly ISoundService _sound;
        private readonly FtueService _ftue;
        private readonly GateWindow[] _windows;
        private readonly PerkGate[] _gates = new PerkGate[PerkGateConstants.MaxGates];
        private readonly Action<PerkGate> _onStruck;
        private readonly CancellationTokenSource _cancel = new CancellationTokenSource();

        private int _next;
        private int _moment;
        private int _count;
        private int _rerollCount;
        private float _decision;
        private bool _rerollOffered;
        private bool _disposed;
        private string _options = "";

        /// <summary>A choice is open: gates stand on the road, and no new zombies come.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>The reroll ad is on screen: the window waits.</summary>
        public bool IsShowingAd { get; private set; }

        public float TimeLeft { get; private set; }
        public float Duration { get; private set; }

        /// <summary>The run is being played right now (set by the game controller): the window is shown and can be used.</summary>
        public bool Live { get; set; }

        public bool CanReroll => Live && IsOpen && _rerollOffered && !IsShowingAd;

        /// <summary>The leftmost gate of the open choice, null when no choice is open (the tutorial finger points at it).</summary>
        public PerkGate LeftGate => IsOpen && _count > 0 ? _gates[0] : null;

        /// <summary>True when any gate of the open choice was hit.</summary>
        public bool AnyGateHit
        {
            get
            {
                for (int i = 0; i < _count; i++)
                {
                    if (_gates[i] != null && _gates[i].Hits > 0) return true;
                }

                return false;
            }
        }

        /// <summary>The number of the open choice in this run, 1 for the first.</summary>
        public int Moment => _moment;

        /// <summary>The window ended with no perk (nothing was shot).</summary>
        public event Action Skipped;

        public PerkGates(IPoolService pools, PerkService perks, ITargetHandler target, RunModifiers run, WaveCatalog catalog,
            TimerModel timer, IRewardedAds ads, IAnalytics analytics, ProgressService progress, ISoundService sound,
            FtueService ftue)
        {
            _ftue = ftue;
            _pools = pools;
            _perks = perks;
            _target = target;
            _run = run;
            _timer = timer;
            _ads = ads;
            _analytics = analytics;
            _progress = progress;
            _sound = sound;
            _onStruck = OnStruck;

            var level = catalog.Get(run.Level);
            _windows = level != null && level.Gates != null ? level.Gates : Array.Empty<GateWindow>();
        }

        public void UpdateObject()
        {
            if (IsOpen)
            {
                if (IsShowingAd) return;

                float delta = Time.deltaTime;
                _decision += delta;
                TimeLeft -= delta;
                if (TimeLeft <= 0f) Expire();
                return;
            }

            // The next window waits for the previous one to close, even when their times overlap.
            if (_next >= _windows.Length || _timer.Elapsed < _windows[_next].startTime) return;

            Open(_windows[_next++]);
        }

        /// <summary>The reroll button. The offer changes only when the ad reports a reward.</summary>
        public void TryReroll()
        {
            if (CanReroll) RerollAsync().Forget();
        }

        public void Dispose()
        {
            _disposed = true;
            _cancel.Cancel();
            _cancel.Dispose();
        }

        /// <summary>Ends the open window without a pick and takes the gates off the road (the run was won).</summary>
        public void Abort()
        {
            if (!IsOpen) return;

            Close();
            _perks.ClearOffer();
        }

        private void Open(GateWindow window)
        {
            int wanted = _run.Level >= PerkGateConstants.ThreeGatesFromLevel ? 3 : 2;
            var offer = _perks.Offer(wanted);
            if (offer.Count == 0) return;

            _moment++;
            _rerollCount = 0;
            _decision = 0f;
            Duration = Mathf.Max(1f, window.duration);
            TimeLeft = Duration;
            _rerollOffered = _run.Level >= PerkGateConstants.RerollFromLevel && _perks.CanReroll && _ads.IsReady;
            IsOpen = true;
            SpawnGates(offer);
            _ftue.Complete(FtueStep.FirstGateShown, _run.Level);
            Track("perk_offered", ("level", _run.Level), ("attempt", _progress.Attempts), ("gate_index", _moment),
                ("options", _options), ("t_s", Mathf.RoundToInt(_timer.Elapsed)));
        }

        private void SpawnGates(IReadOnlyList<PerkConfig> offer)
        {
            DespawnGates();
            _count = Mathf.Min(offer.Count, _gates.Length);

            float side = _count >= 3 ? PerkGateConstants.SideOfThree : PerkGateConstants.SideOfTwo;
            float z = _target.TargetPosition.position.z + PerkGateConstants.Distance;
            _options = "";

            for (int i = 0; i < _count; i++)
            {
                var perk = offer[i];
                float x = _count == 1 ? 0f : _count == 2 ? (i == 0 ? -side : side) : (i - 1) * side;
                var gate = _pools.Spawn<PerkGate>(PoolKeys.PerkGate, new Vector3(x, PerkGateConstants.Height, z),
                    Quaternion.identity);
                int hits = PerkGateConstants.BaseHits + PerkGateConstants.HitsPerMoment * (_moment - 1) +
                           (perk.IsRare ? PerkGateConstants.RareExtraHits : 0);
                gate.Show(perk, TintOf(perk), hits);
                gate.Struck += _onStruck;
                _gates[i] = gate;
                _options += i == 0 ? perk.Id : "," + perk.Id;
            }
        }

        private void DespawnGates()
        {
            for (int i = 0; i < _gates.Length; i++)
            {
                if (_gates[i] == null) continue;

                _pools.Despawn(_gates[i]);
                _gates[i] = null;
            }

            _count = 0;
        }

        private void OnStruck(PerkGate gate)
        {
            if (IsOpen && gate.IsBroken) Choose(gate, false);
        }

        private void Expire()
        {
            PerkGate best = null;
            for (int i = 0; i < _count; i++)
            {
                // Strictly more: a tie goes to the gate on the left.
                if (_gates[i].Hits > 0 && (best == null || _gates[i].Hits > best.Hits)) best = _gates[i];
            }

            // The first levels never end a choice with nothing.
            if (best == null && _run.Level <= PerkGateConstants.GuaranteedUntilLevel) best = _gates[0];

            if (best != null)
            {
                Choose(best, true);
                return;
            }

            Track("perk_skipped", ("level", _run.Level), ("attempt", _progress.Attempts), ("gate_index", _moment),
                ("options", _options));
            Close();
            _perks.ClearOffer();
            _sound.Play(SoundId.Denied);
            Skipped?.Invoke();
        }

        private void Choose(PerkGate gate, bool auto)
        {
            string id = gate.Perk.Id;
            int decision = Mathf.RoundToInt(_decision * 1000f);
            string options = _options;
            Close();

            if (!_perks.Pick(id))
            {
                _perks.ClearOffer();
                return;
            }

            _sound.Play(SoundId.Upgrade);
            _ftue.Complete(FtueStep.FirstPerkPicked, _run.Level);
            Track("perk_picked", ("level", _run.Level), ("attempt", _progress.Attempts), ("gate_index", _moment),
                ("perk_id", id), ("options", options), ("decision_ms", decision), ("reroll_count", _rerollCount),
                ("auto_pick", auto ? 1 : 0));
        }

        private void Close()
        {
            IsOpen = false;
            IsShowingAd = false;
            DespawnGates();
        }

        private async UniTaskVoid RerollAsync()
        {
            int moment = _moment;
            bool earned = false;
            IsShowingAd = true;
            for (int i = 0; i < _count; i++) _gates[i].Locked = true;

            try
            {
                earned = await _ads.ShowAsync(PerkGateConstants.RerollPlacement)
                    .AttachExternalCancellation(_cancel.Token)
                    .Timeout(TimeSpan.FromSeconds(AdTimeoutSeconds), DelayType.UnscaledDeltaTime);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (TimeoutException)
            {
                Debug.LogWarning("[PerkGates] The reroll ad did not report back in time.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[PerkGates] The reroll ad failed: {exception.Message}");
            }

            if (_disposed) return;

            IsShowingAd = false;
            if (!IsOpen || moment != _moment) return;

            // A failed or closed ad changes nothing and does not spend the reroll.
            if (!earned || !_perks.Reroll())
            {
                for (int i = 0; i < _count; i++) _gates[i].Locked = false;
                return;
            }

            string before = _options;
            SpawnGates(_perks.CurrentOffer);
            TimeLeft = Duration;
            _rerollOffered = false;
            _rerollCount++;
            Track("perk_reroll", ("level", _run.Level), ("attempt", _progress.Attempts), ("gate_index", _moment),
                ("old_options", before), ("new_options", _options));
        }

        private static Color TintOf(PerkConfig perk)
        {
            switch (perk.Rarity)
            {
                case PerkRarity.Rare: return RareTint;
                case PerkRarity.Uncommon: return UncommonTint;
                default: return CommonTint;
            }
        }

        /// <summary>Analytics must never break a run.</summary>
        private void Track(string name, params (string key, object value)[] parameters)
        {
            try
            {
                _analytics.Track(name, parameters);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Analytics] {name} was lost: {exception.Message}");
            }
        }
    }
}
