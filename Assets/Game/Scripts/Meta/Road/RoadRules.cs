using System.Collections.Generic;

namespace ArmorRush.Meta
{
    public static class RoadRules
    {
        /// <summary>
        /// Stars of a won run. One for the win, two for enough armor left, three for a lot of it - on a boss level for
        /// dodging every slam instead. A revived run gets two at most.
        /// </summary>
        public static int Stars(float healthShare, bool revived, bool boss, bool slammed, float two, float three)
        {
            if (healthShare < two) return 1;

            bool perfect = boss ? !slammed : healthShare >= three;
            return perfect && !revived ? 3 : 2;
        }

        /// <summary>Sum of the stars of a chapter; chapters are counted from 0.</summary>
        public static int ChapterStars(IReadOnlyList<int> stars, int chapter, int levelsPerChapter)
        {
            int total = 0;
            int first = chapter * levelsPerChapter;
            for (int i = first; i < first + levelsPerChapter && i < stars.Count; i++) total += stars[i];
            return total;
        }
    }
}
