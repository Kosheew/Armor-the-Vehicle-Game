using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The hit clip tints the renderer of "Mesh Car" only; this repeats that tint on every part of the kit.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class PaintFlash : MonoBehaviour
    {
        [SerializeField] private Renderer[] parts;

        private Renderer _source;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _source = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            _source.GetPropertyBlock(_block);
            var block = _block.isEmpty ? null : _block;
            foreach (var part in parts) part.SetPropertyBlock(block);
        }
    }
}
