using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>Several zombies on one skeleton: the enemy picks one every time it leaves the pool.</summary>
    public class EnemySkin : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField] private Mesh[] variants;

        [SerializeField, Tooltip("The same looks frozen in a running pose, centred on their middle; for the corpses")]
        private Mesh[] corpses;

        private int _shown;

        public Renderer Body => body;

        /// <summary>The frozen body of the look worn now, or null when none was baked.</summary>
        public Mesh CorpseMesh => _shown < corpses.Length ? corpses[_shown] : null;

        public void Show(int variant)
        {
            if (variants.Length == 0) return;

            _shown = variant % variants.Length;
            body.sharedMesh = variants[_shown];
        }
    }
}
