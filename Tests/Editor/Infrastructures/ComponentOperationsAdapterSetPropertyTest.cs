using System;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class ComponentOperationsAdapterSetPropertyTest
    {
        private const string ColliderType = "UnityEngine.BoxCollider";
        private const string ColliderAssembly = "UnityEngine.PhysicsModule";

        private ComponentOperationsAdapter _adapter;
        private GameObject _go;
        private BoxCollider _first;
        private BoxCollider _second;

        [SetUp]
        public void SetUp()
        {
            _adapter = new ComponentOperationsAdapter();
            _go = new GameObject("SetPropertyTest");
            _first = _go.AddComponent<BoxCollider>();
            _second = _go.AddComponent<BoxCollider>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void SetProperty_WithComponentIndex_SetsThatComponentOnly()
        {
            // Act
            _adapter.SetProperty(_go.GetInstanceID(), ColliderType, ColliderAssembly, 1, "m_IsTrigger", "true");

            // Assert
            Assert.IsFalse(_first.isTrigger);
            Assert.IsTrue(_second.isTrigger);
        }

        [Test]
        public void SetProperty_ComponentIndexOutOfRange_ThrowsWithoutChangingAnyComponent()
        {
            // Act & Assert
            var exception = Assert.Throws<ArgumentException>(() =>
                _adapter.SetProperty(_go.GetInstanceID(), ColliderType, ColliderAssembly, 2, "m_IsTrigger", "true"));
            StringAssert.Contains("componentIndex 2 out of range", exception.Message);
            Assert.IsFalse(_first.isTrigger);
            Assert.IsFalse(_second.isTrigger);
        }
    }
}
