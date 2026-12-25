using ArmorRush.UI;
using NUnit.Framework;
using UnityEngine;

namespace ArmorRush.Tests
{
    /// <summary>A view is closed from the moment Hide is called, and can come back while it still fades.</summary>
    public class UIViewTests
    {
        private GameObject _object;
        private CanvasGroup _group;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("View", typeof(RectTransform), typeof(CanvasGroup));
            _group = _object.GetComponent<CanvasGroup>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_object);

        [Test]
        public void Hide_ClosesAtOnce_ThoughTheViewStillFades()
        {
            var view = Add<UIView>();

            view.Hide();

            Assert.IsTrue(_object.activeSelf, "it still fades");
            Assert.IsFalse(view.IsShown);
            Assert.IsFalse(_group.blocksRaycasts, "the touches go to what is under it");
        }

        [Test]
        public void Show_WhileItFades_BringsItBack()
        {
            var view = Add<UIView>();
            view.Hide();

            view.Show();

            Assert.IsTrue(view.IsShown);
            Assert.IsTrue(_group.blocksRaycasts);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Menu_ShownOnItsWayOut_CanBePressedAgain(bool alreadyFading)
        {
            var menu = Add<MainMenuScreen>();
            menu.Leave();
            Assert.IsTrue(menu.IsLeaving);
            Assert.IsFalse(_group.interactable);
            if (alreadyFading) menu.Hide();

            menu.Show();

            Assert.IsTrue(menu.IsShown);
            Assert.IsFalse(menu.IsLeaving);
            Assert.IsTrue(_group.interactable);
            Assert.IsTrue(_group.blocksRaycasts);
        }

        private T Add<T>() where T : UIView
        {
            var view = _object.AddComponent<T>();
            // Without it OnDisable does not run in edit mode.
            view.runInEditMode = true;
            return view;
        }
    }
}
