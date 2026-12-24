using System;
using System.Collections.Generic;
using ArmorRush.Meta;
using UnityEngine;
using Zenject;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The swappable parts of the car and its paint job: which ones show depends on the chosen car and weapon and on
    /// the bought upgrades.
    /// </summary>
    public class CarKit : MonoBehaviour
    {
        private const float PopTime = 0.55f;
        private const float PopScale = 1.55f;

        [Serializable]
        public class Module
        {
            public GameObject part;
            public UpgradeType upgrade;
            [Tooltip("Upgrade levels at which the part is mounted, both ends included")]
            public int fromLevel;
            public int toLevel = int.MaxValue;
        }

        [Serializable]
        public class Paint
        {
            [Tooltip("Bought upgrade levels, all four added up")]
            public int fromTotalLevel;
            public Material material;
        }

        [SerializeField] private Module[] modules;
        [SerializeField] private Paint[] paints;
        [SerializeField] private Renderer[] painted;
        [SerializeField] private KitItem[] weapons;
        [SerializeField] private KitItem[] cars;
        [SerializeField] private KitStage[] stages;

        private readonly List<Pop> _pops = new List<Pop>();
        private ProgressService _progress;
        private LoadoutService _loadout;
        private Material _paint, _chosenPaint;

        private struct Pop
        {
            public Transform Part;
            public Vector3 Center;
            public float Age;
        }

        [Inject]
        public void Construct(ProgressService progress, LoadoutService loadout)
        {
            _progress = progress;
            _loadout = loadout;
            Apply();
        }

        public void Apply()
        {
            if (_progress != null) Apply(_progress.GetUpgradeLevel);
        }

        /// <summary>Shows the parts for these levels. True when something new appeared on the car.</summary>
        public bool Apply(Func<UpgradeType, int> levelOf, bool animate = false)
        {
            if (_loadout != null)
                Wear(_loadout.Weapon.id, _loadout.Car.id, _loadout.Paint.material);
            return Mount(levelOf, animate);
        }

        /// <summary>Shows a loadout the player may not own; <see cref="Apply()"/> brings the chosen one back.</summary>
        public void TryOn(string weapon, string car, Material paint)
        {
            Wear(weapon, car, paint);
            Mount(_progress.GetUpgradeLevel, false);
        }

        private bool Mount(Func<UpgradeType, int> levelOf, bool animate)
        {
            bool changed = false;
            foreach (var module in modules)
            {
                int level = levelOf(module.upgrade);
                bool shown = level >= module.fromLevel && level <= module.toLevel;
                if (shown && !module.part.activeSelf && animate)
                {
                    StartPop(module.part.transform);
                    changed = true;
                }

                module.part.SetActive(shown);
            }

            int total = 0;
            foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType))) total += levelOf(type);

            foreach (var stage in stages)
            {
                bool shown = total >= stage.fromTotalLevel;
                if (shown && !stage.part.activeSelf && animate)
                {
                    StartPop(stage.part.transform);
                    changed = true;
                }

                stage.part.SetActive(shown);
            }

            var paint = _chosenPaint;
            for (int i = 0; _chosenPaint == null && i < paints.Length; i++)
            {
                if (total >= paints[i].fromTotalLevel) paint = paints[i].material;
            }

            if (paint != null)
            {
                if (animate && paint != _paint && _paint != null)
                {
                    foreach (var renderer in painted)
                    {
                        if (renderer.gameObject.activeSelf && renderer.transform != transform) StartPop(renderer.transform);
                    }

                    changed = true;
                }

                _paint = paint;
                foreach (var renderer in painted) renderer.sharedMaterial = paint;
            }

            return changed;
        }

        /// <summary>Puts on a car, a weapon and a paint without owning them; no paint means the one of the upgrades.</summary>
        public void Wear(string weapon, string car, Material paint)
        {
            foreach (var item in weapons) item.root.SetActive(item.id == weapon);
            foreach (var item in cars) item.root.SetActive(item.id == car);
            _chosenPaint = paint;
        }

        // The parts share the car's pivot, so a part is scaled around its own middle.
        private void StartPop(Transform part)
        {
            FinishPop(part);
            var filter = part.GetComponent<MeshFilter>();
            var center = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.center : Vector3.zero;
            _pops.Add(new Pop { Part = part, Center = center });
        }

        private void FinishPop(Transform part)
        {
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                if (_pops[i].Part != part) continue;

                Place(_pops[i], 1f);
                _pops.RemoveAt(i);
            }
        }

        private void Update()
        {
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                var pop = _pops[i];
                pop.Age += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(pop.Age / PopTime);

                // Starts big and settles with a small dip below its size.
                float x = 1f - t;
                float scale = 1f + (PopScale - 1f) * x * x * Mathf.Cos(t * 8f);
                Place(pop, t >= 1f ? 1f : scale);

                if (t >= 1f) _pops.RemoveAt(i);
                else _pops[i] = pop;
            }
        }

        private static void Place(Pop pop, float scale)
        {
            var part = pop.Part;
            // Mounted parts rest at the origin of their mount.
            part.localScale = Vector3.one * scale;
            part.localPosition = pop.Center * (1f - scale);
        }

        private void OnDisable()
        {
            foreach (var pop in _pops) Place(pop, 1f);
            _pops.Clear();
        }
    }
}
