using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>The maths and the pixel loop of the steel sprites: chamfered rectangles, layers, supersampling.</summary>
    internal static class SteelShape
    {
        private const int Samples = 4;
        private const float HazardPeriod = 32f;
        private const float InnerLinePx = 3f;
        private const float FrameLine = 7f;
        private const float FrameChamfer = 40f;
        private static readonly float Root2 = Mathf.Sqrt(2f);

        /// <summary>Signed distance to a rectangle with 45 degree cut corners; negative inside.</summary>
        public static float Distance(float x, float y, float width, float height, float chamfer)
        {
            float d = Mathf.Max(Mathf.Max(-x, x - width), Mathf.Max(-y, y - height));
            if (chamfer <= 0f) return d;

            d = Mathf.Max(d, (chamfer - (x + y)) / Root2);
            d = Mathf.Max(d, (chamfer - (width - x + y)) / Root2);
            d = Mathf.Max(d, (chamfer - (x + height - y)) / Root2);
            d = Mathf.Max(d, (chamfer - (width - x + height - y)) / Root2);
            return d;
        }

        public static Color32[] Render(SteelSpriteSpec spec)
        {
            int w = spec.Width, h = spec.Height;
            var pixels = new Color32[w * h];
            float sample = 1f / Samples;
            float total = Samples * Samples;

            for (int py = 0; py < h; py++)
            {
                for (int px = 0; px < w; px++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int sy = 0; sy < Samples; sy++)
                    {
                        for (int sx = 0; sx < Samples; sx++)
                        {
                            var c = spec.Stripes
                                ? Hazard(px + (sx + 0.5f) * sample, py + (sy + 0.5f) * sample)
                                : Shade(spec, px + (sx + 0.5f) * sample, py + (sy + 0.5f) * sample);
                            r += c.r * c.a;
                            g += c.g * c.a;
                            b += c.b * c.a;
                            a += c.a;
                        }
                    }

                    var color = a <= 0f ? new Color(0f, 0f, 0f, 0f) : new Color(r / a, g / a, b / a, a / total);
                    // Texture rows run bottom up, the sprite is described top down.
                    pixels[(h - 1 - py) * w + px] = color;
                }
            }

            return pixels;
        }

        private static Color Hazard(float x, float y)
        {
            return Mathf.Repeat(x + y, HazardPeriod) < HazardPeriod / 2f ? SteelPalette.HazardYellow : SteelPalette.HazardDark;
        }

        private static Color Shade(SteelSpriteSpec spec, float x, float y)
        {
            float bodyHeight = spec.Height - spec.LipPx;
            var result = Color.clear;

            if (spec.LipPx > 0f && Distance(x, y - spec.LipPx, spec.Width, bodyHeight, spec.Chamfer) <= 0f) result = spec.Lip;

            float d = Distance(x, y, spec.Width, bodyHeight, spec.Chamfer);
            if (d > 0f) return result;

            var color = Color.Lerp(spec.Top, spec.Bottom, Mathf.Clamp01(y / bodyHeight));
            if (spec.Gloss && y < bodyHeight * 0.5f) color = Color.Lerp(color, Color.white, 0.14f);

            if (spec.EdgeWidth > 0f && d > -spec.EdgeWidth) return spec.Edge;

            if (spec.InnerLine > 0f && d > -spec.EdgeWidth - InnerLinePx) return Color.Lerp(color, Color.white, spec.InnerLine);
            if (spec.GlossStrip && d < -14f && y < 34f) color = Color.Lerp(color, Color.white, 0.24f);
            if (spec.FrameWidth > 0f) color = Inner(color, spec, bodyHeight, x, y);

            if (spec.HighlightPx > 0f && y >= spec.EdgeWidth && y < spec.EdgeWidth + spec.HighlightPx)
                color = Color.Lerp(color, Color.white, 0.35f);
            if (spec.BottomShade && y > bodyHeight - spec.EdgeWidth - 8f && y <= bodyHeight - spec.EdgeWidth)
                color = Color.Lerp(color, Color.black, 0.2f);

            foreach (var patch in spec.HazardPatches)
            {
                if (patch.Contains(new Vector2(x, y))) color = Hazard(x, y);
            }

            foreach (var rivet in spec.Rivets) color = Rivet(color, rivet, spec.RivetRadius, x, y);
            if (spec.CrossMark) color = Cross(color, spec, x, y);
            return color;
        }

        private static Color Inner(Color under, SteelSpriteSpec spec, float bodyHeight, float x, float y)
        {
            float inset = spec.FrameWidth, height = bodyHeight - inset * 2f;
            float d = Distance(x - inset, y - inset, spec.Width - inset * 2f, height, FrameChamfer);
            if (d > 0f) return under;
            if (d > -FrameLine) return SteelPalette.FrameLine;
            return Color.Lerp(SteelPalette.FrameInnerTop, SteelPalette.FrameInnerBottom, Mathf.Clamp01((y - inset) / height));
        }

        private static Color Rivet(Color under, Vector2 center, float radius, float x, float y)
        {
            float dx = x - center.x, dy = y - center.y;
            if (dx * dx + dy * dy > radius * radius) return under;

            var color = SteelPalette.SteelEdge;
            float hx = x - (center.x - 2f), hy = y - (center.y - 2f);
            if (hx * hx + hy * hy < radius * radius * 0.16f) color = Color.Lerp(color, Color.white, 0.4f);
            return color;
        }

        // A white X made of two rotated bars with a darker drop under it.
        private static Color Cross(Color under, SteelSpriteSpec spec, float x, float y)
        {
            float half = spec.Width * 0.24f;
            const float thick = 16f;
            float cx = spec.Width / 2f, cy = (spec.Height - spec.LipPx) / 2f;

            if (InBar(x - cx, y - cy - 4f, half, thick)) under = new Color(0.4f, 0f, 0.05f, 1f);
            if (InBar(x - cx, y - cy, half, thick)) under = Color.white;
            return under;
        }

        private static bool InBar(float dx, float dy, float half, float thick)
        {
            float u = (dx + dy) / Root2, v = (dx - dy) / Root2;
            float limit = thick / 2f;
            return (Mathf.Abs(u) <= limit && Mathf.Abs(v) <= half) || (Mathf.Abs(v) <= limit && Mathf.Abs(u) <= half);
        }
    }
}
