using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class HierarchyPathTest
    {
        private GameObject _root;
        private GameObject _child;
        private GameObject _grandchild;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("HierarchyPathTest");
            _child = new GameObject("Child");
            _child.transform.SetParent(_root.transform);
            _grandchild = new GameObject("Grandchild");
            _grandchild.transform.SetParent(_child.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Of_ReturnsTheName_ForARootObject()
        {
            // Act
            var path = HierarchyPath.Of(_root.transform);

            // Assert
            Assert.AreEqual("HierarchyPathTest", path);
        }

        [Test]
        public void Of_JoinsTheNamesFromTheRoot_WithSlashes()
        {
            // Act
            var path = HierarchyPath.Of(_grandchild.transform);

            // Assert
            Assert.AreEqual("HierarchyPathTest/Child/Grandchild", path);
        }

        [Test]
        public void Of_ReturnsEachPath_WhenCalledForOneObjectAfterAnother()
        {
            // Act
            // The buffers are shared between calls, so a later call must not carry over the names of an earlier one.
            var deep = HierarchyPath.Of(_grandchild.transform);
            var shallow = HierarchyPath.Of(_child.transform);
            var deepAgain = HierarchyPath.Of(_grandchild.transform);

            // Assert
            Assert.AreEqual("HierarchyPathTest/Child/Grandchild", deep);
            Assert.AreEqual("HierarchyPathTest/Child", shallow);
            Assert.AreEqual(deep, deepAgain);
        }
    }
}
