using System.Collections.Generic;
using UnityEngine;

namespace ArmorRush.EditorTools
{
    /// <summary>What one generated steel sprite looks like. All sizes are pixels of the sprite itself.</summary>
    internal sealed class SteelSpriteSpec
    {
        public string Name;
        public int Width;
        public int Height;

        /// <summary>9-slice border, Unity order: left, bottom, right, top. Zero means a plain sprite.</summary>
        public Vector4 Border;

        public float Chamfer;
        public Color Top = Color.white;
        public Color Bottom = Color.white;
        public Color Edge = Color.black;
        public Color Lip = Color.clear;
        public float LipPx;
        public float EdgeWidth = 4f;

        /// <summary>Rows of the top inside edge that get a white highlight line.</summary>
        public float HighlightPx = 2f;

        /// <summary>The upper half is lightened a little, as on the buttons of the mockups.</summary>
        public bool Gloss;

        public bool BottomShade;
        public float RivetRadius;
        public readonly List<Vector2> Rivets = new List<Vector2>();
        public readonly List<Rect> HazardPatches = new List<Rect>();

        public bool Stripes;
        public bool CrossMark;
    }
}
