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
            foreach (var gameObject in Object.FindObjectsOfType<GameObject>())
            {
                if (gameObject.name == GameObjectName)
                {
                    Object.DestroyImmediate(gameObject);
                }
            }
        }

        [Test]
        public void Run_ReturnsReturnedString()
        {
            // Act
            var response = CSharpScriptRunner.Run(() => "Main Camera");

            // Assert
            Assert.AreEqual("Main Camera", response.result);
            Assert.IsNull(response.exception);
        }

        [Test]
        public void Run_ReturnsNoValue_WhenCodeReturnsNull()
        {
            // Act
            var response = CSharpScriptRunner.Run(() => null);

            // Assert
            Assert.IsNull(response.result);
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
            Assert.AreEqual(0, response.omittedLogCount);
            Assert.AreEqual("Log", response.logs[0].type);
            Assert.AreEqual("CSharpScriptRunnerTest log", response.logs[0].message);
            Assert.AreEqual("Warning", response.logs[1].type);
        }

        [Test]
        public void Run_ReturnsLastLogsAndCountsTheRest_WhenCodeEmitsMoreThanMax()
        {
            // Arrange
            const int extraLogCount = 3;
            var logCount = CSharpScriptRunner.MaxLogCount + extraLogCount;

            // Act
            var response = CSharpScriptRunner.Run(() =>
            {
                for (var i = 0; i < logCount; i++)
                {
                    Debug.Log($"CSharpScriptRunnerTest log {i}");
                }

                return null;
            });

            // Assert
            Assert.AreEqual(CSharpScriptRunner.MaxLogCount, response.logs.Count);
            Assert.AreEqual(extraLogCount, response.omittedLogCount);
            Assert.AreEqual($"CSharpScriptRunnerTest log {extraLogCount}", response.logs[0].message);
            Assert.AreEqual($"CSharpScriptRunnerTest log {logCount - 1}", response.logs.Last().message);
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

        [Test]
        public void Run_AddsNoUndoStep_WhenCodeRecordsNothing()
        {
            // Arrange
            Undo.IncrementCurrentGroup();
            Undo.RegisterCreatedObjectUndo(new GameObject(GameObjectName), "Create before");
            CSharpScriptRunner.Run(() => null);

            // Act
            Undo.PerformUndo();

            // Assert
            Assert.IsFalse(Object.FindObjectsOfType<GameObject>().Any(go => go.name == GameObjectName));
        }
    }
}
