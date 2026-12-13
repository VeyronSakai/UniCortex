using System;
using System.Linq;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class CSharpScriptRunnerTest
    {
        private const string GameObjectName = "CSharpScriptRunnerTest";

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in Object.FindObjectsOfType<GameObject>().Where(go => go.name == GameObjectName))
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void Run_ReturnsFormattedValueAndItsType()
        {
            // Act
            var response = CSharpScriptRunner.Run(() => new[] { 1, 2 });

            // Assert
            Assert.AreEqual("[1,2]", response.result);
            Assert.AreEqual("System.Int32[]", response.resultType);
            Assert.IsNull(response.exception);
        }

        [Test]
        public void Run_ReturnsNoValue_WhenCodeReturnsNull()
        {
            // Act
            var response = CSharpScriptRunner.Run(() => null);

            // Assert
            Assert.IsNull(response.result);
            Assert.IsNull(response.resultType);
            Assert.IsNull(response.exception);
        }

        [Test]
        public void Run_ReturnsLogsEmittedWhileCodeRuns()
        {
            // Act
            var response = CSharpScriptRunner.Run(() =>
            {
                Debug.Log("CSharpScriptRunnerTest log");
                Debug.LogWarning("CSharpScriptRunnerTest warning");
                return null;
            });

            // Assert
            Assert.AreEqual(2, response.logs.Count);
            Assert.AreEqual("Log", response.logs[0].type);
            Assert.AreEqual("CSharpScriptRunnerTest log", response.logs[0].message);
            Assert.AreEqual("Warning", response.logs[1].type);
        }

        [Test]
        public void Run_ReturnsExceptionAndLogsBeforeIt_WhenCodeThrows()
        {
            // Act
            var response = CSharpScriptRunner.Run(() =>
            {
                Debug.Log("CSharpScriptRunnerTest before");
                throw new InvalidOperationException("Boom");
            });

            // Assert
            StringAssert.StartsWith("System.InvalidOperationException: Boom", response.exception);
            Assert.IsNull(response.result);
            Assert.AreEqual("CSharpScriptRunnerTest before", response.logs.Single().message);
        }

        [Test]
        public void Run_ReturnsException_WhenReturnedQueryThrowsWhileEnumerated()
        {
            // Act
            var response = CSharpScriptRunner.Run(() =>
                new[] { 1, 0 }.Select(value => value == 0 ? throw new InvalidOperationException("Lazy") : value));

            // Assert
            StringAssert.StartsWith("System.InvalidOperationException: Lazy", response.exception);
        }

        [Test]
        public void Run_CollapsesUndoOperationsIntoOneGroup()
        {
            // Arrange
            CSharpScriptRunner.Run(() =>
            {
                Undo.RegisterCreatedObjectUndo(new GameObject(GameObjectName), "Create first");
                Undo.RegisterCreatedObjectUndo(new GameObject(GameObjectName), "Create second");
                return null;
            });

            // Act
            Undo.PerformUndo();

            // Assert
            Assert.IsFalse(Object.FindObjectsOfType<GameObject>().Any(go => go.name == GameObjectName));
        }
    }
}
