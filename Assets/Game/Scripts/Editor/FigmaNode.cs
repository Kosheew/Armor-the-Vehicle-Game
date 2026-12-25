using System;

namespace ArmorRush.EditorTools
{
    /// <summary>One exported Figma node; the box is in the coordinates of the 1179x2556 frame.</summary>
    [Serializable]
    internal sealed class FigmaNode
    {
        public string name;
        public int parent;
        public string kind;
        public float x;
        public float y;
        public float w;
        public float h;
        public float alpha;
        public string sprite;
        public float angle;
        public string text;
        public float size;
        public string color;
        public string align;
        public float stroke;
        public string strokeColor;
        public float shadow;
        public string shadowColor;
    }
}
