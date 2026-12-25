using System.Reflection;
using ArmorRush.UI;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>The road chest switches its pulse off until it is ready; pressing it must not shrink it frame by frame.</summary>
    public class ButtonFeedbackTests
    {
        [Test]
        public void HeldButton_WithItsPulseOff_DoesNotShrinkEveryFrame()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            var button = new GameObject("Chest", typeof(RectTransform));
            try
            {
                button.AddComponent<UIPulse>().enabled = false;
                var feedback = button.AddComponent<ButtonFeedback>();
                feedback.Construct(new SilentSound(), null);
                feedback.OnPointerDown(null);
                typeof(ButtonFeedback).GetField("_scale", Private).SetValue(feedback, 0.92f);

                var frame = typeof(ButtonFeedback).GetMethod("LateUpdate", Private);
                for (int i = 0; i < 60; i++) frame.Invoke(feedback, null);

                Assert.AreEqual(0.92f, button.transform.localScale.x, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(button);
            }
        }
    }
}
