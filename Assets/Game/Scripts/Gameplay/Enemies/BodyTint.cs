using UnityEngine;

namespace ArmorRush.Gameplay
{
    /// <summary>
    /// The colour of a zombie's body: a base set by its ability and a short white flash on a hit. With neither, the
    /// property block is taken off, so the zombie is batched with the others again.
    /// </summary>
    public class BodyTint
    {
        private const float FlashSeconds = 0.12f;
        private const float FlashPower = 3.5f;
        // A boss is under fire all the time: a full flash would hide its look.
        private const float SoftFlashPower = 1.5f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly Renderer _body;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private Color _base = Color.white;
        private float _flash;
        private float _power = FlashPower;

        public BodyTint(Renderer body)
        {
            _body = body;
        }

        /// <summary>1 right after a hit, 0 when the flash is over.</summary>
        public float FlashShare => _flash / FlashSeconds;

        public void SetBase(Color color)
        {
            if (_base == color) return;

            _base = color;
            Apply();
        }

        public void Flash(bool soft)
        {
            _power = soft ? SoftFlashPower : FlashPower;
            _flash = FlashSeconds;
            Apply();
        }

        public void Tick(float deltaTime)
        {
            if (_flash <= 0f) return;

            _flash = Mathf.Max(0f, _flash - deltaTime);
            Apply();
        }

        public void Clear()
        {
            _base = Color.white;
            _flash = 0f;
            Apply();
        }

        private void Apply()
        {
            if (_flash <= 0f && _base == Color.white)
            {
                _body.SetPropertyBlock(null);
                return;
            }

            // Brighter than white: the lit colour of the palette burns out to a flash.
            var color = _base * (1f + (_power - 1f) * FlashShare);
            color.a = 1f;
            _block.SetColor(BaseColor, color);
            _body.SetPropertyBlock(_block);
        }
    }
}
