using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>Several zombies on one skeleton: the enemy picks one every time it leaves the pool.</summary>
    public class EnemySkin : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField] private Mesh[] variants;

        public void Show(int variant)
        {
            if (variants.Length > 0) body.sharedMesh = variants[variant % variants.Length];
        }
    }
}
