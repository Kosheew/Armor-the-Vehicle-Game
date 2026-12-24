using System;

namespace ArmorRush.EditorTools
{
    /// <summary>The file written by Tools/figma_layout/export.mjs: a flat list, parents before their children.</summary>
    [Serializable]
    internal sealed class FigmaLayout
    {
        public FigmaNode[] nodes;
    }
}
