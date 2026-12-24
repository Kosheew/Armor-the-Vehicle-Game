using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>Phones start on Balanced: an Editor run once wiped these defaults and gave them High Fidelity.</summary>
    [Category("ShippedData")]
    public class QualityDefaultsTests
    {
        [TestCase("Android")]
        [TestCase("iPhone")]
        public void Phones_StartOnBalanced(string platform)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var defaults = settings.FindProperty("m_PerPlatformDefaultQuality");
            int index = -1;
            for (int i = 0; i < defaults.arraySize; i++)
            {
                var pair = defaults.GetArrayElementAtIndex(i);
                if (pair.FindPropertyRelative("first").stringValue == platform)
                    index = pair.FindPropertyRelative("second").intValue;
            }

            Assert.AreEqual(System.Array.IndexOf(QualitySettings.names, "Balanced"), index);
        }
    }
}
